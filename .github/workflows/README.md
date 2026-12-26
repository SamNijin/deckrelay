# CI workflows

Every pull request and every push to `main` runs these checks. All four first passed together on 2026-12-26 for pull request [#7](https://github.com/SamNijin/deckrelay/pull/7): [desktop](https://github.com/SamNijin/deckrelay/actions/runs/51934796209), [mobile and end-to-end](https://github.com/SamNijin/deckrelay/actions/runs/51934796074).

| Check name | Workflow | What it does | Artifact |
|---|---|---|---|
| `deckrelay-docs` | `docs-check.yml` | Checks documentation structure and links | |
| `deckrelay-flutter` | `mobile.yml` | Format, analyze, test, build APK, check permissions | `deckrelay-android-debug-signed` |
| `deckrelay-end-to-end` | `mobile.yml` | Runs the app's networking against the real .NET server | |
| `deckrelay-windows-mock` | `desktop.yml` | Locked restore, format, build, test, package on Windows | `deckrelay-windows-unsigned` |

Make all four required checks on `main` and `develop`.

## Build on request

Open [Build apps](https://github.com/SamNijin/deckrelay/actions/workflows/build.yml), select **Run workflow**, and choose `both`, `android` or `desktop`. The packages appear under **Artifacts** on the finished run.

## Build for a release

Publishing a GitHub release starts **Build apps** for its tag. It tests and builds both applications, then attaches the Windows package, the APK and `SHA256SUMS` to the release. These files stay until someone deletes them.

- The tag must look like `v1.0.0` or `v1.0.0-beta.1` and point to a commit on `main`. The packages take their version from it.
- A full release needs the Android signing secrets below. Without them the build fails, because users could not install later updates over a debug-signed APK.
- A **pre-release** works without the secrets. Its APK is then named `debug-signed`.
- The Windows package is not signed yet, and its name says so.
- If a build fails, fix the cause and re-run the failed jobs. Files that are already attached are never replaced.

| Repository secret | Value |
|---|---|
| `ANDROID_KEYSTORE_BASE64` | The keystore file, encoded with `base64 -w0` |
| `ANDROID_KEYSTORE_PASSWORD` | Keystore password |
| `ANDROID_KEY_ALIAS` | Key alias |
| `ANDROID_KEY_PASSWORD` | Key password |

## Storage

All artifacts expire after one day. **Clean artifacts** also runs at 03:23 and 15:23 UTC and deletes anything older than a day. To free space at once, run it by hand and choose `everything`, but not while a build is running, because that build may still need its artifacts. Release files are not affected.

## Test a pull request

1. Open the workflow run from the pull request and download both artifacts.
2. Start the companion with `DeckRelay.exe --mock`, or without the option to use PowerPoint.
3. Install the APK and pair the phone.

The artifacts are for testing only. The Windows package is unsigned, the APK uses a throwaway debug key, and both are deleted after one day. To install an APK from another run, uninstall the previous one first, because each run may use a different key.

## Rules

- Permissions are read-only, except for attaching files to a release and deleting artifacts. Only release builds use secrets. Actions are pinned to commit SHAs.
- Tests use synthetic slides. Passing CI does not prove that PowerPoint or a real phone works; see the [manual acceptance plan](../../docs/development/MANUAL_ACCEPTANCE.md).
- No workflow creates a release. Publishing needs the owner's approval and the [release checklist](../../docs/development/TESTING_AND_RELEASE.md).
