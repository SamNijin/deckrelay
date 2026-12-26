# F-008 — Speaker notes and privacy

- Release: V1.0
- Status: implemented
- Depends on: [F-002](F-002-powerpoint-session.md), [F-003](F-003-secure-pairing.md), [F-004](F-004-state-sync.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Show current speaker notes only after the host explicitly opts in for the active presentation.

## User flow and requirements
- Desktop notes-sharing toggle defaults off for every new session; enable explicitly.
- Retrieve current eligible slide notes on demand; show plain text, paragraph breaks, blank/disabled/unavailable states.
- Disable/revoke/disconnect/session change invalidates pending requests and clears phone memory; discard late results.

## Modules and responsibilities
- `mobile_app/lib/features/notes/{domain,data,presentation}`
- `desktop_companion/src/DeckRelay.PowerPoint/Notes`
- `desktop_companion/src/DeckRelay.Server/Endpoints`
- `desktop_companion/src/DeckRelay.Core/Notes`

## Contract and state
- GET /api/v1/sessions/{sessionId}/slides/{slideId}/notes?rev=N; notesStatus available/disabled/not_supported/unavailable, text or null; Cache-Control: no-store.
- Extract actual NotesPage body placeholders via STA; never copy slide thumbnail/master; no content in WS, logs, previews metadata or persistent cache.

## Failure handling and privacy
- Empty body differs from unavailable; unsupported capability disables mode appropriately.
- Never send notes when pairing/revision/sharing invalid. Already viewed text cannot be recalled; clearing prevents new access.

## Acceptance and test plan
Results record actual runs only; anything not executed stays **Not run**.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-008-01 | unit | Notes reducer drops late response after sharing disabled or slide revision changes. | Passed |
| TC-F-008-02 | integration | Authenticated opt-in gate and no-store responses; no note content in lists/WS. | Passed |
| TC-F-008-03 | manual | Real deck with notes, blank notes and hidden slide; verify correct text/privacy. | Not run |

## Implementation and test evidence
- Implementation paths / PR: `desktop_companion/src/DeckRelay.Core/Notes`, `desktop_companion/src/DeckRelay.PowerPoint/Notes`, `mobile_app/lib/features/notes`; PR [#2](https://github.com/SamNijin/deckrelay/pull/2), [#3](https://github.com/SamNijin/deckrelay/pull/3), [#4](https://github.com/SamNijin/deckrelay/pull/4), [#5](https://github.com/SamNijin/deckrelay/pull/5), [#6](https://github.com/SamNijin/deckrelay/pull/6).
- Actual test command, date, environment, result and evidence: 2026-12-26, Ubuntu. .NET SDK 10.0.405 `ContentServiceTests`, `ContentEndpointTests`; Flutter 3.44.6 `session_controller_test.dart` and the end-to-end test: passed with synthetic notes. TC-F-008-03 needs PowerPoint.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.
