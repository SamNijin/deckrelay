# F-013 — Accessibility and responsive layouts

- Release: V1.0
- Status: implemented
- Depends on: [F-010](F-010-presenter-modes.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Keep navigation and content understandable across screen sizes, touch and assistive technologies.

## User flow and requirements
- Use accessible names for controls, distinct disabled/pending/stale visual and spoken status, focus order.
- Support portrait/landscape and comfortable touch targets; text scaling and readable notes.
- Keep labels on preview thumbnails and alternative to gesture interaction; screen awake only while presenting.

## Modules and responsibilities
- `mobile_app/lib/app/theme`
- `mobile_app/lib/shared/widgets`
- `mobile_app/lib/features/presentation/presentation`

## Contract and state
- UI-level scope; all actions reuse domain commands and status. No protocol change.
- Avoid color-only state; expose slide count and mode in semantics.

## Failure handling and privacy
- Do not truncate vital state or clip oversized text; screen rotation must preserve pending commands.
- No mandatory vibration/gesture/sensor permission.

## Acceptance and test plan
Results record actual runs only; anything not executed stays **Not run**.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-013-01 | widget | Large-text layouts and semantics labels tested without overflow. | Passed |
| TC-F-013-02 | widget | Rotation and stale state preserve confirmed current slide. | Passed |
| TC-F-013-03 | manual | Android portrait/landscape, TalkBack and touch target review. | Not run |

## Implementation and test evidence
- Implementation paths / PR: `mobile_app/lib/shared`, `mobile_app/lib/features/{presentation,slide_picker}`; PR [#6](https://github.com/SamNijin/deckrelay/pull/6).
- Actual test command, date, environment, result and evidence: 2026-12-26, Ubuntu. Flutter 3.44.6 `flutter test test/app/app_test.dart` at three sizes with 2x text: passed. TC-F-013-03 needs a real phone with TalkBack.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.
