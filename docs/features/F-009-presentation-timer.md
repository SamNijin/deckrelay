# F-009 — Presentation elapsed timer and countdown

- Release: V1.0
- Status: implemented
- Depends on: [F-004](F-004-state-sync.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Help presenter manage time with an elapsed timer and optional locally configured countdown.

## User flow and requirements
- Use confirmed host startedAt and serverTime, anchored with monotonic device time.
- If started before attach, label timer Since attachment; configure duration, show remaining and overtime.
- On reconnect/resume resync snapshot; reset for new session only, retain duration preference.

## Modules and responsibilities
- `mobile_app/lib/features/timer/{domain,data,presentation}`
- `desktop_companion/src/DeckRelay.Core/Session`

## Contract and state
- SessionState startedAt, serverTime, timerAnchor (show_begin or attached_to_existing_show); ticks do not change state revision.
- Local countdown preference; no shared control or timer-induced navigation until later release.

## Failure handling and privacy
- Clock skew and backgrounding must not silently restart timer. Waiting shows inactive timer.
- No note/slide data in preferences; clear countdown when session ends.

## Acceptance and test plan
Results record actual runs only; anything not executed stays **Not run**.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-009-01 | unit | Deterministic injected clock tests elapsed, overtime, mid-show attachment and reconnect. | Passed |
| TC-F-009-02 | widget | Duration setting and labels render without altering navigation. | Passed |
| TC-F-009-03 | manual | Background/resume and start new slideshow; compare elapsed with host snapshot. | Not run |

## Implementation and test evidence
- Implementation paths / PR: `mobile_app/lib/features/timer`, `desktop_companion/src/DeckRelay.Core/Timer`; PR [#2](https://github.com/SamNijin/deckrelay/pull/2), [#5](https://github.com/SamNijin/deckrelay/pull/5), [#6](https://github.com/SamNijin/deckrelay/pull/6).
- Actual test command, date, environment, result and evidence: 2026-12-26, Ubuntu. Flutter 3.44.6 `local_rules_test.dart`, `app_test.dart`; .NET SDK 10.0.405 `SessionTests`: passed. TC-F-009-03 needs a real phone.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.
