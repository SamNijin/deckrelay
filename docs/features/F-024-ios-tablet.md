# F-024 — iOS and tablet client support

- Release: V1.2
- Status: deferred
- Depends on: [F-003](F-003-secure-pairing.md), [F-010](F-010-presenter-modes.md), [F-013](F-013-accessibility.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Extend the Flutter application to iOS/tablet with platform-native permission and secure-storage handling.

## User flow and requirements
- Add iOS platform project within mobile_app, adapt local network/camera permission messaging and tablet layout.
- Build and test real iOS devices; keep same protocol and modes.

## Modules and responsibilities
- `mobile_app/ios`
- `mobile_app/lib/core/network`
- `mobile_app/lib/app`
- `mobile_app/lib/features/connection`

## Contract and state
- Same v1 compatible APIs and certificate pinning; iOS permission/build integration validated against installed SDK.

## Failure handling and privacy
- Do not bypass TLS or request unnecessary permissions; handle denied local network/camera.
- No iOS support claims before real platform testing.

## Acceptance and test plan
Every check starts as **not run**; implement tests and link actual evidence before changing status.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-024-01 | widget | Tablet responsive controls and orientation. | Not run |
| TC-F-024-02 | integration | Pinned HTTP/WSS and secure credential behavior. | Not run |
| TC-F-024-03 | manual | Real iPhone/iPad pair, navigate, disconnect/revoke over LAN. | Not run |

## Implementation and test evidence
- Implementation paths / PR: pending.
- Actual test command, date, environment, result and evidence: not run.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.

## Release gate
This is a roadmap proposal, not an instruction to implement it in V1.0. Obtain owner approval for the milestone, validate platform feasibility/security, add ADR and protocol tests if needed, then promote to planned.
