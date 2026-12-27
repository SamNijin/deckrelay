# Repository scripts

## build-all.ps1 (Windows)

```powershell
.\scripts\build-all.ps1
```

Runs the format, analysis, build and test checks for both applications, including the end-to-end tests. It then writes `DeckRelay.apk`, `DeckRelay-win-x64.zip` and `SHA256SUMS` to `artifacts/`, replacing that folder's previous contents. It needs Flutter 3.44.6, the Android SDK, JDK 17 and .NET SDK 10.0.4xx.

The script **has not been run on Windows yet**. Its individual commands pass on Linux, where the packaging and checksum steps are untested.

## android-licenses.py (any platform)

```sh
python3 scripts/android-licenses.py
```

Fails if the app does not list the license of an Android library in the release build, or if a license is unknown. Run it after `flutter build apk --release`. After a dependency change, run it with `--update` and review the difference.

## build-icons.py (needs Inkscape and Pillow)

```sh
python3 scripts/build-icons.py
```

Draws the logo in `docs/brand/` and all icons of both apps. Run it after changing the logo in the script, and commit the results. Icons below 64 pixels use a simplified logo.

## check-apk.py (any platform)

```sh
python3 scripts/check-apk.py path/to/app-release.apk
```

Fails if the APK asks for an unexpected permission or contains Google's ML Kit, Play Services or data transport components. It needs `ANDROID_HOME` or `ANDROID_SDK_ROOT`.

## clean-artifacts.sh (Linux, needs the GitHub CLI)

```sh
DRY_RUN=1 scripts/clean-artifacts.sh SamNijin/deckrelay 24
```

Deletes workflow artifacts older than the given number of hours. With `DRY_RUN=1` it only lists them. The **Clean artifacts** workflow runs it twice a day.

## check-docs.py (any platform)

```sh
python3 scripts/check-docs.py
```

Checks feature and bug records, test IDs and relative links. It checks structure only, not whether the applications work.
