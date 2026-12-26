# F-014 — Virtual laser pointer

- Release: V1.1
- Status: deferred
- Depends on: [F-002](F-002-powerpoint-session.md), [F-004](F-004-state-sync.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Allow a presenter to point at the projected slide without altering the original deck.

## User flow and requirements
- Show capability-gated pointer mode; map touches to normalized coordinates inside actual slide bounds.
- Send rate-limited start/move/stop; clear on slide change, disconnect, deselect and role loss.

## Modules and responsibilities
- `mobile_app/lib/features/pointer`
- `desktop_companion/src/DeckRelay.Core/Pointer`
- `desktop_companion/src/DeckRelay.PowerPoint`

## Contract and state
- Future contract proposal only: capability, session/slide revision, normalized x/y, bounded command rate; exact payload/adapter approach via ADR before implementation.

## Failure handling and privacy
- No arbitrary mouse control, off-slide coordinates or deck edits; reject stale/unauthorized pointer events.
- Verify engine-specific pointer behavior before enabling; fail closed if unsupported.

## Acceptance and test plan
Every check starts as **not run**; implement tests and link actual evidence before changing status.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-014-01 | contract | Normalized bounds, stale event, viewer and rate-limit rejection. | Not run |
| TC-F-014-02 | integration | Pointer cleared immediately on session/slide or control loss. | Not run |
| TC-F-014-03 | manual | Actual PowerPoint projector test: alignment at different ratios. | Not run |

## Implementation and test evidence
- Implementation paths / PR: pending.
- Actual test command, date, environment, result and evidence: not run.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.

## Release gate
This is a roadmap proposal, not an instruction to implement it in V1.0. Obtain owner approval for the milestone, validate platform feasibility/security, add ADR and protocol tests if needed, then promote to planned.
