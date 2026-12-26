using System.Globalization;

namespace DeckRelay.Core.Authorization;

/// <summary>
/// Describes what really changed between two readings of the register, for the operator's activity
/// list. Uses device numbers only: no names, credentials or content.
/// </summary>
public static class AccessChanges
{
    public static IReadOnlyList<string> Describe(IReadOnlyList<ClientAccess> before, IReadOnlyList<ClientAccess> after)
    {
        var changes = new List<string>();
        var known = before.ToDictionary(client => client.ClientId);
        foreach (var client in after)
        {
            var name = string.Create(CultureInfo.InvariantCulture, $"Device {client.Number}");
            if (!known.Remove(client.ClientId, out var old))
            {
                changes.Add($"{name} paired as {(client.CanControl ? "presenter" : "viewer")}.");
                continue;
            }

            if (client.Role != old.Role)
            {
                changes.Add(client.CanControl ? $"{name} is now the presenter." : $"{name} is now a viewer.");
            }

            if (client.NotesGranted != old.NotesGranted)
            {
                changes.Add(client.NotesGranted ? $"{name} may read shared notes." : $"{name} may no longer read notes as a viewer.");
            }

            if (client.ControlRequested && !old.ControlRequested)
            {
                changes.Add($"{name} asks for control.");
            }
        }

        changes.AddRange(known.Values.Select(
            client => string.Create(CultureInfo.InvariantCulture, $"Access of device {client.Number} ended.")));
        return changes;
    }
}
