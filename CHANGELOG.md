# Changelog

This records actual changes, not planned features. See ROADMAP.md for future releases.

## Unreleased — V1.1.0

The first release. It combines the V1.0 and V1.1 milestones.

### Packages

- Added the license texts of all distributed components to the app and the Windows package, with a CI check for new Android libraries.

### Fixes

- A slideshow is no longer reported as "PowerPoint is not running" when one slide title or the window handle cannot be read. The phone names the actual problem, and the companion keeps the error in its log (BUG-0002). Confirmed by the owner with a real slideshow.
- The companion no longer connects to PowerPoint while it is starting, and keeps one connection instead of a new one every 400 ms. A failed start now shows a message and writes an error log (BUG-0001). Confirmed by the owner on Windows.

### Slide images

- The phone loads all slides in the background, and the companion prepares their images in advance and sends photos as JPEG, so slides should appear at once (F-005, ADR-0015). Not yet measured with PowerPoint.

### Logo

- Added the DeckRelay logo as the icon of both apps, in the companion window and on the first screen of the phone app.
- Matched the colors of both apps to the logo: sand, ink and sage, with a dark version on the phone.

### Companion window

- Redesigned the companion window in the colors of the phone app, with an app icon, a slide progress bar and one card each for the slideshow, devices, connection and activity (F-001, F-018).

### V1.1 features

- Added blackout and resume from the phone, confirmed by the computer (F-016, ADR-0010). Not yet run against PowerPoint.
- Added pairing of up to eight devices with one presenter and read-only viewers, enforced by the computer (F-017, ADR-0011).
- Added a device list to the companion window: give control, allow notes, revoke one or all devices, and answer requests for control from viewers (F-018).
- Added a timer shared by all devices, which the presenter can set, pause, resume and reset (F-019, ADR-0012).
- Added a laser pointer in an overlay window (F-014, ADR-0013). With PowerPoint it is off unless the companion starts with `--pointer`, because it has not been tested with a real slideshow.
- Added temporary drawings above the slide with undo and clear (F-015, ADR-0014). With PowerPoint they are off unless the companion starts with `--drawing`, for the same reason.

### V1.0 features

- Added the engine-neutral .NET core: session identity and revisions, hidden-slide mapping, confirmed navigation, preview and notes policy, timer anchor (F-002, F-004, F-005, F-006, F-008, F-009).
- Added the synthetic adapter and an adapter contract test suite (F-012).
- Added the HTTPS/WSS host: per-run pinned certificate, single-use pairing, one revocable controller, REST and WebSocket protocol v1, bounded preview store (F-001, F-003, F-004, F-005, F-008).
- Added the PowerPoint adapter on a dedicated STA thread and the WPF companion window. Neither has been run against PowerPoint yet (F-001, F-002, F-005, F-006, F-008).
- Added the Flutter session core: pinned transport, pairing input checks, confirmed-state reducer, reconnect, memory-only previews and notes, host-anchored timer (F-003, F-004, F-005, F-008, F-009, F-011).
- Added a portable development host with synthetic slides (F-012).
- Added the Android interface: pairing by camera or manual entry, presenter, clicker and teleprompter modes, slide picker, countdown (F-003, F-007, F-009, F-010, F-013).
- Replaced the ML Kit based scanner with an open-source one, because ML Kit reports usage data to Google (F-003, ADR-0008).
- Added end-to-end tests of the app's networking against the real .NET server (F-012).
- Documented error and close codes in `protocol/README.md`.
- Added the `deckrelay-windows-mock`, `deckrelay-flutter` and `deckrelay-end-to-end` CI checks.
- Added a manual build workflow for `both`, `android` or `desktop`, which also attaches packages to published releases. Artifacts now expire after one day, and a cleanup runs twice a day.
- Rewrote the README for users and contributors.
- Changed the branching policy: `develop` is permanent, and the owner merges it into `main` (ADR-0009).

## Handoff revision 3.0 (2026-12-26)

- Adopted DeckRelay as working project name and the deckrelay monorepo/DeckRelay solution naming (availability unverified).
- Added 30 feature documents and 90 target acceptance cases, registry/index, documentation-first PR gates, modular architecture and baseline ADRs.
- Added defect register, verified-solution template, explicitly hypothetical example and troubleshooting guide; no observed runtime issues or fixed bugs.
- Defined protected-main GitHub Flow, short-lived feature/fix/docs branches, review/CI requirements, hotfix/forward-port and release discipline.
- Added portable docs checker and docs-check workflow; updated issue/PR templates and CLAUDE.md. Local file checks only; no GitHub CI run.

## Previous — handoff revision 2.0 (2026-12-26)

- Expanded technical specification to V1.0 open-source scope: notes, timer, presenter/clicker/teleprompter and capability-oriented adapter architecture.
- Added public-release roadmap toward V1.1, V1.2 and V2.0.
- Updated shared protocol examples with timer, capabilities and notes privacy contract.
- Added one-root repository rules, build orchestration scaffold, contribution/security documentation, issue/PR templates, provisional MIT license and third-party provenance policy.
- No runnable applications, CI execution, real PowerPoint or device tests, or public release yet.

## Previous — handoff revision 1.0

- Initial Windows and Flutter project scaffolds and technical plan.
