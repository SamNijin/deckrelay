# F-019 — Shared presentation timing

- Release: V1.1
- Status: deferred
- Depends on: [F-009](F-009-presentation-timer.md), [F-017](F-017-multi-device-roles.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Synchronize a presenter-controlled timing configuration across authorized viewers.

## User flow and requirements
- Active presenter or operator sets duration, starts/pauses/resets as approved.
- Viewers receive read-only confirmed clock state, drift-correct on snapshot.

## Modules and responsibilities
- `mobile_app/lib/features/timer`
- `desktop_companion/src/DeckRelay.Core/Timer`
- `desktop_companion/src/DeckRelay.Server`

## Contract and state
- Future versioned host timer anchor/state, elapsed offset and role-gated commands; reconcile with V1 local countdown via ADR.

## Failure handling and privacy
- Do not allow timer changes to move a slide; handle reconnect, handoff and stale timer revisions.
- No implicit timer reset on new viewer.

## Acceptance and test plan
Every check starts as **not run**; implement tests and link actual evidence before changing status.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-019-01 | unit | Injected host clock: pause/resume, overtime and reconnect. | Not run |
| TC-F-019-02 | integration | Viewer writes rejected; all authorized clients show aligned timing. | Not run |
| TC-F-019-03 | manual | Compare multiple devices after background/resume. | Not run |

## Implementation and test evidence
- Implementation paths / PR: pending.
- Actual test command, date, environment, result and evidence: not run.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.

## Release gate
This is a roadmap proposal, not an instruction to implement it in V1.0. Obtain owner approval for the milestone, validate platform feasibility/security, add ADR and protocol tests if needed, then promote to planned.
