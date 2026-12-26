namespace DeckRelay.Core.Authorization;

/// <summary>
/// Sole owner of client roles. Reads always return the current rights, so callers check at the
/// moment of use and never keep a copy.
/// </summary>
public sealed class AccessRegister
{
    private readonly Lock _lock = new();
    private readonly List<ClientAccess> _clients = [];
    private int _lastNumber;

    /// <summary>Raised after any change, outside the lock.</summary>
    public event Action? Changed;

    /// <summary>Clients in pairing order.</summary>
    public IReadOnlyList<ClientAccess> Clients
    {
        get
        {
            lock (_lock)
            {
                return [.. _clients];
            }
        }
    }

    public ClientAccess? Find(string clientId)
    {
        lock (_lock)
        {
            return _clients.Find(client => client.ClientId == clientId);
        }
    }

    /// <summary>Adds a client. It becomes the presenter only when there is none.</summary>
    public ClientAccess Add(string clientId, string name)
    {
        ClientAccess added;
        lock (_lock)
        {
            var role = _clients.Exists(client => client.CanControl) ? ClientRole.Viewer : ClientRole.Presenter;
            added = new ClientAccess(clientId, ++_lastNumber, name, role);
            _clients.Add(added);
        }

        Changed?.Invoke();
        return added;
    }

    /// <summary>Removes a client. Nobody inherits control; the operator decides who gets it.</summary>
    public bool Remove(string clientId)
    {
        lock (_lock)
        {
            if (_clients.RemoveAll(client => client.ClientId == clientId) == 0)
            {
                return false;
            }
        }

        Changed?.Invoke();
        return true;
    }

    /// <summary>Lets a viewer read notes while they are shared. Returns false for an unknown client.</summary>
    public bool SetNotesGranted(string clientId, bool granted) =>
        Update(clientId, client => client with { NotesGranted = granted });

    public bool SetConnected(string clientId, bool connected) =>
        Update(clientId, client => client with { IsConnected = connected });

    /// <summary>Records that a viewer wants control. Only the operator can grant it.</summary>
    public bool RequestControl(string clientId) =>
        Update(clientId, client => client with { ControlRequested = !client.CanControl });

    public bool DismissRequest(string clientId) =>
        Update(clientId, client => client with { ControlRequested = false });

    /// <summary>
    /// Makes one client the presenter and every other a viewer. Only the coordinator calls this, so
    /// that a transfer never overlaps a running command.
    /// </summary>
    internal bool TransferControl(string clientId) => Update(
        clientId,
        client => client with { Role = ClientRole.Presenter, ControlRequested = false },
        other => other with { Role = ClientRole.Viewer });

    private bool Update(
        string clientId, Func<ClientAccess, ClientAccess> change, Func<ClientAccess, ClientAccess>? changeOthers = null)
    {
        var changed = false;
        lock (_lock)
        {
            if (!_clients.Exists(client => client.ClientId == clientId))
            {
                return false;
            }

            for (var index = 0; index < _clients.Count; index++)
            {
                var before = _clients[index];
                var after = before.ClientId == clientId ? change(before) : changeOthers?.Invoke(before) ?? before;
                changed |= after != before;
                _clients[index] = after;
            }
        }

        if (changed)
        {
            Changed?.Invoke();
        }

        return true;
    }
}
