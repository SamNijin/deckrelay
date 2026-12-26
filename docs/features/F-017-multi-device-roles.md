# F-017 — Multiple devices and presenter/viewer roles

- Release: V1.1
- Status: in_progress
- Depends on: [F-003](F-003-secure-pairing.md), [F-004](F-004-state-sync.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Let observers follow authorized presentation state while a single active presenter controls it.

## User flow and requirements
- Pair distinct clients; assign server-enforced viewer/presenter permissions.
- Transfer control explicitly, from the computer only; revoke individual or all clients; viewers are read-only.
- Notes access defaults to least privilege and can be delegated separately.

## Modules and responsibilities
- `mobile_app/lib/features/{session,presentation,notes}`
- `desktop_companion/src/DeckRelay.Core/Authorization`
- `desktop_companion/src/DeckRelay.Server/Security`

## Contract and state
- One token per client; role, notes permission and transfer live on the host. Each client gets its own state and capabilities. See [ADR-0011](../architecture/adr/ADR-0011-roles-and-control.md) and the [protocol](../../protocol/README.md).
- Require role check on every REST/WS/notes/overlay command and revoke sockets.

## Failure handling and privacy
- Concurrent transfers and requests must not leak write access; never rely on UI hiding alone.
- Minimize identity/log data and explicit notes scope.

## Acceptance and test plan
Results record actual runs only; anything not executed stays **Not run**.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-017-01 | contract | Viewer cannot navigate, draw, pointer or fetch forbidden notes. | Not run |
| TC-F-017-02 | integration | Controller transfer invalidates stale authorization atomically. | Passed |
| TC-F-017-03 | manual | Two phones, handoff and revoke with network loss. | Not run |

## Implementation and test evidence
- Implementation paths / PR: `desktop_companion/src/DeckRelay.Core/{Authorization,Session,Notes}`, `desktop_companion/src/DeckRelay.Server/{Security,WebSockets,Endpoints,Serialization}`, `mobile_app/lib/features/{session,presentation,notes}`; [PR #17](https://github.com/SamNijin/deckrelay/pull/17).
- Actual test command, date, environment, result and evidence: 2026-12-26, Ubuntu. .NET SDK 10.0.405 `AuthorizationTests`, `RoleTests`, `PairingTests`; Flutter 3.44.6 app and domain tests and an end-to-end test with two app instances: passed with synthetic slides. TC-F-017-01 is partly covered: viewers cannot navigate, black out or read notes that were not allowed; pointer and drawing do not exist yet.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.

## Release gate
The owner approved V1.1 on 2026-12-26. The operator's window controls are [F-018](F-018-operator-mode.md). The feature stays `in_progress` until TC-F-017-01 also covers the pointer and drawing. TC-F-017-03 must pass on two real phones before release.
