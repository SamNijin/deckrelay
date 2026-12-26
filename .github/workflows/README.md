# CI workflows

Every pull request and every push to `main` runs these checks. All four first passed together on 2026-12-26 for pull request [#7](https://github.com/SamNijin/deckrelay/pull/7): [desktop](https://github.com/SamNijin/deckrelay/actions/runs/51934796209), [mobile and end-to-end](https://github.com/SamNijin/deckrelay/actions/runs/51934796074).

| Check name | Workflow | What it does | Artifact |
|---|---|---|---|
| `deckrelay-docs` | `docs-check.yml` | Checks documentation structure and links | |
| `deckrelay-flutter` | `mobile.yml` | Format, analyze, test, build APK, check permissions | `deckrelay-android-debug-signed` |
| `deckrelay-end-to-end` | `mobile.yml` | Runs the app's networking against the real .NET server | |
| `deckrelay-windows-mock` | `desktop.yml` | Locked restore, format, build, test, package on Windows | `deckrelay-windows-unsigned` |

Make all four required checks on `main` and `develop`.

## Test a pull request

1. Open the workflow run from the pull request and download both artifacts.
2. Start the companion with `DeckRelay.exe --mock`, or without the option to use PowerPoint.
3. Install the APK and pair the phone.

The artifacts are for testing only. The Windows package is unsigned, the APK uses a throwaway debug key, and both are deleted after a few days. To install an APK from another run, uninstall the previous one first, because each run may use a different key.

## Rules

- Permissions are read-only and no secrets are used. Actions are pinned to commit SHAs.
- Tests use synthetic slides. Passing CI does not prove that PowerPoint or a real phone works; see the [manual acceptance plan](../../docs/development/MANUAL_ACCEPTANCE.md).
- There is no release workflow. Publishing needs the owner's approval and the [release checklist](../../docs/development/TESTING_AND_RELEASE.md).
