# DeckRelay

Control a PowerPoint slideshow from your Android phone over your own Wi-Fi. No account, cloud service, ads or tracking.

[![Desktop](https://github.com/SamNijin/deckrelay/actions/workflows/desktop.yml/badge.svg?branch=main)](https://github.com/SamNijin/deckrelay/actions/workflows/desktop.yml)
[![Mobile](https://github.com/SamNijin/deckrelay/actions/workflows/mobile.yml/badge.svg?branch=main)](https://github.com/SamNijin/deckrelay/actions/workflows/mobile.yml)
[![Documentation](https://github.com/SamNijin/deckrelay/actions/workflows/docs-check.yml/badge.svg?branch=main)](https://github.com/SamNijin/deckrelay/actions/workflows/docs-check.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)

> **V1.0 is in development and has not been released.** The code for all V1.0 features is written and passes its automated tests with synthetic slides. It **has not been tested with real PowerPoint or on a physical phone**, so do not rely on it for a real presentation yet.

## Features

- **See your slides:** current, previous and next slide as still images.
- **Move through the show:** Next, Previous, or jump to any visible slide. The phone always follows the real slideshow, including changes made on the computer.
- **Read your notes:** speaker notes appear only after you allow them on the computer, separately for each slideshow.
- **Keep time:** elapsed time and an optional countdown.
- **Choose a layout:** presenter, clicker with large buttons, or teleprompter.
- **Recover from Wi-Fi loss:** the phone reconnects and shows the actual slide before the buttons work again.

Animations and video are not shown on the phone. V1.0 supports one phone at a time. The development version can pair more phones that only watch, but it cannot hand over control from the companion window yet.

## How it works

```text
Android phone  <-- encrypted, local network only -->  Windows companion  <-->  PowerPoint
```

1. Start the connection in the Windows companion.
2. Scan its QR code with the phone. The code works once and expires after two minutes.
3. Start your slideshow in PowerPoint and control it from the phone.

The QR code tells the phone exactly which computer to trust. You can revoke access at any time. Notes and slide images are never saved on the phone. The [security policy](SECURITY.md) has the details.

## Requirements

| | |
|---|---|
| Computer | Windows 10 or 11 with desktop PowerPoint |
| Phone | Android 7.0 or later |
| Network | Both devices on the same private Wi-Fi or hotspot |

## Try a test build

There is no release to download yet. Maintainers can build test packages with the [Build apps](https://github.com/SamNijin/deckrelay/actions/workflows/build.yml) workflow. Everyone signed in to GitHub can download them from the finished run, under **Artifacts**, for one day.

1. Unpack the Windows package and run `DeckRelay.exe --mock`. This uses synthetic slides and does not need PowerPoint. Without `--mock`, it uses PowerPoint.
2. Install the APK on the phone and scan the code.

The Windows package is not signed and the APK has a debug signature, so both systems show a warning. When Windows Firewall asks, allow private networks only.

If something does not work, see [troubleshooting](docs/troubleshooting.md) or [open an issue](https://github.com/SamNijin/deckrelay/issues).

## Build from source

You need Flutter 3.44.6, the Android SDK, JDK 17 and .NET SDK 10.0.4xx.

```sh
# Windows companion: builds and tests on any platform, runs on Windows
cd desktop_companion
dotnet build DeckRelay.sln -c Release
dotnet test DeckRelay.sln -c Release --no-build

# Android app
cd ../mobile_app
flutter pub get
flutter test
flutter build apk --release
```

On Windows, `.\scripts\build-all.ps1` checks and packages both. The [desktop](desktop_companion/README.md) and [mobile](mobile_app/README.md) guides cover running without PowerPoint, end-to-end tests and signing.

## Repository

| Folder | Content |
|---|---|
| [desktop_companion](desktop_companion/README.md) | Windows companion: C#, .NET 10, WPF |
| [mobile_app](mobile_app/README.md) | Android app: Flutter |
| [protocol](protocol/README.md) | Messages that both applications share |
| [docs](docs/README.md) | Specification, architecture, features, bugs |
| [scripts](scripts/README.md) | Build and check scripts |

## Status and roadmap

| Version | Plan | State |
|---|---|---|
| V1.0 | Everything listed above | Code complete; [real-device tests](docs/development/MANUAL_ACCEPTANCE.md) open |
| V1.1 | Blackout, several devices with roles, shared timer, laser pointer, annotations | In progress |
| V1.2 | Custom layouts, gestures, iOS and tablets, browser remote | Not started |
| V2.0 | LibreOffice, Keynote and Google Slides | Exploration |

The [feature index](docs/features/README.md) shows the state and test results of each feature. See also the [roadmap](ROADMAP.md), [changelog](CHANGELOG.md) and [release checklist](docs/development/TESTING_AND_RELEASE.md).

## Contributing

Contributions are welcome, and most work needs neither Windows nor PowerPoint. Start with the [contribution guide](CONTRIBUTING.md), and open pull requests against `develop`. Please follow the [code of conduct](CODE_OF_CONDUCT.md).

Do not report security problems in a public issue. Follow the [security policy](SECURITY.md) instead.

## License

[MIT](LICENSE), copyright SamNijin. Dependencies are listed in the [third-party notices](THIRD_PARTY_NOTICES.md).

DeckRelay is an independent project and is not affiliated with Microsoft. PowerPoint is a trademark of Microsoft.
