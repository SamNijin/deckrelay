# F-007 — Change Slide and thumbnail picker

- Release: V1.0
- Status: implemented
- Depends on: [F-005](F-005-slide-previews.md), [F-006](F-006-slide-navigation.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Jump directly to an eligible slide from a visual grid, while preventing an unintended jump.

## User flow and requirements
- Tap Change Slide; grid shows original deck numbers and confirmed current slide, with lazy thumbnails.
- Tap a candidate, explicitly confirm, send goto_slide with stable slideId.
- Return after successful acknowledgement/confirmed state; cancellation makes no host change.

## Modules and responsibilities
- `mobile_app/lib/features/slide_picker/{domain,data,presentation}`
- `desktop_companion/src/DeckRelay.Core/Navigation`

## Contract and state
- Use slide list and image endpoints from F-005; WS goto_slide action requires slideId.
- Resolve ID against active session and revision; never use zero-based list index as deck index.

## Failure handling and privacy
- Show stale/deck-changed error and refresh grid; keep status on failed image loads.
- Only one command pending; do not navigate on mere highlight or scroll.

## Acceptance and test plan
Results record actual runs only; anything not executed stays **Not run**.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-007-01 | widget | Picker highlights confirmed slide; cancellation sends no command. | Passed |
| TC-F-007-02 | integration | Invalid/hidden slide and stale revision rejected. | Passed |
| TC-F-007-03 | manual | Jump to middle slide after a hidden gap and verify PowerPoint lands on correct original index. | Not run |

## Implementation and test evidence
- Implementation paths / PR: `desktop_companion/src/DeckRelay.Core/Navigation`, `mobile_app/lib/features/slide_picker`; PR [#2](https://github.com/SamNijin/deckrelay/pull/2), [#6](https://github.com/SamNijin/deckrelay/pull/6).
- Actual test command, date, environment, result and evidence: 2026-12-26, Ubuntu. .NET SDK 10.0.405 `NavigationTests`, `SessionSocketTests`; Flutter 3.44.6 `test/app/app_test.dart`: passed with synthetic slides. TC-F-007-03 needs PowerPoint.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.
