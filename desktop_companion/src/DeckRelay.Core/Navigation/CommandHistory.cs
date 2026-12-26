namespace DeckRelay.Core.Navigation;

/// <summary>
/// Bounded memory of completed commands so a repeated request ID gets its first result instead of
/// moving the show again. Not thread-safe: the coordinator's gate owns it.
/// </summary>
internal sealed class CommandHistory(int capacity)
{
    private readonly Dictionary<(string Client, string Session, string Request), CommandResult> _results = [];
    private readonly Queue<(string Client, string Session, string Request)> _order = new();

    public CommandResult? Find(string clientId, NavigationCommand command) =>
        _results.GetValueOrDefault((clientId, command.SessionId, command.RequestId));

    public void Remember(string clientId, NavigationCommand command, CommandResult result)
    {
        var key = (clientId, command.SessionId, command.RequestId);
        if (!_results.TryAdd(key, result))
        {
            return;
        }

        _order.Enqueue(key);
        if (_order.Count > capacity)
        {
            _results.Remove(_order.Dequeue());
        }
    }
}
