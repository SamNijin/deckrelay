# DeckRelay desktop companion

A Windows app that reads and controls the slideshow already running in desktop PowerPoint, and serves it to paired phones over the local network.

**Status:** V1.0 and V1.1 are implemented and will be released together as V1.1.0. The server, session logic and view model are tested with synthetic slides. The PowerPoint adapter **has not passed its checks with real PowerPoint**, and [BUG-0001](../docs/bugs/BUG-0001-powerpoint-attach.md) is still open. See the [manual acceptance plan](../docs/development/MANUAL_ACCEPTANCE.md).

## Requirements

- .NET SDK 10.0.4xx, pinned in `global.json`
- Windows 10 or 11 to run the app; desktop PowerPoint for real slideshows
- Linux and macOS can build everything and run all tests except those marked `WindowsFact`

## Build and test

```sh
cd desktop_companion
dotnet restore DeckRelay.sln --locked-mode
dotnet build DeckRelay.sln -c Release --no-restore
dotnet test DeckRelay.sln -c Release --no-build
dotnet format DeckRelay.sln --verify-no-changes
```

After changing a package, run `dotnet restore DeckRelay.sln --force-evaluate` and commit the lock files.

## Run on Windows

```powershell
dotnet run --project src/DeckRelay.Desktop            # PowerPoint
dotnet run --project src/DeckRelay.Desktop -- --mock  # synthetic slides, no Office
```

1. Choose the network that the phone also uses and select **Start connection**. If Windows asks, allow private networks only.
2. Scan the QR code with the phone. The code works once and expires after 120 seconds.
3. Start the slideshow in PowerPoint with F5.
4. To show speaker notes on the phone, turn on sharing. It is off again for every new slideshow.

**Stop connection** and **Revoke phone** end the phone's access at once. Every Start creates a new certificate, so pair again afterwards. Run DeckRelay with the same privileges as PowerPoint: an elevated process cannot see a normal one.

## Run the synthetic host anywhere

```sh
dotnet run --project src/DeckRelay.DevHost                          # this computer only
dotnet run --project src/DeckRelay.DevHost -- --address 192.168.1.5 # real phone, same network
```

It prints the pairing payload as JSON and reads commands such as `show 5`, `goto 9`, `notes on` and `end`. Use `--help` for the list.

## Package

```sh
dotnet publish src/DeckRelay.Desktop -c Release -r win-x64 --self-contained -o artifacts/desktop
```

The result includes .NET and is about 200 MB. It is **not signed**, so Windows SmartScreen will warn. Copy or extract the whole folder: `DeckRelay.exe` does not start without the files next to it. If the start fails, see `%LOCALAPPDATA%\DeckRelay\error.log`.

## Projects

| Project | Responsibility |
|---|---|
| `src/DeckRelay.Core` | Adapter boundary, session and revisions, navigation, preview and notes policy |
| `src/DeckRelay.PowerPoint` | PowerPoint automation on one STA thread |
| `src/DeckRelay.Mock` | Synthetic adapter |
| `src/DeckRelay.Server` | TLS, pairing, REST, WebSocket, host lifecycle |
| `src/DeckRelay.Desktop` | WPF window and composition |
| `src/DeckRelay.DevHost` | Console host for development; not released |

Core has no WPF, ASP.NET or Office dependency. Decisions are recorded in the [ADR index](../docs/architecture/adr/README.md).

## Known limits

- One standard linear slideshow at a time. Custom shows, slide ranges and kiosk mode are refused.
- Navigation is per slide, not per animation step. Previews are static images.
- After editing slide content during a show, select **Reload slide images**.
