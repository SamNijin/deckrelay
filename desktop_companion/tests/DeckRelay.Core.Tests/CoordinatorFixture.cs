using DeckRelay.Core.Navigation;
using DeckRelay.Core.Session;
using DeckRelay.Mock;

namespace DeckRelay.Core.Tests;

/// <summary>Coordinator over the synthetic engine. Tests refresh explicitly unless they start the loop.</summary>
internal sealed class CoordinatorFixture : IAsyncDisposable
{
    public CoordinatorFixture(CoordinatorOptions? options = null, TimeProvider? time = null)
    {
        Coordinator = new SessionCoordinator(Adapter, time, options ?? new CoordinatorOptions
        {
            ConfirmationTimeout = TimeSpan.FromMilliseconds(60),
            ConfirmationInterval = TimeSpan.FromMilliseconds(5),
        });
        Coordinator.SnapshotChanged += Published.Add;
        Coordinator.Access.Add("client", "Presenter phone");
    }

    public MockPresentationAdapter Adapter { get; } = new();

    public SessionCoordinator Coordinator { get; }

    public List<SessionSnapshot> Published { get; } = [];

    public SessionSnapshot Snapshot => Coordinator.Snapshot;

    public static CancellationToken Token => CancellationToken.None;

    public Task RefreshAsync() => Coordinator.RefreshAsync(Token);

    public async Task PresentAsync(int deckIndex = 1, SyntheticDeck? deck = null)
    {
        Adapter.StartShow(deck ?? SyntheticDeck.Widescreen, deckIndex);
        await RefreshAsync();
    }

    public PresenterCommand Command(PresenterAction action, string? slideId = null, string? requestId = null) => new(
        requestId ?? Guid.NewGuid().ToString("N"),
        Snapshot.SessionId ?? "none",
        Snapshot.Revision,
        action,
        slideId);

    public Task<CommandResult> SendAsync(PresenterAction action, string? slideId = null) =>
        Coordinator.ExecuteAsync("client", Command(action, slideId), Token);

    public ValueTask DisposeAsync() => Coordinator.DisposeAsync();
}
