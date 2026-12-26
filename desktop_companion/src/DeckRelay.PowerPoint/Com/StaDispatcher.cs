using System.Collections.Concurrent;

namespace DeckRelay.PowerPoint.Com;

internal enum WorkPriority
{
    /// <summary>Reads, navigation and notes.</summary>
    Control,

    /// <summary>Preview exports; run only when no control work waits.</summary>
    Background,
}

/// <summary>
/// One single-threaded apartment with a message loop. All Office calls run here in order, and
/// Office events are delivered here between calls.
/// </summary>
internal sealed class StaDispatcher : IDisposable
{
    private readonly ConcurrentQueue<Action> _control = new();
    private readonly ConcurrentQueue<Action> _background = new();
    private readonly AutoResetEvent _signal = new(false);
    private readonly Thread _thread;
    private volatile bool _stopping;

    public StaDispatcher()
    {
        _thread = new Thread(Run) { IsBackground = true, Name = "DeckRelay PowerPoint" };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
    }

    /// <summary>
    /// Queues work. Work whose token is cancelled before it starts never runs, so a navigation that
    /// timed out in the queue cannot happen later.
    /// </summary>
    public Task<T> InvokeAsync<T>(Func<T> work, WorkPriority priority, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_stopping, this);
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        void Execute()
        {
            if (cancellationToken.IsCancellationRequested)
            {
                completion.TrySetCanceled(cancellationToken);
                return;
            }

            try
            {
                completion.TrySetResult(work());
            }
            catch (Exception exception)
            {
                completion.TrySetException(exception);
            }
        }

        (priority == WorkPriority.Control ? _control : _background).Enqueue(Execute);
        _signal.Set();
        return completion.Task;
    }

    /// <summary>Runs queued work to the end, then stops the thread.</summary>
    public void Dispose()
    {
        if (_stopping)
        {
            return;
        }

        _stopping = true;
        _signal.Set();

        // A hung Office call must not hang shutdown; the background thread dies with the process.
        if (_thread.Join(TimeSpan.FromSeconds(5)))
        {
            _signal.Dispose();
        }
    }

    private void Run()
    {
        var handles = new[] { _signal.SafeWaitHandle.DangerousGetHandle() };
        while (true)
        {
            PumpMessages();
            if (_control.TryDequeue(out var work) || _background.TryDequeue(out work))
            {
                work();
                continue;
            }

            if (_stopping)
            {
                return;
            }

            _ = NativeMethods.MsgWaitForMultipleObjectsEx(
                1, handles, NativeMethods.Infinite, NativeMethods.QueueAllInput, NativeMethods.WaitInputAvailable);
        }
    }

    private static void PumpMessages()
    {
        while (NativeMethods.PeekMessage(out var message, IntPtr.Zero, 0, 0, NativeMethods.RemoveMessage))
        {
            NativeMethods.TranslateMessage(in message);
            NativeMethods.DispatchMessage(in message);
        }
    }
}
