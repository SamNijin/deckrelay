# F-026 — LibreOffice Impress adapter

- Release: V2.0
- Status: deferred
- Depends on: [F-002](F-002-powerpoint-session.md), [F-004](F-004-state-sync.md), [F-012](F-012-mock-adapter.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Explore an adapter for real LibreOffice Impress sessions on supported Windows/Linux platforms.

## User flow and requirements
- Evaluate official accessible automation APIs, capabilities and host integration; implement proof of concept only after feasibility approval.
- Map standard session and eligible slides to domain IDs and safe navigation/previews; expose only demonstrated capabilities.

## Modules and responsibilities
- `desktop_companion/src/DeckRelay.LibreOffice (future provider)`
- `desktop_companion/src/DeckRelay.Core/Adapters`

## Contract and state
- IPresentationAdapter contract and capability tests; platform-specific shell/host decisions via ADR, without new top-level repo.

## Failure handling and privacy
- Fail closed if attach/export/notes not supported; no keystroke fallback pretending state is authoritative.
- Confirm API/license and real LibreOffice platform behavior before support label.

## Acceptance and test plan
Every check starts as **not run**; implement tests and link actual evidence before changing status.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-026-01 | contract | Shared adapter snapshot/navigation/preview tests with explicit capability flags. | Not run |
| TC-F-026-02 | integration | Host mapping and unsupported cases. | Not run |
| TC-F-026-03 | manual | Real Windows/Linux LibreOffice sessions and permissions. | Not run |

## Implementation and test evidence
- Implementation paths / PR: pending.
- Actual test command, date, environment, result and evidence: not run.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.

## Release gate
This is a roadmap proposal, not an instruction to implement it in V1.0. Obtain owner approval for the milestone, validate platform feasibility/security, add ADR and protocol tests if needed, then promote to planned.
