# F-023 — Volume and media playback controls

- Release: V1.2
- Status: deferred
- Depends on: [F-017](F-017-multi-device-roles.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Offer opt-in presentation media/volume controls where the engine can safely expose them.

## User flow and requirements
- Show supported play/pause and bounded volume controls with confirmed state.
- Host approves capability scope; unsupported media UI hidden/disabled.

## Modules and responsibilities
- `mobile_app/lib/features/media`
- `desktop_companion/src/DeckRelay.Core/Media`
- `desktop_companion/src/DeckRelay.PowerPoint`

## Contract and state
- Future capability-specific actions and bounded values; exact adapter behavior and protocol defined via ADR.

## Failure handling and privacy
- No arbitrary OS-wide controls without explicit scope and approval; reject viewer/stale requests.
- Do not misrepresent media playback or encode live audio.

## Acceptance and test plan
Every check starts as **not run**; implement tests and link actual evidence before changing status.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-023-01 | unit | Volume bounds and unsupported state. | Not run |
| TC-F-023-02 | integration | Role/revision and duplicate command tests. | Not run |
| TC-F-023-03 | manual | Real embedded media behavior and safe volume scope. | Not run |

## Implementation and test evidence
- Implementation paths / PR: pending.
- Actual test command, date, environment, result and evidence: not run.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.

## Release gate
This is a roadmap proposal, not an instruction to implement it in V1.0. Obtain owner approval for the milestone, validate platform feasibility/security, add ADR and protocol tests if needed, then promote to planned.
