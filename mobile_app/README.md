# DeckRelay mobile app

The Android app that shows and controls the slideshow running on a paired Windows computer. It talks only to that computer, over pinned HTTPS and WSS on the local network.

**Status:** V1.0 and V1.1 are implemented and will be released together as V1.1.0. Unit, widget and end-to-end tests pass with synthetic slides. The app **has not been run on a physical phone**. See the [manual acceptance plan](../docs/development/MANUAL_ACCEPTANCE.md).

## Requirements

- Flutter 3.44.6 (Dart 3.12)
- Android SDK and JDK 17 to build the APK
- .NET SDK 10.0.4xx for the end-to-end tests only

## Build and test

```sh
cd mobile_app
flutter pub get
dart format --output=none --set-exit-if-changed lib test
flutter analyze
flutter test
flutter build apk --release
python3 ../scripts/check-apk.py build/app/outputs/flutter-apk/app-release.apk
```

`flutter test` skips the end-to-end tests unless it can find the development host. To run them:

```sh
dotnet build ../desktop_companion/src/DeckRelay.DevHost -c Release -o /tmp/devhost
DECKRELAY_DEV_HOST=/tmp/devhost/DeckRelay.DevHost.dll flutter test test/e2e
```

They connect the app's real networking and state to the real .NET server over TLS. Only the slides, secure storage and camera are replaced.

## Run without PowerPoint

1. Start the synthetic host on your computer's LAN address, as described in the [companion README](../desktop_companion/README.md#run-the-synthetic-host-anywhere).
2. Run `flutter run` with a phone on the same network.
3. The host prints the pairing details as JSON. Turn that text into a QR code, or select **Enter details manually**.

The host name and presentation name start with `[MOCK]`.

## Signing

Release builds use the key described in `android/key.properties` (`storeFile`, `storePassword`, `keyAlias`, `keyPassword`). Git ignores that file. Without it, the build uses the local debug key and is suitable **for testing only**.

## Permissions and data

| Permission | Use |
|---|---|
| Internet | Connection to the paired computer |
| Camera | Reading the pairing code; manual entry works without it |
| Network state | Added by an Android library; it only reports whether a network is available |

- There is no analytics, account or cloud service. Cleartext traffic and backups are off.
- The pairing credential is in Android's secure storage. Notes and slide images are only in memory.

## Structure

| Path | Responsibility |
|---|---|
| `lib/app` | Startup, theme, choice of screen, and the ports that tests replace |
| `lib/core` | Pinned transport, backoff, credentials, clock, keeping the screen awake |
| `lib/features/connection` | QR and manual pairing |
| `lib/features/session` | Confirmed state, commands, reconnect |
| `lib/features/{preview,notes,timer}` | Slide images, speaker notes, elapsed time and countdown |
| `lib/features/{presentation,slide_picker}` | Presenter, clicker and teleprompter modes, slide picker |
| `lib/features/settings` | Local preferences |

## Known limits

- One paired computer at a time, Android only.
- Previews are static images. Animations and video are not shown.
- Restarting the connection on the computer requires pairing again.
