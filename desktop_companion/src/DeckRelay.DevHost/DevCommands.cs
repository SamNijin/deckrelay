using System.Globalization;
using DeckRelay.Core.Adapters;
using DeckRelay.Mock;
using DeckRelay.Server;
using DeckRelay.Server.Serialization;

namespace DeckRelay.DevHost;

/// <summary>Stands in for the operator and the PC keyboard.</summary>
internal sealed class DevCommands(CompanionHost host, MockPresentationAdapter adapter)
{
    public const string Usage = """
        DeckRelay development host (synthetic content only)
          --address IP   private or loopback address to listen on (default 127.0.0.1)
          --port N       TCP port, 0 for any free port (default 8765)
          --plaintext    HTTP instead of HTTPS; loopback only
        Commands on standard input:
          show [N] | show43 [N]   start the 16:9 or 4:3 deck at deck index N
          goto N                  change the slide as the PC keyboard would
          black on|off            black out the screen as the B key on the PC would
          end                     end the show
          notes on|off            share speaker notes for this session
          busy on|off             simulate a busy presentation app
          edit                    change slide content (new deck revision)
          pair                    print a new pairing payload
          devices                 list paired devices, numbered from 1
          control N               give control to device N
          grant N on|off          let viewer N read shared speaker notes
          revoke [N]              revoke device N, or all devices
          status                  print revision and slide
          quit
        """;

    public async Task<object> RunAsync(string line)
    {
        var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var argument = words.ElementAtOrDefault(1);
        switch (words.FirstOrDefault())
        {
            case "show":
                adapter.StartShow(SyntheticDeck.Widescreen, Index(argument ?? "1"));
                break;
            case "show43":
                adapter.StartShow(SyntheticDeck.Standard, Index(argument ?? "1"));
                break;
            case "goto":
                adapter.NavigateExternally(Index(argument));
                break;
            case "black":
                adapter.SetBlackoutExternally(argument == "on");
                break;
            case "end":
                adapter.EndShow();
                break;
            case "notes":
                await host.Coordinator.SetNotesSharingAsync(argument == "on", CancellationToken.None);
                break;
            case "busy":
                adapter.Fault = argument == "on" ? AdapterFailure.Busy : null;
                break;
            case "edit":
                adapter.ChangeContent();
                break;
            case "pair":
                return new { ok = true, qrPayload = host.CreatePairingPayload() };
            case "devices":
                return new
                {
                    ok = true,
                    devices = host.Coordinator.Access.Clients.Select(
                        client => new { client.Number, role = Protocol.Wire(client.Role), client.NotesGranted, client.IsConnected, client.ControlRequested }),
                };
            case "control":
                await host.Coordinator.TransferControlAsync(Device(argument), CancellationToken.None);
                break;
            case "grant":
                host.Coordinator.Access.SetNotesGranted(Device(argument), words.ElementAtOrDefault(2) == "on");
                break;
            case "revoke" when argument is not null:
                host.Pairing.Revoke(Device(argument));
                break;
            case "revoke":
                host.Pairing.RevokeAll();
                break;
            case "status":
                break;
            default:
                return new { ok = false, message = Usage };
        }

        await host.Coordinator.RefreshAsync(CancellationToken.None);
        var snapshot = host.Coordinator.Snapshot;
        return new { ok = true, revision = snapshot.Revision, status = snapshot.Status.ToString(), slideId = snapshot.Current?.SlideId, blackedOut = snapshot.IsBlackedOut, pointer = host.LaserPointer.Current, drawings = snapshot.Drawings?.Strokes.Count ?? 0 };
    }

    private string Device(string? number) => host.Coordinator.Access.Clients[Index(number) - 1].ClientId;

    private static int Index(string? value) => int.Parse(value ?? "", CultureInfo.InvariantCulture);
}
