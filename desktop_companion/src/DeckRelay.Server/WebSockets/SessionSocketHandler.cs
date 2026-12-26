using System.Net.WebSockets;
using System.Text.Json;
using System.Threading.Channels;
using DeckRelay.Core;
using DeckRelay.Core.Navigation;
using DeckRelay.Core.Pointer;
using DeckRelay.Core.Session;
using DeckRelay.Server.Security;
using DeckRelay.Server.Serialization;

namespace DeckRelay.Server.WebSockets;

/// <summary>Streams confirmed state to each client and runs the presenter's commands, one socket per client.</summary>
internal sealed class SessionSocketHandler(
    SessionCoordinator coordinator, PointerService pointer, TimeProvider time, CancellationToken hostStopping)
{
    /// <summary>Application close code: the credential is no longer valid, so pair again.</summary>
    public const int RevokedCloseCode = 4401;

    /// <summary>Application close code: a newer connection from the same client took over.</summary>
    public const int ReplacedCloseCode = 4409;

    private const int MaxMessageBytes = 4096;
    private const int MaxQueuedCommands = 8;
    private const int MaxQueuedMessages = 128;
    private static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(2);

    private readonly Lock _activeLock = new();
    private readonly Dictionary<string, CancellationTokenSource> _active = [];

    public async Task RunAsync(WebSocket socket, ClientGrant grant, CancellationToken aborted)
    {
        using var replaced = new CancellationTokenSource();
        CancellationTokenSource? previous;
        lock (_activeLock)
        {
            _active.TryGetValue(grant.ClientId, out previous);
            _active[grant.ClientId] = replaced;
            coordinator.Access.SetConnected(grant.ClientId, true);
        }

        try
        {
            if (previous is not null)
            {
                await previous.CancelAsync();
            }
        }
        catch (ObjectDisposedException)
        {
            // The earlier socket finished on its own.
        }

        using var ending = CancellationTokenSource.CreateLinkedTokenSource(aborted, grant.Ended, replaced.Token, hostStopping);
        var outbox = Channel.CreateBounded<object>(MaxQueuedMessages);
        var commands = Channel.CreateBounded<PresenterCommand>(MaxQueuedCommands);

        void Send(object message)
        {
            // A client that cannot keep up must reconnect and resynchronize rather than miss messages.
            if (!outbox.Writer.TryWrite(message))
            {
                ending.Cancel();
            }
        }

        var stateOrder = new Lock();
        void SendState()
        {
            // Snapshot and role change independently. Reading both inside the lock keeps the last
            // message sent the newest one. A client without access is about to be closed.
            lock (stateOrder)
            {
                if (coordinator.Access.Find(grant.ClientId) is { } access)
                {
                    Send(SessionStateEvent.From(coordinator.Snapshot, access, time.GetUtcNow()));
                }
            }
        }

        void OnSnapshot(SessionSnapshot snapshot) => SendState();

        coordinator.SnapshotChanged += OnSnapshot;
        coordinator.Access.Changed += SendState;

        // Cancelling a receive aborts the socket and would lose the close code, so the receive loop
        // is not tied to the ending token. It finishes on the peer's close, or on Abort below.
        var receive = ReceiveAsync(socket, grant, commands.Writer, Send);
        try
        {
            SendState();
            var send = SendAsync(socket, outbox.Reader, ending.Token);
            var execute = ExecuteAsync(grant, commands.Reader, Send, ending.Token);
            await Task.WhenAny(receive, send, execute, Task.Delay(Timeout.Infinite, ending.Token));
            await ending.CancelAsync();
            await Task.WhenAll(Quietly(send), Quietly(execute));
        }
        finally
        {
            coordinator.SnapshotChanged -= OnSnapshot;
            coordinator.Access.Changed -= SendState;
            lock (_activeLock)
            {
                // A newer socket of the same client keeps it connected.
                if (_active.GetValueOrDefault(grant.ClientId) == replaced)
                {
                    _active.Remove(grant.ClientId);
                    coordinator.Access.SetConnected(grant.ClientId, false);
                }
            }
        }

        var protocolError = receive.IsCompletedSuccessfully ? await receive : null;
        var (status, reason) = grant.Ended.IsCancellationRequested ? ((WebSocketCloseStatus)RevokedCloseCode, "revoked")
            : hostStopping.IsCancellationRequested ? (WebSocketCloseStatus.EndpointUnavailable, "stopping")
            : replaced.IsCancellationRequested ? ((WebSocketCloseStatus)ReplacedCloseCode, "replaced")
            : (protocolError ?? WebSocketCloseStatus.NormalClosure, "closed");
        await CloseAsync(socket, status, reason);
        if (await Task.WhenAny(receive, Task.Delay(CloseTimeout, CancellationToken.None)) != receive)
        {
            socket.Abort();
        }

        await Quietly(receive);
    }

    /// <summary>Waits for a task whose failure only means that this connection is over.</summary>
    private static async Task Quietly(Task task) => await task.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

    /// <summary>Returns a close status when the client broke the protocol, or null when it closed.</summary>
    private async Task<WebSocketCloseStatus?> ReceiveAsync(
        WebSocket socket, ClientGrant grant, ChannelWriter<PresenterCommand> commands, Action<object> send)
    {
        var buffer = new byte[MaxMessageBytes];
        while (true)
        {
            var length = 0;
            ValueWebSocketReceiveResult received;
            do
            {
                if (length == buffer.Length)
                {
                    return WebSocketCloseStatus.MessageTooBig;
                }

                received = await socket.ReceiveAsync(buffer.AsMemory(length), CancellationToken.None);
                length += received.Count;
            }
            while (!received.EndOfMessage);

            if (received.MessageType == WebSocketMessageType.Close)
            {
                return null;
            }

            if (received.MessageType == WebSocketMessageType.Text
                && CommandParser.TryParseControlRequest(buffer.AsSpan(0, length), out var controlRequestId))
            {
                coordinator.Access.RequestControl(grant.ClientId);
                send(CommandAck.From(new CommandResult(controlRequestId, coordinator.Snapshot.Revision, null)));
                continue;
            }

            if (received.MessageType == WebSocketMessageType.Text
                && PointerMessage.TryParse(buffer.AsSpan(0, length), out var pointing))
            {
                // Not answered: the next move replaces this one, and a refused one just does not show.
                if (pointing.Point is { } point)
                {
                    pointer.Move(grant.ClientId, pointing.SessionId, pointing.SlideId, point);
                }
                else
                {
                    pointer.Stop(grant.ClientId);
                }

                continue;
            }

            if (received.MessageType != WebSocketMessageType.Text
                || !CommandParser.TryParse(buffer.AsSpan(0, length), out var requestId, out var command))
            {
                return WebSocketCloseStatus.PolicyViolation;
            }

            var refusal = command is null ? new DomainError(ErrorCode.InvalidPayload, "The command is not valid.")
                : commands.TryWrite(command) ? null
                : new DomainError(ErrorCode.Busy, "Too many commands are waiting.");
            if (refusal is not null)
            {
                send(CommandAck.From(new CommandResult(requestId, coordinator.Snapshot.Revision, refusal)));
            }
        }
    }

    private async Task ExecuteAsync(
        ClientGrant grant, ChannelReader<PresenterCommand> commands, Action<object> send, CancellationToken cancellationToken)
    {
        await foreach (var command in commands.ReadAllAsync(cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();

            // A started command runs to its real outcome even if this socket drops meanwhile.
            send(CommandAck.From(await coordinator.ExecuteAsync(grant.ClientId, command, hostStopping)));
        }
    }

    private static async Task SendAsync(WebSocket socket, ChannelReader<object> outbox, CancellationToken cancellationToken)
    {
        await foreach (var message in outbox.ReadAllAsync(cancellationToken))
        {
            var bytes = JsonSerializer.SerializeToUtf8Bytes(message, message.GetType(), Protocol.Json);

            // Cancelling a send aborts the socket and would lose the close code, so finish this frame.
            await socket.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None)
                .WaitAsync(cancellationToken);
        }
    }

    private static async Task CloseAsync(WebSocket socket, WebSocketCloseStatus status, string reason)
    {
        using var limit = new CancellationTokenSource(CloseTimeout);
        try
        {
            if (socket.State is WebSocketState.Open or WebSocketState.CloseReceived)
            {
                await socket.CloseOutputAsync(status, reason, limit.Token);
            }
        }
        catch (Exception exception) when (exception is WebSocketException or OperationCanceledException or InvalidOperationException)
        {
            socket.Abort();
        }
    }
}
