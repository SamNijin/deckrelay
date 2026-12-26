# Third-party notices and reference policy

This repository contains no third-party source code, binaries, presentation files or assets. The implementation and interface are original. The build tools download the dependencies below.

The project itself uses the [MIT license](LICENSE), copyright SamNijin. License text source: https://opensource.org/license/mit.

## Research references (not bundled dependencies)

| Project | Observed license | Reference |
|---|---|---|
| Cuewand | MIT | https://github.com/TomerIL/cuewand |
| SlideCue | Apache-2.0 | https://github.com/Lab271/labs-slidecue |
| Slides Remote | Apache-2.0 | https://github.com/HouariZegai/slides-remote |
| Presentation Remote | MIT | https://github.com/ttomohisa/htmlapps-presentation-remote |
| PowerPoint Remote | Not verified; archived | https://github.com/JensKrumsieck/PowerPoint-Remote |

Research references are not endorsements or a license to copy unlicensed code. Verify the exact commit and dependency licenses before code reuse. Preserve required notices/attributions; obtain maintainer review for GPL, restrictive, unlicensed or incompatible material. Follow our security contract rather than adopting reference networking blindly.

## Dependency inventory

Direct dependencies, checked on 2026-12-26 against the license file or metadata of each version. The lock files list every transitive version.

### Distributed with the mobile app

| Component / version | Upstream URL | License/SPDX |
|---|---|---|
| Flutter 3.44.6 | https://github.com/flutter/flutter | BSD-3-Clause |
| camera 0.12.2 | https://pub.dev/packages/camera | BSD-3-Clause |
| crypto 3.0.8 | https://pub.dev/packages/crypto | BSD-3-Clause |
| flutter_riverpod 3.5.0 | https://pub.dev/packages/flutter_riverpod | MIT |
| flutter_secure_storage 11.2.0 | https://pub.dev/packages/flutter_secure_storage | BSD-3-Clause |
| shared_preferences 2.5.6 | https://pub.dev/packages/shared_preferences | BSD-3-Clause |
| wakelock_plus 1.8.2 | https://pub.dev/packages/wakelock_plus | BSD-3-Clause |
| zxing2 0.2.4 | https://pub.dev/packages/zxing2 | BSD-3-Clause; Dart port of ZXing (Apache-2.0) |

The other Dart packages in the lock file use BSD, MIT or Apache-2.0 licenses, except `dbus` (MPL-2.0), which is used only on Linux.

Gradle adds 109 Android libraries, such as AndroidX CameraX, Tink and Guava. Their published metadata was reviewed on 2026-12-26: all use Apache-2.0, except the Protocol Buffers part of AndroidX DataStore (BSD-3-Clause). CameraX also contains [libyuv](https://chromium.googlesource.com/libyuv/libyuv/) (BSD-3-Clause). The [full list](mobile_app/assets/licenses/android_libraries.txt) is part of the app, and CI fails if a library is missing from it or has an unknown license.

### Distributed with the desktop companion

| Component / version | Upstream URL | License/SPDX |
|---|---|---|
| .NET 10, ASP.NET Core and WPF | https://github.com/dotnet | MIT |
| QRCoder 1.10.0 | https://github.com/Shane32/QRCoder | MIT |

Microsoft PowerPoint is not included. The companion automates the user's installed copy.

### Used only for tests and builds

| Component / version | License/SPDX |
|---|---|
| flutter_lints 6 | BSD-3-Clause |
| Microsoft.NET.Test.Sdk 18.13.0 | MIT |
| xunit 2.9.3, xunit.runner.visualstudio 4.0.2 | Apache-2.0 |

GitHub Actions are pinned to commits in [.github](.github/workflows/README.md), and no action source is included.

## License texts in the packages

- **Android app:** the info button on the connect screen opens all license texts. Flutter collects those of the Dart packages and its engine; the rest are in [assets/licenses](mobile_app/assets/licenses).
- **Windows package:** the `licenses` folder contains the texts for DeckRelay, .NET, ASP.NET Core, Windows Desktop and QRCoder, including the third-party notices of .NET.

After a change to the app's dependencies, build the APK, run `python3 scripts/android-licenses.py --update` and review the difference.
