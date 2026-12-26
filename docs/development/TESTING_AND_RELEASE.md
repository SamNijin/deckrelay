# Testing, verification and release policy

Automated tests cover both applications with synthetic slides. Each feature document records which of its checks have been run. No check on real hardware has been run yet; see the [manual acceptance plan](MANUAL_ACCEPTANCE.md). V1.0 requirements and real-platform gates are in [technical specification](../technical-spec.md) sections 09–10 and [feature index](../features/README.md).

## Test pyramid and ownership

| Level | Target | Environment |
|---|---|---|
| Documentation | Feature/bug registry, relative links, metadata | python3 scripts/check-docs.py (portable) |
| Domain | Pure model, reducers, navigation, notes privacy, timer, authorization, IDs | Flutter test; DeckRelay.Core.Tests |
| Contract | JSON fixtures and adapter capabilities, error/status/ack/revision semantics | Flutter + .NET |
| UI | Widget states, mode switch, placeholders, accessibility/boundaries | Flutter widget checks |
| Integration | Fake/mock server, HTTPS pin pairing, auth/revoke, REST/WS, reconnect | Test host / Android emulator |
| Real-platform | Live PowerPoint COM attach, actual notes/preview and physical controls, Android LAN | Windows + desktop PowerPoint + Android device |
| Regression | Failing reproduction before fix (where feasible), passes after | Relevant levels |

Mark test mapping in source or test report with TC-F-NNN-NN and BUG-NNNN. Record exact command, date, SDK/app/Office/device versions, result, evidence/URL and any blocked conditions. Do not mark Not run as public pass. Redact token/notes/slide content. CI with mock is not proof of native COM. Run targeted feature tests for every PR, full suite/release matrix before tagging.

## CI plan in single repository

- Four checks run on every pull request: `deckrelay-docs`, `deckrelay-flutter`, `deckrelay-end-to-end` and `deckrelay-windows-mock`. The [CI guide](../../.github/workflows/README.md) describes them and how to test a pull request. On 2026-12-26 all four passed for pull request [#7](https://github.com/SamNijin/deckrelay/pull/7). On Windows, all 130 .NET tests passed, including the two that Linux skips ([desktop](https://github.com/SamNijin/deckrelay/actions/runs/51934796209)). On Linux, the 72 app tests, the 5 end-to-end tests and the APK check passed ([mobile and end-to-end](https://github.com/SamNijin/deckrelay/actions/runs/51934796074)).
- Root scripts/build-all.ps1 checks and packages both projects on Windows and writes SHA-256 checksums. It has not been run on Windows yet. Real COM/hardware manual suite blocks public release, not ordinary mock PR testing. Fix failures, track accepted defects in bug register; document valid blocked checks rather than inventing green status.
- When the owner publishes a GitHub release, the [Build apps](../../.github/workflows/README.md#build-for-a-release) workflow attaches the versioned APK, Windows package and checksums. The release notes state the signing status, known defects, changes and verification evidence. Keep release signing keys out of code and untrusted PR.

## Release checklist (all incomplete today)

- [ ] Every V1.0 and V1.1 feature doc matches actual code and required tests marked with evidence.
- [ ] Applicable docs/Flutter/.NET/contract/mock checks on main pass.
- [ ] Real Windows PowerPoint and Android LAN tests completed; tested platform matrix and known limitations documented.
- [ ] No high severity unresolved issue without a documented mitigation and explicit maintainer release decision; do not ship security-critical flaws.
- [ ] All fixed defects have verified solution, regression test, linked PR and release version when tagged.
- [ ] APK and Windows package built, tested/opened, checksums and signing status verified.
- [ ] README/service docs, license holder, notices, reporting contact, branch protection and roadmap updated.
- [ ] Maintainer approved tag/release; no automated publishing without approval.

## Verification record template

Use feature test table/evidence section or linked report. Example field names: test ID, environment, commit, exact command/manual steps, expected, actual, result (passed/failed/blocked/not run), date, evidence, known issues. Do not fill example with invented runs.
