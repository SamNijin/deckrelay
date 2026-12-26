# Repository scripts

From the monorepo root on an appropriately provisioned Windows machine, run:

```powershell
.\scripts\build-all.ps1
```

This checked build orchestration scaffold requires actual Flutter and .NET projects generated under the two service folders first. It runs Flutter pub get/analyze/test/APK build and .NET restore/Release build/test; outputs remain in the two project directories. The agent must verify and adjust exact toolchain options with the real projects and document any platform limitations. It is not tested with application code yet.

## Documentation validation (portable)

Run python3 scripts/check-docs.py from the root to check all feature records, bug records, relative links and test identifiers. The included docs-check GitHub Actions job runs the same script on PRs and main. This is a documentation structure check only; it cannot prove actual app functionality or test execution.
