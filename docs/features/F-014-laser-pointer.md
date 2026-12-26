# F-014 — Virtual laser pointer

- Release: V1.1
- Status: in_progress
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
- `desktop_companion/src/DeckRelay.PowerPoint` (slide area)
- `desktop_companion/src/DeckRelay.Desktop/Overlay`

## Contract and state
- Capability-gated `pointer` messages with session, slide and normalized place, limited in rate and not acknowledged. See [ADR-0013](../architecture/adr/ADR-0013-pointer-overlay.md) and the [protocol](../../protocol/README.md).

## Failure handling and privacy
- No arbitrary mouse control, off-slide coordinates or deck edits; reject stale/unauthorized pointer events.
- Verify engine-specific pointer behavior before enabling; fail closed if unsupported.

## Acceptance and test plan
Results record actual runs only; anything not executed stays **Not run**.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-014-01 | contract | Normalized bounds, stale event, viewer and rate-limit rejection. | Passed |
| TC-F-014-02 | integration | Pointer cleared immediately on session/slide or control loss. | Passed |
| TC-F-014-03 | manual | Actual PowerPoint projector test: alignment at different ratios. | Not run |

## Implementation and test evidence
- Implementation paths / PR: `desktop_companion/src/DeckRelay.Core/Pointer`, `desktop_companion/src/DeckRelay.Desktop/Overlay`, `desktop_companion/src/DeckRelay.PowerPoint/Session`, `desktop_companion/src/DeckRelay.Server`, `mobile_app/lib/features/pointer`; [#20](https://github.com/SamNijin/deckrelay/pull/20).
- Actual test command, date, environment, result and evidence: 2026-12-26, Ubuntu. .NET SDK 10.0.405 `PointerTests`, `RoleTests`, `RuleTests`; Flutter 3.44.6 app, domain and end-to-end tests: passed with synthetic slides. The overlay window compiles but has not been run.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.

## Release gate
The owner approved V1.1 on 2026-12-26. With PowerPoint the pointer stays off by default until TC-F-014-03 passes.
