# DeckRelay roadmap

Status: V1.0 is implemented and tested with synthetic slides. Its boxes stay open until the [manual acceptance plan](docs/development/MANUAL_ACCEPTANCE.md) passes on real hardware. V1.1 has started: the owner approved it on 2026-12-26, before V1.0 acceptance. That does not change what V1.0 needs for its release. The authoritative technical requirements and acceptance gates are in [the specification](docs/DeckRelay_Technical_and_Engineering_Specification_v3.pdf), sections 09–13. One repository, two projects, independent builds and a shared protocol. The [feature index](docs/features/README.md) lists every item with a stable ID, required tests and current status. [Documentation and bug workflow](docs/development/DOCUMENTATION_WORKFLOW.md) and [branching](docs/development/BRANCHING_STRATEGY.md) apply to all milestones.

## V1.0 — Core public release (implement first)

- [ ] Windows companion with PowerPoint COM adapter and synthetic mock.
- [ ] Secure user-started HTTPS/WSS LAN host, QR pairing, pinning, token expiry/revoke.
- [ ] Flutter Android presenter with current/previous/next static previews and slide picker.
- [ ] Navigation, real-time host synchronization, boundaries and hidden-slide handling.
- [ ] Speaker notes opt-in, elapsed/countdown, presenter, clicker and teleprompter modes.
- [ ] Reconnect, cache, accessible UI, tests and documented limitations.
- [ ] Root build, CI, issue templates, license review, release artifacts and real-host validation.

## V1.1 — Collaboration and advanced controls (in progress)

- [ ] Laser pointer, blackout/resume, reversible annotations (do not edit source presentation).
- [ ] Multiple paired clients, viewer/read-only, presenter role and desktop operator controls.
- [ ] Explicit controller transfer/revoke, server-side authorization, optional shared timer.

## V1.2 — Presentation experience (deferred)

- [ ] Layout customization, accessible gesture navigation and optional volume/media/touchpad controls.
- [ ] iOS and tablet experience; optional browser remote inside the existing desktop project.
- [ ] Capability/permission and real-platform validation.

## V2.0 — Universal presentation adapters (exploration)

- [ ] LibreOffice Impress, Linux/Windows adapter.
- [ ] Keynote/macOS adapter.
- [ ] Google Slides adapter (only after platform feasibility, access and security review).
- [ ] Optional live animation/video preview and voice navigation, privacy-first and opt-in.

## Release policy

A checked item requires implementation, applicable tests and documented evidence. No future features are claimed to exist. V1.2 and later need separate authorization. Add issues for each task in the one public repo. Record feature capability, platform limitations, migration implications and release version in any proposal.
