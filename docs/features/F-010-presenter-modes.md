# F-010 — Presenter, clicker and teleprompter modes

- Release: V1.0
- Status: implemented
- Depends on: [F-005](F-005-slide-previews.md), [F-006](F-006-slide-navigation.md), [F-007](F-007-slide-picker.md), [F-008](F-008-speaker-notes.md), [F-009](F-009-presentation-timer.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Provide focused native Flutter layouts while sharing one session and navigation controller.

## User flow and requirements
- Presenter shows current/adjacent images, notes, timer and navigation; clicker has larger Previous/Next controls.
- Teleprompter emphasizes scrollable current notes with font-size controls and fixed navigation.
- Switch modes without reconnecting, duplicating providers or losing pending state; persist only mode/font preferences.

## Modules and responsibilities
- `mobile_app/lib/features/presentation/presentation`
- `mobile_app/lib/features/notes/presentation`
- `mobile_app/lib/features/settings`
- `mobile_app/lib/features/session/application`

## Contract and state
- All modes consume the same confirmed session providers/repositories; no extra API or host commands.
- When notes off, show instruction; navigation remains available.

## Failure handling and privacy
- No gesture-only actions, duplicated command handlers or pending replay.
- Respect orientation, safe areas, stale state and accessible labels.

## Acceptance and test plan
Results record actual runs only; anything not executed stays **Not run**.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-010-01 | widget | Switch mode during pending command and verify only one request. | Passed |
| TC-F-010-02 | widget | Teleprompter disabled/empty notes and large text render correctly. | Passed |
| TC-F-010-03 | manual | Presenter/clicker/teleprompter on phone and tablet layout, with screen-reader checks. | Not run |

## Implementation and test evidence
- Implementation paths / PR: `mobile_app/lib/features/{presentation,settings}`, `mobile_app/lib/app`; PR [#5](https://github.com/SamNijin/deckrelay/pull/5), [#6](https://github.com/SamNijin/deckrelay/pull/6).
- Actual test command, date, environment, result and evidence: 2026-12-26, Ubuntu. Flutter 3.44.6 `flutter test test/app/app_test.dart`: passed. TC-F-010-03 needs real devices.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.
