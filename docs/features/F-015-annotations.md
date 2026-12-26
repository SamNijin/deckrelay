# F-015 — Reversible slide annotations

- Release: V1.1
- Status: in_progress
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
- `desktop_companion/src/DeckRelay.PowerPoint` (slide area)
- `desktop_companion/src/DeckRelay.Desktop/Overlay`

## Contract and state
- Capability-gated `draw`, `undo_drawing` and `clear_drawings` commands with bounded, normalized strokes, revision and ack. See [ADR-0014](../architecture/adr/ADR-0014-drawing.md) and the [protocol](../../protocol/README.md).

## Failure handling and privacy
- Do not write source pptx; do not persist/share drawings by default. Reject viewer, stale and oversize events.
- If engine cannot overlay safely, hide functionality.

## Acceptance and test plan
Results record actual runs only; anything not executed stays **Not run**.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-015-01 | contract | Stroke bounds, rate, auth and max payload validated. | Passed |
| TC-F-015-02 | integration | Undo/clear, slide switch and disconnect remove overlays. | Passed |
| TC-F-015-03 | manual | Confirm source presentation remains unchanged. | Not run |

## Implementation and test evidence
- Implementation paths / PR: `desktop_companion/src/DeckRelay.Core/{Annotations,Session}`, `desktop_companion/src/DeckRelay.Desktop/Overlay`, `desktop_companion/src/DeckRelay.Server/Serialization`, `mobile_app/lib/features/annotations`; [#21](https://github.com/SamNijin/deckrelay/pull/21).
- Actual test command, date, environment, result and evidence: 2026-12-26, Ubuntu. .NET SDK 10.0.405 `AnnotationTests`, `RoleTests`, `ProtocolFixtureTests`; Flutter 3.44.6 app, domain and end-to-end tests: passed with synthetic slides. The overlay window compiles but has not been run.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.

## Release gate
The owner approved V1.1 on 2026-12-26. With PowerPoint, drawing stays off by default until TC-F-015-03 passes.
