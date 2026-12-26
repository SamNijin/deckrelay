# Testing, verification and release policy

No application builds or tests are claimed yet. Every feature doc has target acceptance cases with stable test IDs and status Not run. V1.0 requirements and real-platform gates are in [technical specification](../technical-spec.md) sections 09–10 and [feature index](../features/README.md).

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

- Included docs-check workflow runs locally reproducible docs checker on PR/push. It must be tested when repo is published; no remote CI run has been executed here.
- Agent creates Flutter and Windows mock test workflows once real projects exist. Pin approved SDK/action versions, unique check names deckrelay-flutter, deckrelay-windows-mock, protected main requirements, least privilege, no secrets for fork PR code. Flutter analyze/tests + Android build, .NET restore/build/test with fake adapter. Do not fake successful results or skip failures silently.
- Root scripts/build-all.ps1 independently validates and builds both projects on Windows after scaffold. Record installed SDKs. Real COM/hardware manual suite blocks public release, not ordinary mock PR testing. Fix failures, track accepted defects in bug register; document valid blocked checks rather than inventing green status.
- Release job (maintainer approved tags): versioned APK + Windows package, checksums and signing status, reproducible build info, known defects, changelog and verification evidence. Keep release signing keys out of code and untrusted PR.

## Release checklist (all incomplete today)

- [ ] Every V1.0 feature doc matches actual code and required tests marked with evidence.
- [ ] Applicable docs/Flutter/.NET/contract/mock checks on main pass.
- [ ] Real Windows PowerPoint and Android LAN tests completed; tested platform matrix and known limitations documented.
- [ ] No high severity unresolved issue without a documented mitigation and explicit maintainer release decision; do not ship security-critical flaws.
- [ ] All fixed defects have verified solution, regression test, linked PR and release version when tagged.
- [ ] APK and Windows package built, tested/opened, checksums and signing status verified.
- [ ] README/service docs, license holder, notices, reporting contact, branch protection and roadmap updated.
- [ ] Maintainer approved tag/release; no automated publishing without approval.

## Verification record template

Use feature test table/evidence section or linked report. Example field names: test ID, environment, commit, exact command/manual steps, expected, actual, result (passed/failed/blocked/not run), date, evidence, known issues. Do not fill example with invented runs.
