# F-021 — Gesture navigation

- Release: V1.2
- Status: deferred
- Depends on: [F-006](F-006-slide-navigation.md), [F-013](F-013-accessibility.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Provide optional, accessible gesture shortcuts for next/previous slides.

## User flow and requirements
- Opt in/out in settings; support swipes with clear direction and dead zone.
- Ignore scroll gestures in notes/picker and preserve visible buttons.

## Modules and responsibilities
- `mobile_app/lib/features/presentation/presentation`
- `mobile_app/lib/features/settings`

## Contract and state
- Reuse V1 commands and pending/boundary guard; no new network command.

## Failure handling and privacy
- Debounce and reject during reconnect/pending; do not intercept accessibility gestures.

## Acceptance and test plan
Every check starts as **not run**; implement tests and link actual evidence before changing status.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-021-01 | widget | Intentional swipe sends one request; vertical notes scroll sends none. | Not run |
| TC-F-021-02 | widget | Disabled setting and pending state block gestures. | Not run |
| TC-F-021-03 | manual | TalkBack and touch interaction review. | Not run |

## Implementation and test evidence
- Implementation paths / PR: pending.
- Actual test command, date, environment, result and evidence: not run.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.

## Release gate
This is a roadmap proposal, not an instruction to implement it in V1.0. Obtain owner approval for the milestone, validate platform feasibility/security, add ADR and protocol tests if needed, then promote to planned.
