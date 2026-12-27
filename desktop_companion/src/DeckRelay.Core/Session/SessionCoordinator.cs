using System.Threading.Channels;
using DeckRelay.Core.Adapters;
using DeckRelay.Core.Annotations;
using DeckRelay.Core.Authorization;
using DeckRelay.Core.Navigation;
using DeckRelay.Core.Timer;

namespace DeckRelay.Core.Session;

/// <summary>
/// Sole owner of session identity, revisions and navigation. Reads and commands run one at a time
/// behind a gate; every published snapshot comes from an adapter reading.
/// </summary>
public sealed class SessionCoordinator : IAsyncDisposable
{
    private readonly IPresentationAdapter _adapter;
    private readonly TimeProvider _time;
    private readonly CoordinatorOptions _options;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly CancellationTokenSource _stopping = new();
    private readonly CommandHistory _history;

    // Capacity one coalesces bursts of change hints into a single refresh.
    private readonly Channel<bool> _hints = Channel.CreateBounded<bool>(
        new BoundedChannelOptions(1) { FullMode = BoundedChannelFullMode.DropWrite });

    private ActiveSession? _session;
    private AdapterStatus? _lastStatus;
    private int _readFailures;
    private Task? _loop;
    private volatile SessionSnapshot _snapshot =
        new() { Revision = 1, Status = SessionStatus.Unavailable, Reason = "starting" };

    public SessionCoordinator(IPresentationAdapter adapter, TimeProvider? time = null, CoordinatorOptions? options = null)
    {
        _adapter = adapter;
        _time = time ?? TimeProvider.System;
        _options = options ?? new CoordinatorOptions();
        _history = new CommandHistory(_options.CommandHistoryCapacity);
        _adapter.Changed += OnHint;
        Access.Changed += OnAccessChanged;
    }

    /// <summary>
    /// Raised after each new revision, in revision order, while the gate is held. Handlers must be
    /// quick and must not call back into the coordinator.
    /// </summary>
    public event Action<SessionSnapshot>? SnapshotChanged;

    /// <summary>
    /// Raised when failed reads make the session unavailable, once until a read succeeds again. For
    /// local diagnosis only: the exception must not reach clients.
    /// </summary>
    public event Action<Exception>? ReadFailed;

    public SessionSnapshot Snapshot => _snapshot;

    public AccessRegister Access { get; } = new();

    /// <summary>Reads once, then keeps the snapshot current until disposed.</summary>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (_loop is not null)
        {
            return;
        }

