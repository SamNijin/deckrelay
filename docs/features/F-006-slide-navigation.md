# F-006 — Previous and Next navigation

- Release: V1.0
- Status: implemented
- Depends on: [F-002](F-002-powerpoint-session.md), [F-004](F-004-state-sync.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Advance or go back by one eligible slide, without accidental end-of-show or animation-step guessing.

## User flow and requirements
- Show Previous and Next in all controlling modes; disable at first/last and during pending command.
- On tap, submit one command with sessionId, expectedRevision and unique requestId.
- Coordinator maps neighboring eligible ID to deckIndex and uses explicit GotoSlide; update only after actual view confirms.

## Modules and responsibilities
- `mobile_app/lib/features/presentation/application (commands)`
- `desktop_companion/src/DeckRelay.Core/Navigation`
- `desktop_companion/src/DeckRelay.PowerPoint/Navigation`

## Contract and state
- WS command actions next/previous; command_ack with stateRevision; duplicate requestId result cached.
- Original deck index distinct from eligible order; GotoSlide reset policy true.

## Failure handling and privacy
- at_boundary error rather than quitting show; reject hidden/stale/unsupported or busy commands.
- Do not queue repeated taps or replay after reconnect; timeout means uncertainty until fresh state.

## Acceptance and test plan
Results record actual runs only; anything not executed stays **Not run**.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-006-01 | unit | Hidden-slide gaps, first/last, stale revision and duplicate IDs covered. | Passed |
| TC-F-006-02 | integration | Rapid repeated taps produce at most one movement per accepted command. | Passed |
| TC-F-006-03 | manual | Actual PC and phone confirm next/previous including first/last without ending show. | Not run |

## Implementation and test evidence
- Implementation paths / PR: `desktop_companion/src/DeckRelay.Core/{Navigation,Session}`, `mobile_app/lib/features/{session,presentation}`; PR [#2](https://github.com/SamNijin/deckrelay/pull/2), [#4](https://github.com/SamNijin/deckrelay/pull/4), [#5](https://github.com/SamNijin/deckrelay/pull/5), [#6](https://github.com/SamNijin/deckrelay/pull/6).
- Actual test command, date, environment, result and evidence: 2026-12-26, Ubuntu. .NET SDK 10.0.405 `NavigationTests`; Flutter 3.44.6 `session_controller_test.dart`, `app_test.dart` and the end-to-end test: passed with synthetic slides. TC-F-006-03 needs PowerPoint and a phone.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.
