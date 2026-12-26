# F-022 — Optional touchpad and mouse controls

- Release: V1.2
- Status: deferred
- Depends on: [F-017](F-017-multi-device-roles.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Explore a separately permissioned host pointer input surface for presenter use, not unrestricted PC control.

## User flow and requirements
- Explicit host opt-in and clearly indicated active control; restrict to supported presentation context.
- Provide stop/revoke and accessible alternatives.

## Modules and responsibilities
- `mobile_app/lib/features/touchpad`
- `desktop_companion/src/DeckRelay.Core/InputPolicy`
- `desktop_companion/src/DeckRelay.Desktop`

## Contract and state
- Future bounded input capability and validated movement/click commands after threat review; no arbitrary keyboard or shell.

## Failure handling and privacy
- Reject viewer, background/out-of-context input, stale sessions and unbounded motion; no covert control.
- Skip entirely if safe scope cannot be enforced.

## Acceptance and test plan
Every check starts as **not run**; implement tests and link actual evidence before changing status.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-022-01 | contract | Authorization, bounds, rate limits and permission revocation. | Not run |
| TC-F-022-02 | integration | Session end disables input immediately. | Not run |
| TC-F-022-03 | manual | Review target window, scope and operator visibility on Windows. | Not run |

## Implementation and test evidence
- Implementation paths / PR: pending.
- Actual test command, date, environment, result and evidence: not run.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.

## Release gate
This is a roadmap proposal, not an instruction to implement it in V1.0. Obtain owner approval for the milestone, validate platform feasibility/security, add ADR and protocol tests if needed, then promote to planned.
