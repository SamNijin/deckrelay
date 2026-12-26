# F-029 — Optional live animation/video preview

- Release: V2.0
- Status: deferred
- Depends on: [F-005](F-005-slide-previews.md), [F-017](F-017-multi-device-roles.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Investigate local live preview for animation/video when static images are insufficient.

## User flow and requirements
- Separate explicit host capture consent; visibly indicate active streaming; stop when show ends or user disables.
- Offer static fallbacks and clear quality/latency controls.

## Modules and responsibilities
- `desktop_companion/src/DeckRelay.Streaming (future)`
- `mobile_app/lib/features/live_preview`

## Contract and state
- Future opt-in transport and codec/privacy design via ADR; authenticate and limit streams; do not mix control state with video frame timing.

## Failure handling and privacy
- Never capture arbitrary desktop/private windows or record by default; restrict scope to approved slideshow.
- Bandwidth, CPU, battery, access control and cleanup feasibility required.

## Acceptance and test plan
Every check starts as **not run**; implement tests and link actual evidence before changing status.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-029-01 | contract | Capture consent, authorized stream and revoke validation. | Not run |
| TC-F-029-02 | integration | Network interruptions degrade to static previews. | Not run |
| TC-F-029-03 | manual | Real device latency, privacy indicator and animation/video fidelity. | Not run |

## Implementation and test evidence
- Implementation paths / PR: pending.
- Actual test command, date, environment, result and evidence: not run.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.

## Release gate
This is a roadmap proposal, not an instruction to implement it in V1.0. Obtain owner approval for the milestone, validate platform feasibility/security, add ADR and protocol tests if needed, then promote to planned.
