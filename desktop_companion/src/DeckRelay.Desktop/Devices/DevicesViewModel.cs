using System.Collections.ObjectModel;
using DeckRelay.Core.Authorization;
using DeckRelay.Desktop.ViewModels;
using DeckRelay.Server;

namespace DeckRelay.Desktop.Devices;

/// <summary>
/// The operator's control over paired devices. Every action goes to the host, and the list and the
/// activity entries come from what the register then really says.
/// </summary>
public sealed class DevicesViewModel
{
    private readonly CompanionHost _host;
    private readonly Func<string, bool> _confirm;
    private readonly Action<string> _log;
    private IReadOnlyList<ClientAccess> _known = [];

    internal DevicesViewModel(CompanionHost host, Func<string, bool> confirm, Action<string> log)
    {
        _host = host;
        _confirm = confirm;
        _log = log;
    }

    public ObservableCollection<DeviceViewModel> Items { get; } = [];

    /// <summary>Takes over the register's current content. Returns whether a device was added.</summary>
    internal bool Refresh()
    {
        var current = _host.Coordinator.Access.Clients;
        foreach (var change in AccessChanges.Describe(_known, current))
        {
            _log(change);
        }

        _known = current;

        // Items are updated in place, so the window keeps keyboard focus.
        foreach (var gone in Items.Where(item => !current.Any(client => client.ClientId == item.ClientId)).ToArray())
        {
            Items.Remove(gone);
        }

        var added = false;
        foreach (var client in current)
        {
            if (Items.FirstOrDefault(item => item.ClientId == client.ClientId) is { } item)
            {
                item.Update(client);
            }
            else
            {
                Items.Add(new DeviceViewModel(this, client));
                added = true;
            }
        }

        return added;
    }

    internal bool ConfirmRevokeAll() => _confirm("Revoke all devices? They must be paired again to connect.");

    internal async Task GiveControlAsync(ClientAccess client)
    {
        var presenter = _host.Coordinator.Access.Clients.FirstOrDefault(other => other.CanControl);
        if (presenter is not null
            && !_confirm($"Give control to device {client.Number}? Device {presenter.Number} can then only watch."))
        {
            return;
        }

        if (!await _host.Coordinator.TransferControlAsync(client.ClientId, CancellationToken.None))
        {
            _log($"Device {client.Number} is no longer paired. Control did not change.");
        }
    }

    internal void Dismiss(ClientAccess client) => _host.Coordinator.Access.DismissRequest(client.ClientId);

    internal void AllowNotes(ClientAccess client, bool allowed) =>
        _host.Coordinator.Access.SetNotesGranted(client.ClientId, allowed);

    internal void Revoke(ClientAccess client)
    {
        if (_confirm($"Revoke device {client.Number}? It must be paired again to connect."))
        {
            _host.Pairing.Revoke(client.ClientId);
        }
    }
}