        await RefreshAsync(cancellationToken);
        _loop = Task.Run(RunAsync, CancellationToken.None);
    }

    public Task RefreshAsync(CancellationToken cancellationToken) => LockedAsync(ReadAndApplyAsync, cancellationToken);

    /// <summary>Invalidates all previews when the operator knows slide content changed.</summary>
    public Task RescanDeckAsync(CancellationToken cancellationToken) => LockedAsync(
        async token =>
        {
            await ReadAndApplyAsync(token);
            if (_snapshot.Status == SessionStatus.Presenting && _session is { } session)
            {
                _session = session with { DeckRevision = session.DeckRevision + 1 };
                Publish(_snapshot with { DeckRevision = _session.DeckRevision });
            }
        },
        cancellationToken);

    /// <summary>Opts the running session in or out of notes sharing. New sessions always start off.</summary>
    public Task SetNotesSharingAsync(bool shared, CancellationToken cancellationToken) => LockedAsync(
        _ =>
        {
            if (_session is { } session && _snapshot.Status == SessionStatus.Presenting)
            {
                _session = session with { NotesShared = shared };
                Publish(_snapshot with { SpeakerNotesEnabled = shared && _snapshot.Capabilities.SpeakerNotes });
            }

            return Task.CompletedTask;
        },
        cancellationToken);

    /// <summary>
    /// Gives control to one client and takes it from any other. Waits for a running command, so once
    /// this returns no command of the former presenter can reach the engine. Returns false when the
    /// client is no longer paired.
    /// </summary>
    public async Task<bool> TransferControlAsync(string clientId, CancellationToken cancellationToken)
    {
        var transferred = false;
        await LockedAsync(
            _ =>
            {
                transferred = Access.TransferControl(clientId);
                return Task.CompletedTask;
            },
            cancellationToken);
        return transferred;
    }

    /// <summary>Runs a command of the presenter. The role is checked when its turn comes, not when it arrived.</summary>
    public async Task<CommandResult> ExecuteAsync(string clientId, PresenterCommand command, CancellationToken cancellationToken)
    {
        CommandResult? result = null;
        await LockedAsync(
            async token =>
            {
                result = _history.Find(clientId, command);
                if (result is null)
                {
                    var error = Access.Find(clientId) is { CanControl: true }
                        ? await RunCommandAsync(clientId, command, token)
                        : new DomainError(ErrorCode.Forbidden, "Another device controls the slideshow.");
                    result = new CommandResult(command.RequestId, _snapshot.Revision, error);
                    _history.Remember(clientId, command, result);
                }
            },
            cancellationToken);
        return result!;
    }

    /// <summary>
    /// Checks that a session-scoped request refers to the slide and deck now showing. Returns the
    /// host-only show key needed to query the adapter.
    /// </summary>
    public string RequireSlide(string sessionId, string slideId, int deckRevision)
    {
        var snapshot = RequireSession(sessionId, out var showKey);
        if (snapshot.Slides.Find(slideId) is null)
        {
            throw new DomainException(ErrorCode.InvalidSlide, "Slide is not part of this session.");
        }

        if (snapshot.DeckRevision != deckRevision)
        {
            throw new DomainException(ErrorCode.StaleRevision, "The deck changed. Refresh the slide list.");
        }

        return showKey;
    }

    public SessionSnapshot RequireSession(string sessionId) => RequireSession(sessionId, out _);

    public async ValueTask DisposeAsync()
    {
        if (_stopping.IsCancellationRequested)
        {
            return;
        }

        _adapter.Changed -= OnHint;
        Access.Changed -= OnAccessChanged;
        await _stopping.CancelAsync();
        if (_loop is not null)
        {
            await _loop;
        }

        // The gate and token source are left to the GC: callers may still be unwinding through them.
    }

    private SessionSnapshot RequireSession(string sessionId, out string showKey)
    {
        var snapshot = _snapshot;
        var session = _session;
        if (snapshot.Status != SessionStatus.Presenting || session is null)
        {
            throw new DomainException(ErrorCode.NoActiveSession, "No slideshow is active.");
        }

        if (snapshot.SessionId != sessionId || session.SessionId != sessionId)
        {
            throw new DomainException(ErrorCode.StaleSession, "That slideshow session has ended.");
        }

        showKey = session.ShowKey;
        return snapshot;
    }

    private void OnHint() => _hints.Writer.TryWrite(true);

    private async Task RunAsync()
    {
        var token = _stopping.Token;
        while (!token.IsCancellationRequested)
        {
            try
            {
                using var wake = CancellationTokenSource.CreateLinkedTokenSource(token);
                var hint = _hints.Reader.WaitToReadAsync(wake.Token).AsTask();
                await Task.WhenAny(hint, Task.Delay(_options.PollInterval, _time, wake.Token));
                await wake.CancelAsync();
                _hints.Reader.TryRead(out _);
                await RefreshAsync(token);
            }
            catch (OperationCanceledException)
            {
                // Stopping, or the losing side of the wait above.
            }
        }
    }

    private async Task LockedAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _stopping.Token);
        await _gate.WaitAsync(linked.Token);
        try
        {
            await action(linked.Token);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<DomainError?> RunCommandAsync(
        string clientId, PresenterCommand command, CancellationToken cancellationToken)
    {
        var snapshot = _snapshot;
        if (ValidateSession(snapshot, command) is { } invalid)
        {
            return invalid;
        }

        switch (command.Action)
        {
            case PresenterAction.Blackout or PresenterAction.Resume:
                return await SetBlackoutAsync(snapshot, command.Action == PresenterAction.Blackout, cancellationToken);
            case PresenterAction.TimerSet or PresenterAction.TimerPause or PresenterAction.TimerResume or PresenterAction.TimerReset:
                ChangeTimer(command);
                return null;
            case PresenterAction.Draw or PresenterAction.UndoDrawing or PresenterAction.ClearDrawings:
                return ChangeDrawings(snapshot, clientId, command);
            default:
                return await NavigateAsync(snapshot, command, cancellationToken);
        }
    }

    /// <summary>Changes only the host's clock; the presentation app is not involved.</summary>
    private void ChangeTimer(PresenterCommand command)
    {
        var now = _time.GetUtcNow();
        var timer = _session!.SharedTimer;
        timer = command.Action switch
        {
            PresenterAction.TimerSet => timer with { Minutes = command.Minutes },
            PresenterAction.TimerPause => timer.Pause(now),
            PresenterAction.TimerResume => timer.Resume(now),
            _ => timer.Reset(now),
        };
        _session = _session with { SharedTimer = timer };
        Publish(_snapshot with { SharedTimer = timer });
    }

    private DomainError? ChangeDrawings(SessionSnapshot snapshot, string clientId, PresenterCommand command)
    {
        if (!snapshot.Capabilities.Drawing)
        {
            return new DomainError(ErrorCode.UnsupportedSession, "Drawing is not available for this slideshow.");
        }

        var strokes = snapshot.Drawings?.Strokes ?? [];
        if (command.Action == PresenterAction.Draw)
        {
            if (command.Stroke is not { IsValid: true } stroke)
            {
                return new DomainError(ErrorCode.InvalidPayload, "The drawing is not valid.");
            }

            if (snapshot.IsBlackedOut)
            {
                return new DomainError(ErrorCode.BlackedOut, "Show the slide again before drawing.");
            }

            if (strokes.Count >= SlideDrawings.MaxStrokes)
            {
                return new DomainError(ErrorCode.LimitReached, "Remove a drawing before adding another.");
            }

            strokes = [.. strokes, stroke];
        }
        else if (strokes.Count > 0)
        {
            strokes = command.Action == PresenterAction.UndoDrawing ? [.. strokes.SkipLast(1)] : [];
        }

        PublishDrawings(strokes.Count == 0 ? null : new SlideDrawings(snapshot.Current!.SlideId, clientId, strokes));
        return null;
    }

    private void PublishDrawings(SlideDrawings? drawings)
    {
        _session = _session! with { Drawings = drawings };
        Publish(_snapshot with { Drawings = drawings });
    }

    /// <summary>Removes drawings whose author lost control or the connection.</summary>
    private void OnAccessChanged()
    {
        if (IsOrphaned(_snapshot.Drawings))
        {
            // Not awaited: a transfer raises this while it holds the gate.
            _ = RemoveOrphanedDrawingsAsync();
        }
    }

    private async Task RemoveOrphanedDrawingsAsync()
    {
        try
        {
            await LockedAsync(
                _ =>
                {
                    if (IsOrphaned(_snapshot.Drawings))
                    {
                        PublishDrawings(null);
                    }

                    return Task.CompletedTask;
                },
                CancellationToken.None);
        }
        catch (OperationCanceledException)
        {
            // Stopping; nothing is shown any more.
        }
    }

    private bool IsOrphaned(SlideDrawings? drawings) =>
        drawings is not null && Access.Find(drawings.ClientId) is not { CanControl: true, IsConnected: true };

    private async Task<DomainError?> NavigateAsync(
        SessionSnapshot snapshot, PresenterCommand command, CancellationToken cancellationToken)
    {
        if (ValidateTarget(snapshot, command, out var target) is { } invalid)
        {
            return invalid;
        }

        return await ApplyAsync(
            snapshot.SessionId!,
            state => state.Current?.SlideId == target!.SlideId,
            token => _adapter.NavigateAsync(_session!.ShowKey, target!.DeckIndex, token),
            "The slide change could not be confirmed. Check the current slide.",
            cancellationToken);
    }

    private async Task<DomainError?> SetBlackoutAsync(
        SessionSnapshot snapshot, bool blackout, CancellationToken cancellationToken)
    {
        if (!snapshot.Capabilities.Blackout)
        {
            return new DomainError(ErrorCode.UnsupportedSession, "Blackout is not available for this slideshow.");
        }

        return await ApplyAsync(
            snapshot.SessionId!,
            state => state.IsBlackedOut == blackout,
            token => _adapter.SetBlackoutAsync(_session!.ShowKey, blackout, token),
            "The screen change could not be confirmed. Check the screen.",
            cancellationToken);
    }

    /// <summary>
    /// Calls the engine at most once and succeeds only when a reading shows the wanted state.
    /// </summary>
    private async Task<DomainError?> ApplyAsync(
        string sessionId,
        Func<SessionSnapshot, bool> isReached,
        Func<CancellationToken, Task> call,
        string unconfirmed,
        CancellationToken cancellationToken)
    {
        bool IsConfirmed() => _snapshot.SessionId == sessionId && isReached(_snapshot);

        if (IsConfirmed())
        {
            return null;
        }

        try
        {
            await CallAsync(call, cancellationToken);
        }
        catch (AdapterException exception) when (exception.Failure == AdapterFailure.Busy)
        {
            return new DomainError(ErrorCode.Busy, "The presentation app is busy. Try again.");
        }
        catch (AdapterException)
        {
            // The change may or may not have happened. Report what the engine shows now; never retry.
            await ReadAndApplyAsync(cancellationToken);
            return IsConfirmed() ? null : new DomainError(ErrorCode.CommandFailed, unconfirmed);
        }

        return await ConfirmAsync(sessionId, IsConfirmed, cancellationToken)
            ? null
            : new DomainError(ErrorCode.CommandFailed, unconfirmed);
    }

    private static DomainError? ValidateSession(SessionSnapshot snapshot, PresenterCommand command)
    {
        if (snapshot.Status == SessionStatus.Unsupported)
        {
            return new DomainError(ErrorCode.UnsupportedSession, "This slideshow cannot be controlled.");
        }

        if (snapshot.Status != SessionStatus.Presenting || snapshot.Current is null)
        {
            return new DomainError(ErrorCode.NoActiveSession, "No slideshow is active.");
        }

        if (snapshot.SessionId != command.SessionId)
        {
            return new DomainError(ErrorCode.StaleSession, "That slideshow session has ended.");
        }

        return snapshot.Revision == command.ExpectedRevision
            ? null
            : new DomainError(ErrorCode.StaleRevision, "Refresh state before navigating.");
    }

    private static DomainError? ValidateTarget(SessionSnapshot snapshot, PresenterCommand command, out EligibleSlide? target)
    {
        target = null;
        if (!snapshot.Capabilities.Navigate)
        {
            return new DomainError(ErrorCode.UnsupportedSession, "Navigation is not available for this slideshow.");
        }

        if (snapshot.IsBlackedOut)
        {
            return new DomainError(ErrorCode.BlackedOut, "Show the slide again before changing it.");
        }

        target = command.Action switch
        {
            PresenterAction.Next => snapshot.Next,
            PresenterAction.Previous => snapshot.Previous,
            _ => snapshot.Slides.Find(command.SlideId),
        };
        if (target is not null)
        {
            return null;
        }

        return command.Action == PresenterAction.GotoSlide
            ? new DomainError(ErrorCode.InvalidSlide, "Slide is not part of this session.")
            : new DomainError(ErrorCode.AtBoundary, "There is no further slide in that direction.");
    }

    private async Task<bool> ConfirmAsync(string sessionId, Func<bool> isConfirmed, CancellationToken cancellationToken)
    {
        var started = _time.GetTimestamp();
        while (true)
        {
            await ReadAndApplyAsync(cancellationToken);
            if (isConfirmed())
            {
                return true;
            }

            if (_snapshot.SessionId != sessionId || _time.GetElapsedTime(started) >= _options.ConfirmationTimeout)
            {
                return false;
            }

            await Task.Delay(_options.ConfirmationInterval, _time, cancellationToken);
        }
    }

    private async Task ReadAndApplyAsync(CancellationToken cancellationToken)
    {
        AdapterReading reading;
        try
        {
            AdapterReading? result = null;
            await CallAsync(async token => result = await _adapter.ReadAsync(token), cancellationToken);
            reading = result!;
            _readFailures = 0;
        }
        catch (AdapterException exception)
        {
            // Keep the session through short busy periods, but stop claiming it is live after a few.
            if (++_readFailures >= _options.ToleratedReadFailures)
            {
                var reason = exception.Failure == AdapterFailure.Busy ? "presentation_app_busy" : "presentation_app_unreachable";
                PublishInactive(SessionStatus.Unavailable, reason);
                if (_readFailures == _options.ToleratedReadFailures)
                {
                    ReadFailed?.Invoke(exception);
                }
            }

            return;
        }

        Apply(reading);
        _lastStatus = reading.Status;
    }

    private void Apply(AdapterReading reading)
    {
        switch (reading.Status)
        {
            case AdapterStatus.Waiting:
                _session = null;
                PublishInactive(SessionStatus.Waiting, reading.Reason);
                break;
            case AdapterStatus.Unavailable:
                _session = null;
                PublishInactive(SessionStatus.Unavailable, reading.Reason);
                break;
            case AdapterStatus.Unsupported:
                if (reading.ShowKey is null || reading.ShowKey != _session?.ShowKey)
                {
                    _session = null;
                }

                PublishInactive(SessionStatus.Unsupported, reading.Reason);
                break;
            default:
                ApplyPresenting(reading);
                break;
        }
    }

    private void ApplyPresenting(AdapterReading reading)
    {
        _session = _session is { } existing && existing.ShowKey == reading.ShowKey
            ? existing.WithDeck(reading)
            : ActiveSession.Begin(reading, CreateAnchor());

        if (_session.Drawings is { } drawings && drawings.SlideId != reading.CurrentSlideId)
        {
            _session = _session with { Drawings = null };
        }

        var current = _session.Slides.Find(reading.CurrentSlideId);
        if (current is null)
        {
            PublishInactive(SessionStatus.Unsupported, "current_slide_hidden");
            return;
        }

        Publish(new SessionSnapshot
        {
            Revision = _snapshot.Revision,
            Status = SessionStatus.Presenting,
            SessionId = _session.SessionId,
            DeckRevision = _session.DeckRevision,
            PresentationName = reading.PresentationName,
            Slides = _session.Slides,
            Current = current,
            IsBlackedOut = reading.IsBlackedOut,
            SlideArea = reading.SlideArea,
            Drawings = _session.Drawings,
            Timer = _session.Timer,
            SharedTimer = _session.SharedTimer,
            Capabilities = reading.Capabilities,
            SpeakerNotesEnabled = _session.NotesShared && reading.Capabilities.SpeakerNotes,
        });
    }

    /// <summary>
    /// A show counts as observed from its start only when the previous reading proved it was not
    /// running yet: no show at all, or a different one.
    /// </summary>
    private TimerAnchor CreateAnchor() => new(
        _time.GetUtcNow(),
        _lastStatus is AdapterStatus.Waiting or AdapterStatus.Presenting
            ? TimerAnchorKind.ShowBegin
            : TimerAnchorKind.AttachedToExistingShow);

    private void PublishInactive(SessionStatus status, string? reason) =>
        Publish(new SessionSnapshot { Revision = _snapshot.Revision, Status = status, Reason = reason });

    private void Publish(SessionSnapshot next)
    {
        // SlideMap compares by reference, and ActiveSession reuses it until the deck really changes.
        if (next with { Revision = _snapshot.Revision } == _snapshot)
        {
            return;
        }

        var published = next with { Revision = _snapshot.Revision + 1 };
        _snapshot = published;
        SnapshotChanged?.Invoke(published);
    }

    /// <summary>
    /// Bounds an adapter call even if the adapter ignores cancellation, and turns a timeout into an
    /// explicit unknown outcome.
    /// </summary>
    private async Task CallAsync(Func<CancellationToken, Task> call, CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var work = call(limit.Token);
        try
        {
            await work.WaitAsync(_options.AdapterTimeout, _time, cancellationToken);
        }
        catch (TimeoutException exception)
        {
            await limit.CancelAsync();
            _ = work.ContinueWith(
                static task => _ = task.Exception,
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted,
                TaskScheduler.Default);
            throw new AdapterException(AdapterFailure.Timeout, "The presentation app did not answer in time.", exception);
        }
        catch (Exception exception) when (exception is not (AdapterException or OperationCanceledException))
        {
            // An adapter defect must surface as a failed read, not silently end the refresh loop.
            throw new AdapterException(AdapterFailure.Failed, "The presentation adapter failed.", exception);
        }
    }
}
