# F-027 — Keynote adapter

- Release: V2.0
- Status: deferred
- Depends on: [F-002](F-002-powerpoint-session.md), [F-004](F-004-state-sync.md), [F-012](F-012-mock-adapter.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Explore native Keynote integration on macOS while preserving the shared presentation protocol.

## User flow and requirements
- Validate official automation options and macOS user consent; prove session mapping and actual state.
- Integrate future adapter with a platform host within desktop_companion, document permissions and unsupported features.

## Modules and responsibilities
- `desktop_companion/src/DeckRelay.Keynote (future provider)`
- `desktop_companion/src/DeckRelay.Core/Adapters`

## Contract and state
- IPresentationAdapter capabilities; macOS host choice by ADR; maintain protocol compatibility or version migration.

## Failure handling and privacy
- Do not bypass accessibility/automation consent or emulate key events as confirmed state.
- No Keynote claims without real macOS tests.

## Acceptance and test plan
Every check starts as **not run**; implement tests and link actual evidence before changing status.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-027-01 | contract | Adapter capabilities and session identifiers. | Not run |
| TC-F-027-02 | integration | Unsupported/permission-denied state maps safely. | Not run |
| TC-F-027-03 | manual | Real Keynote show and macOS consent flow. | Not run |

## Implementation and test evidence
- Implementation paths / PR: pending.
- Actual test command, date, environment, result and evidence: not run.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.

## Release gate
This is a roadmap proposal, not an instruction to implement it in V1.0. Obtain owner approval for the milestone, validate platform feasibility/security, add ADR and protocol tests if needed, then promote to planned.
