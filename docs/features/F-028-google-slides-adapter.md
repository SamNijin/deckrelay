# F-028 — Google Slides adapter

- Release: V2.0
- Status: deferred
- Depends on: [F-002](F-002-powerpoint-session.md), [F-004](F-004-state-sync.md), [F-012](F-012-mock-adapter.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Investigate safe Google Slides presentation control with explicit platform permission and capability mapping.

## User flow and requirements
- Evaluate whether documented browser/extension integration can read actual slideshow state; obtain maintainer feasibility approval.
- Maintain capability flags and transparent permission flow; keep optional integration separate from native PowerPoint.

## Modules and responsibilities
- `desktop_companion/src/DeckRelay.GoogleSlides (future provider)`
- `desktop_companion/src/DeckRelay.Core/Adapters`

## Contract and state
- Future adapter contract and security ADR; any connected accounts/permissions are optional, not mandatory for current product.

## Failure handling and privacy
- No credential scraping, undocumented account access or unsafe browser injection; reject unsupported state.
- Privacy and third-party terms review before implementation.

## Acceptance and test plan
Every check starts as **not run**; implement tests and link actual evidence before changing status.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-028-01 | contract | Capability flags and unsupported behavior. | Not run |
| TC-F-028-02 | integration | Permissions and token lifecycle if approved. | Not run |
| TC-F-028-03 | manual | Real supported browser Google Slides presentation; document limits. | Not run |

## Implementation and test evidence
- Implementation paths / PR: pending.
- Actual test command, date, environment, result and evidence: not run.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.

## Release gate
This is a roadmap proposal, not an instruction to implement it in V1.0. Obtain owner approval for the milestone, validate platform feasibility/security, add ADR and protocol tests if needed, then promote to planned.
