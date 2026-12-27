# ADR-0006 — Late-bound PowerPoint automation

- Status: accepted; real PowerPoint behavior not yet verified
- Date: 2026-12-26
- Links: F-002, F-005, F-006, F-008; refines [ADR-0002](ADR-0002-adapter-boundary.md)

## Context
The specification suggests the Office interop assemblies. Microsoft does not publish a supported PowerPoint interop package on NuGet, and the available packages are third-party uploads of Microsoft binaries, which this repository's provenance rules do not allow. CI has no Office installation.

## Options
1. A third-party interop package.
2. A COM reference that is resolved on the build machine, which then needs Office to build.
3. Late binding with `dynamic`, plus a small hand-written event interface.

## Decision
Use late binding. Keep every COM call in `DeckRelay.PowerPoint`, on one single-threaded apartment with its own message loop. Read plain values first and decide with rules that have no COM dependency (`ShowRules`, `NotesReader.Normalize`, `SlideExporter.Fit`, `OfficeCall.Classify`).

- Events are hints. If subscribing fails, a 400 ms poll still finds every change.
- Only calls that Office refused to start are retried. A navigation with an unknown outcome is never repeated.
- Work that was cancelled while queued never runs, so a timed-out navigation cannot happen later.
- A PowerPoint reference is held only while PowerPoint has a visible window, so the companion neither disturbs a starting PowerPoint nor keeps a closed one alive. (Changed on 2026-12-27 for [BUG-0001](../../bugs/BUG-0001-powerpoint-attach.md); before, it was held only during a show.)
- Exports have lower priority than reads, navigation and notes.

## Consequences
- The solution builds without Office, on Linux too.
- The compiler cannot check member names. The [manual acceptance plan](../../development/MANUAL_ACCEPTANCE.md) is therefore required before release.
- PowerPoint offers no reliable signal for content edits during a show. Structure changes appear within about 5 seconds; for content edits the operator uses Reload slide images.

## Validation
`DeckRelay.PowerPoint.Tests` covers the rules anywhere and the apartment on Windows. COM calls have no automated coverage.
