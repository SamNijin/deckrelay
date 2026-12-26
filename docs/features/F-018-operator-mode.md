# F-018 — Desktop operator management

- Release: V1.1
- Status: deferred
- Depends on: [F-017](F-017-multi-device-roles.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Give host operator clear control over paired devices and session permissions.

## User flow and requirements
- Show connected devices, roles, transfer requests, notes scope and revoke controls.
- Require explicit confirmation for disruptive actions; record safe diagnostic events.

## Modules and responsibilities
- `desktop_companion/src/DeckRelay.Desktop/Operator`
- `desktop_companion/src/DeckRelay.Core/Authorization`

## Contract and state
- Future local shell commands delegate to coordinator; no public operator-admin endpoint by default.

## Failure handling and privacy
- Reject unauthorized device, invalid/stale transfer and races; never log credentials or note content.
- Confirm operator status from actual role state.

## Acceptance and test plan
Every check starts as **not run**; implement tests and link actual evidence before changing status.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-018-01 | unit | Permission transition rules and audit metadata. | Not run |
| TC-F-018-02 | integration | Revoke client closes all its sockets and requests fail. | Not run |
| TC-F-018-03 | manual | Multiple devices, transfer and revoke via desktop UI. | Not run |

## Implementation and test evidence
- Implementation paths / PR: pending.
- Actual test command, date, environment, result and evidence: not run.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.

## Release gate
This is a roadmap proposal, not an instruction to implement it in V1.0. Obtain owner approval for the milestone, validate platform feasibility/security, add ADR and protocol tests if needed, then promote to planned.
