# F-019 — Shared presentation timing

- Release: V1.1
- Status: implemented
- Depends on: [F-009](F-009-presentation-timer.md), [F-017](F-017-multi-device-roles.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Synchronize a presenter-controlled timing configuration across authorized viewers.

## User flow and requirements
- The active presenter sets the duration and pauses, resumes or resets the timer.
- Viewers receive read-only confirmed clock state, drift-correct on snapshot.

## Modules and responsibilities
- `mobile_app/lib/features/timer`
- `desktop_companion/src/DeckRelay.Core/Timer`
- `desktop_companion/src/DeckRelay.Server`

## Contract and state
- Host-side timer sent with every state, and role-gated commands with revision and ack. See [ADR-0012](../architecture/adr/ADR-0012-shared-timer.md) and the [protocol](../../protocol/README.md).

## Failure handling and privacy
- Do not allow timer changes to move a slide; handle reconnect, handoff and stale timer revisions.
- No implicit timer reset on new viewer.

## Acceptance and test plan
Results record actual runs only; anything not executed stays **Not run**.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-019-01 | unit | Injected host clock: pause/resume, overtime and reconnect. | Passed |
| TC-F-019-02 | integration | Viewer writes rejected; all authorized clients show aligned timing. | Passed |
| TC-F-019-03 | manual | Compare multiple devices after background/resume. | Not run |

## Implementation and test evidence
- Implementation paths / PR: `desktop_companion/src/DeckRelay.Core/{Timer,Session,Navigation}`, `desktop_companion/src/DeckRelay.Server/Serialization`, `mobile_app/lib/features/{timer,session,presentation}`; [#19](https://github.com/SamNijin/deckrelay/pull/19).
- Actual test command, date, environment, result and evidence: 2026-12-26, Ubuntu. .NET SDK 10.0.405 `SharedTimerTests`, `RoleTests`; Flutter 3.44.6 app, domain and end-to-end tests: passed with synthetic slides.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.

## Release gate
The owner approved V1.1 on 2026-12-26. TC-F-019-03 must pass on real devices before release.
