using DeckRelay.Core.Authorization;
using DeckRelay.Core.Session;

namespace DeckRelay.Core.Pointer;

/// <summary>Place on the slide, from 0 to 1 in both directions, starting at the top left.</summary>
public readonly record struct SlidePoint(double X, double Y)
{
    public bool IsOnSlide => X is >= 0 and <= 1 && Y is >= 0 and <= 1;
}

/// <summary>
/// The presenter's pointer on the current slide. It disappears by itself when the slide, the
/// session, the role or the connection changes, and when the phone goes silent.
/// </summary>
public sealed class PointerService : IDisposable
{
    /// <summary>A phone repeats a resting pointer more often than this.</summary>
    public static readonly TimeSpan SilenceLimit = TimeSpan.FromSeconds(2);

    public const int MaxMovesPerSecond = 60;

    private readonly SessionCoordinator _coordinator;
    private readonly TimeProvider _time;
    private readonly ITimer _silence;
    private readonly Lock _lock = new();
    private Mark? _mark;
    private long _windowStart;
    private int _movesInWindow;

    public PointerService(SessionCoordinator coordinator, TimeProvider? time = null)
    {
        _coordinator = coordinator;
        _time = time ?? TimeProvider.System;
        _silence = _time.CreateTimer(_ => ClearIf(IsSilent), null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        _coordinator.SnapshotChanged += OnSnapshot;
        _coordinator.Access.Changed += OnAccess;
    }

    private sealed record Mark(string ClientId, string SessionId, string SlideId, SlidePoint Point, long At);

    /// <summary>Raised after the pointer moved or disappeared. Read <see cref="Current"/> for the latest place.</summary>
    public event Action? Changed;

    public SlidePoint? Current
    {
        get
        {
            lock (_lock)
            {
                return _mark?.Point;
            }
        }
    }

    /// <summary>
    /// Shows the pointer. Returns false and changes nothing when the client may not point, the slide
    /// is not the one showing, the place is off the slide or moves arrive too fast.
    /// </summary>
    public bool Move(string clientId, string sessionId, string slideId, SlidePoint point)
    {
        lock (_lock)
        {
            // Checked inside the lock: a change after this waits for it and then clears the mark.
            var mark = new Mark(clientId, sessionId, slideId, point, _time.GetTimestamp());
            if (!point.IsOnSlide || !IsAllowed(mark) || !TakeMove())
            {
                return false;
            }

            _mark = mark;
            _silence.Change(SilenceLimit, Timeout.InfiniteTimeSpan);
        }

        Changed?.Invoke();
        return true;
    }

    /// <summary>Hides the pointer of this client.</summary>
    public void Stop(string clientId) => ClearIf(mark => mark.ClientId == clientId);

    public void Dispose()
    {
        _coordinator.SnapshotChanged -= OnSnapshot;
        _coordinator.Access.Changed -= OnAccess;
        _silence.Dispose();
    }

    private void OnSnapshot(SessionSnapshot snapshot) => OnAccess();

    private void OnAccess() => ClearIf(mark => !IsAllowed(mark));

    private bool IsSilent(Mark mark) => _time.GetElapsedTime(mark.At) >= SilenceLimit;

    private bool IsAllowed(Mark mark)
    {
        var snapshot = _coordinator.Snapshot;
        return snapshot is { Status: SessionStatus.Presenting, IsBlackedOut: false, Capabilities.LaserPointer: true }
            && snapshot.SessionId == mark.SessionId
            && snapshot.Current?.SlideId == mark.SlideId
            && _coordinator.Access.Find(mark.ClientId) is { CanControl: true, IsConnected: true };
    }

    private bool TakeMove()
    {
        if (_movesInWindow == 0 || _time.GetElapsedTime(_windowStart) >= TimeSpan.FromSeconds(1))
        {
            _windowStart = _time.GetTimestamp();
            _movesInWindow = 0;
        }

        return ++_movesInWindow <= MaxMovesPerSecond;
    }

    private void ClearIf(Func<Mark, bool> condition)
    {
        lock (_lock)
        {
            if (_mark is not { } mark || !condition(mark))
            {
                return;
            }

            _mark = null;
        }

        Changed?.Invoke();
    }
}
