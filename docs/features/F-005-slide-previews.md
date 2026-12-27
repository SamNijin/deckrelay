# F-005 — Current, previous and upcoming slide previews

- Release: V1.0
- Status: implemented
- Depends on: [F-002](F-002-powerpoint-session.md), [F-003](F-003-secure-pairing.md), [F-004](F-004-state-sync.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Display legible static slide images and adjacent thumbnails with original aspect ratio.

## User flow and requirements
- Load eligible slide list, prioritize current then neighbors, lazy-load picker thumbnails.
- Prepare three slides ahead at once and the rest of the deck while the presenter pauses. The phone loads all slides in the background, so every slide is there before it is needed. See [ADR-0015](../architecture/adr/ADR-0015-preview-preparation.md).
- Send photos as JPEG when that is much smaller; keep text and drawings as PNG.
- Use placeholders/retry independently; labels and navigation work even when images fail.
- Invalidate by sessionId + deckRevision + slideId, purge on session/disconnect.

## Modules and responsibilities
- `mobile_app/lib/features/preview/{domain,data,presentation}`
- `desktop_companion/src/DeckRelay.Core/Preview`
- `desktop_companion/src/DeckRelay.PowerPoint/Preview`
- `desktop_companion/src/DeckRelay.Server/Endpoints`
- `desktop_companion/src/DeckRelay.Desktop/Preview`

## Contract and state
- GET /api/v1/sessions/{sessionId}/slides and /slides/{slideId}/image?rev=N; ETag/304 and image/png or JPEG.
- Slide.Export through STA with bounded work; preserve ratio (max long edge target 1280), prioritize control commands.

## Failure handling and privacy
- Do not expose paths, arbitrary file access or preview content in logs; authenticate each fetch.
- 404 unknown, 409 stale, 503 unavailable; no cross-session cache leaks. Static previews are not animation/video.

## Acceptance and test plan
Results record actual runs only; anything not executed stays **Not run**.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-005-01 | unit | Cache key includes revision and IDs; orphan images evicted on close. | Passed |
| TC-F-005-02 | integration | ETag, stale revision, unauthorized and invalid ID checks. | Passed |
| TC-F-005-03 | manual | 16:9/4:3/large deck preview fidelity; interrupted load does not block navigation. | Not run |
| TC-F-005-04 | unit | The current slide goes first, slides ahead are prepared, the rest of the deck waits for a device and a pause, finished images are kept, failures and limits stop repeated work. | Passed |
| TC-F-005-05 | Windows | Large photos become a smaller JPEG of equal dimensions; small or unreadable images stay unchanged. | Passed |
| TC-F-005-07 | unit | The phone loads the whole deck with the current slide first, shares downloads, and continues after failures, a changed deck and a lost link. | Passed |
| TC-F-005-06 | manual | With a deck of photos in PowerPoint, images appear sooner than before and navigation stays quick. | Not run |

## Implementation and test evidence
- Implementation paths / PR: `desktop_companion/src/DeckRelay.Core/Preview`, `desktop_companion/src/DeckRelay.Server/{PreviewStore,Endpoints}`, `desktop_companion/src/DeckRelay.PowerPoint/Preview`, `mobile_app/lib/features/preview`; PR [#2](https://github.com/SamNijin/deckrelay/pull/2), [#3](https://github.com/SamNijin/deckrelay/pull/3), [#4](https://github.com/SamNijin/deckrelay/pull/4), [#5](https://github.com/SamNijin/deckrelay/pull/5), [#6](https://github.com/SamNijin/deckrelay/pull/6), [#33](https://github.com/SamNijin/deckrelay/pull/33).
- Actual test command, date, environment, result and evidence: 2026-12-26, Ubuntu. .NET SDK 10.0.405 `ContentServiceTests`, `ContentEndpointTests`; Flutter 3.44.6 `local_rules_test.dart`, `session_controller_test.dart` and the end-to-end test: passed with synthetic images. TC-F-005-03 needs PowerPoint.
- 2026-12-27, Ubuntu, .NET SDK 10.0.400: `PreviewPreparationTests` passed. `PhotoCompressorTests` run on Windows only and passed in CI on pull request #33. Nothing has been measured with PowerPoint.
- 2026-12-27, Ubuntu, Flutter: `deck_loader_test.dart` passed with synthetic images.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.
