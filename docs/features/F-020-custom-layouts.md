# F-020 — Custom presenter layouts

- Release: V1.2
- Status: deferred
- Depends on: [F-010](F-010-presenter-modes.md), [F-013](F-013-accessibility.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Let users choose the arrangement of preview, notes, timer and controls without changing presentation logic.

## User flow and requirements
- Select accessible preset layouts, then save local preferences; provide reset to default.
- Validate combinations across orientation and text scale; preserve navigation accessibility.

## Modules and responsibilities
- `mobile_app/lib/features/settings`
- `mobile_app/lib/features/presentation/presentation`

## Contract and state
- Local versioned preferences, no API contract changes; UI consumes shared providers.

## Failure handling and privacy
- Reject unusable layout configs; migrate safely and avoid hiding required status/control affordances.
- No sensitive content persisted.

## Acceptance and test plan
Every check starts as **not run**; implement tests and link actual evidence before changing status.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-020-01 | unit | Settings migrate/default/reset gracefully. | Not run |
| TC-F-020-02 | widget | Each supported layout survives large text and narrow screens. | Not run |
| TC-F-020-03 | manual | Change layout during presentation without duplicate commands. | Not run |

## Implementation and test evidence
- Implementation paths / PR: pending.
- Actual test command, date, environment, result and evidence: not run.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.

## Release gate
This is a roadmap proposal, not an instruction to implement it in V1.0. Obtain owner approval for the milestone, validate platform feasibility/security, add ADR and protocol tests if needed, then promote to planned.
