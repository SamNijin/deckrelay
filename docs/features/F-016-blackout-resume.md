# F-016 — Blackout and resume

- Release: V1.1
- Status: deferred
- Depends on: [F-004](F-004-state-sync.md), [F-006](F-006-slide-navigation.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Hide the projected slide temporarily and restore it without navigating or ending the slideshow.

## User flow and requirements
- Use explicit Blackout and Resume controls; show confirmed host blackout state.
- Retain slide identity, notes and authorized previews while blacked out; decide navigation behavior via ADR.

## Modules and responsibilities
- `mobile_app/lib/features/presentation`
- `desktop_companion/src/DeckRelay.Core/PresentationState`
- `desktop_companion/src/DeckRelay.PowerPoint`

## Contract and state
- Future capability-gated, idempotent actions with revision and ack; do not implement as blind key injection.

## Failure handling and privacy
- Restore normal display on explicit command/appropriate lifecycle; report actual state on errors.
- No unapproved deck mutation or ambiguous toggle.

## Acceptance and test plan
Every check starts as **not run**; implement tests and link actual evidence before changing status.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-016-01 | unit | Idempotent repeated blackout/resume requests preserve slide identity. | Not run |
| TC-F-016-02 | integration | Viewer and stale command rejected. | Not run |
| TC-F-016-03 | manual | Real PowerPoint and projector blackout/resume verified. | Not run |

## Implementation and test evidence
- Implementation paths / PR: pending.
- Actual test command, date, environment, result and evidence: not run.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.

## Release gate
This is a roadmap proposal, not an instruction to implement it in V1.0. Obtain owner approval for the milestone, validate platform feasibility/security, add ADR and protocol tests if needed, then promote to planned.
