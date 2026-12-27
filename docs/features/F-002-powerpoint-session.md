# F-002 — Active PowerPoint session detection

- Release: V1.0
- Status: in_progress
- Depends on: [F-001](F-001-desktop-host.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Detect the actual running slideshow and maintain a stable session identity without opening a duplicate PowerPoint instance.

## User flow and requirements
- Attach through the running-object table on a dedicated STA/message loop.
- When no show is active, display waiting; detect begin, end, external navigation and deck changes.
- Exactly one supported linear show; build ordered non-hidden eligible slide IDs and preserve original deck indices.

## Modules and responsibilities
- `desktop_companion/src/DeckRelay.PowerPoint (COM adapter)`
- `desktop_companion/src/DeckRelay.Core/Session (snapshot, capabilities, identity)`

## Contract and state
- IPresentationAdapter.ReadSession/GetSlides and change notification; stable sessionId and deckRevision.
- Events are refresh hints; query actual View.Slide after transition with modest polling. COM calls serialized; no Office types in Core.

## Failure handling and privacy
- Busy/closed Office and unsupported/ambiguous custom or range shows fail closed; clear IDs and controls.
- Do not launch Office, edit decks, infer slide state, or treat filename as unique identity.

## Acceptance and test plan
Results record actual runs only; anything not executed stays **Not run**.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-002-01 | unit | Mock maps hidden slides to eligible order; unsupported show disables capabilities. | Passed |
| TC-F-002-02 | contract | Start/end/deck replace creates retired/new session IDs; revisions correct. | Passed |
| TC-F-002-03 | manual | On Windows, start mid-deck, navigate with keyboard, close/switch deck; verify actual state. | Not run |

## Implementation and test evidence
- Implementation paths / PR: `desktop_companion/src/DeckRelay.Core/{Adapters,Session,Navigation}`, `desktop_companion/src/DeckRelay.PowerPoint/{Com,Session}`; PR [#2](https://github.com/SamNijin/deckrelay/pull/2), [#4](https://github.com/SamNijin/deckrelay/pull/4).
- Actual test command, date, environment, result and evidence: 2026-12-26, Ubuntu, .NET SDK 10.0.405, `SessionTests` and `RuleTests`: passed. The COM code compiles but has not been run. TC-F-002-03 needs Windows with PowerPoint.
- Known defects: [BUG-0001](../bugs/BUG-0001-powerpoint-attach.md) and [BUG-0002](../bugs/BUG-0002-slideshow-not-detected.md), in progress.
- Update this file and the feature register in the same PR as code and tests.
