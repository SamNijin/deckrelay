# F-012 — Mock adapter and development validation

- Release: V1.0
- Status: implemented
- Depends on: [F-002](F-002-powerpoint-session.md), [F-004](F-004-state-sync.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Enable contributors and CI to develop without Office while making fake presentation state unmistakable.

## User flow and requirements
- Run an explicitly documented mock mode with synthetic 16:9/4:3 test slides, notes and hidden indices.
- Simulate start/end, external navigation, busy/error, deck changes and delayed responses.
- Use shared adapter contract and host API; production UI clearly labels mock state.

## Modules and responsibilities
- `desktop_companion/src/DeckRelay.Mock`
- `desktop_companion/tests/DeckRelay.Adapter.ContractTests`
- `protocol/v1-examples.json`
- `mobile_app/integration_test`

## Contract and state
- IPresentationAdapter implementation backed by in-memory fixtures; same v1 contract and authorization.
- Developer-only mock can use isolated loopback plaintext with synthetic content; production TLS never bypassed.

## Failure handling and privacy
- No real files, no secret tokens or private slide data in test fixtures.
- CI success is not proof of Office COM; record real-platform checks separately.

## Acceptance and test plan
Results record actual runs only; anything not executed stays **Not run**.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-012-01 | unit | Fake adapter contract and simulated busy/hidden/deck replacement deterministically. | Passed |
| TC-F-012-02 | integration | Phone/server mock state, navigation, notes and reconnect agree with fixtures. | Passed |
| TC-F-012-03 | manual | Document exact mock command and verify on non-Office environment when available. | Not run |

## Implementation and test evidence
- Implementation paths / PR: `desktop_companion/src/{DeckRelay.Mock,DeckRelay.DevHost}`, `desktop_companion/tests/DeckRelay.Adapter.ContractTests`, `mobile_app/test/e2e`; PR [#2](https://github.com/SamNijin/deckrelay/pull/2), [#3](https://github.com/SamNijin/deckrelay/pull/3), [#6](https://github.com/SamNijin/deckrelay/pull/6).
- Actual test command, date, environment, result and evidence: 2026-12-26, Ubuntu. .NET SDK 10.0.405 `DeckRelay.Adapter.ContractTests`: 8 passed. Flutter 3.44.6 `flutter test test/e2e` against `DeckRelay.DevHost`: 5 passed. TC-F-012-03 needs a Windows PC without Office.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.
