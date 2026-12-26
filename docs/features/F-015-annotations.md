# F-015 — Reversible slide annotations

- Release: V1.1
- Status: deferred
- Depends on: [F-014](F-014-laser-pointer.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Enable temporary presenter markings on the projected slide without modifying source content.

## User flow and requirements
- Choose draw mode; send bounded strokes with color/width options; allow undo/clear.
- Separate local drawing preview from confirmed host overlay. Clear on slide change/end unless explicitly approved otherwise.

## Modules and responsibilities
- `mobile_app/lib/features/annotations`
- `desktop_companion/src/DeckRelay.Core/Annotations`
- `desktop_companion/src/DeckRelay.PowerPoint`

## Contract and state
- Future capability-gated normalized stroke events with maximum points/size, session and revision. ADR before adding APIs.

## Failure handling and privacy
- Do not write source pptx; do not persist/share drawings by default. Reject viewer, stale and oversize events.
- If engine cannot overlay safely, hide functionality.

## Acceptance and test plan
Every check starts as **not run**; implement tests and link actual evidence before changing status.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-015-01 | contract | Stroke bounds, rate, auth and max payload validated. | Not run |
| TC-F-015-02 | integration | Undo/clear, slide switch and disconnect remove overlays. | Not run |
| TC-F-015-03 | manual | Confirm source presentation remains unchanged. | Not run |

## Implementation and test evidence
- Implementation paths / PR: pending.
- Actual test command, date, environment, result and evidence: not run.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.

## Release gate
This is a roadmap proposal, not an instruction to implement it in V1.0. Obtain owner approval for the milestone, validate platform feasibility/security, add ADR and protocol tests if needed, then promote to planned.
