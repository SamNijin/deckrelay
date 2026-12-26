# Repository scripts

## build-all.ps1 (Windows)

```powershell
.\scripts\build-all.ps1
```

Runs the format, analysis, build and test checks for both applications, including the end-to-end tests. It then writes `DeckRelay.apk`, `DeckRelay-win-x64.zip` and `SHA256SUMS` to `artifacts/`, replacing that folder's previous contents. It needs Flutter 3.44.6, the Android SDK, JDK 17 and .NET SDK 10.0.4xx.

The script **has not been run on Windows yet**. Its individual commands pass on Linux, where the packaging and checksum steps are untested.

## check-apk.py (any platform)

```sh
python3 scripts/check-apk.py path/to/app-release.apk
```

Fails if the APK asks for an unexpected permission or contains Google's ML Kit, Play Services or data transport components. It needs `ANDROID_HOME` or `ANDROID_SDK_ROOT`.

## check-docs.py (any platform)

```sh
python3 scripts/check-docs.py
```

Checks feature and bug records, test IDs and relative links. It checks structure only, not whether the applications work.
