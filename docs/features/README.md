# Feature documentation index

Every product capability has an ID, module boundary, behavior/contract, failure policy and acceptance tests. Update the individual doc, registry and test evidence in the same PR as implementation. Status reflects evidence recorded in each document: **implemented** means code and automated tests exist while real-platform checks are still open; **deferred** features have no code. See [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

| ID | Feature | Release | Status |
|---|---|---|---|
| F-001 | [Desktop host lifecycle](F-001-desktop-host.md) | V1.0 | in_progress |
| F-002 | [Active PowerPoint session detection](F-002-powerpoint-session.md) | V1.0 | in_progress |
| F-003 | [Secure QR pairing and revocation](F-003-secure-pairing.md) | V1.0 | implemented |
| F-004 | [Authoritative state and real-time synchronization](F-004-state-sync.md) | V1.0 | implemented |
| F-005 | [Current, previous and upcoming slide previews](F-005-slide-previews.md) | V1.0 | implemented |
| F-006 | [Previous and Next navigation](F-006-slide-navigation.md) | V1.0 | implemented |
| F-007 | [Change Slide and thumbnail picker](F-007-slide-picker.md) | V1.0 | implemented |
| F-008 | [Speaker notes and privacy](F-008-speaker-notes.md) | V1.0 | implemented |
| F-009 | [Presentation elapsed timer and countdown](F-009-presentation-timer.md) | V1.0 | implemented |
| F-010 | [Presenter, clicker and teleprompter modes](F-010-presenter-modes.md) | V1.0 | implemented |
| F-011 | [Reconnect, offline and error recovery](F-011-reconnect-recovery.md) | V1.0 | implemented |
| F-012 | [Mock adapter and development validation](F-012-mock-adapter.md) | V1.0 | implemented |
| F-013 | [Accessibility and responsive layouts](F-013-accessibility.md) | V1.0 | implemented |
| F-014 | [Virtual laser pointer](F-014-laser-pointer.md) | V1.1 | in_progress |
| F-015 | [Reversible slide annotations](F-015-annotations.md) | V1.1 | in_progress |
| F-016 | [Blackout and resume](F-016-blackout-resume.md) | V1.1 | implemented |
| F-017 | [Multiple devices and presenter/viewer roles](F-017-multi-device-roles.md) | V1.1 | implemented |
| F-018 | [Desktop operator management](F-018-operator-mode.md) | V1.1 | implemented |
| F-019 | [Shared presentation timing](F-019-shared-timer.md) | V1.1 | implemented |
| F-020 | [Custom presenter layouts](F-020-custom-layouts.md) | V1.2 | deferred |
| F-021 | [Gesture navigation](F-021-gesture-navigation.md) | V1.2 | deferred |
| F-022 | [Optional touchpad and mouse controls](F-022-touchpad.md) | V1.2 | deferred |
| F-023 | [Volume and media playback controls](F-023-media-controls.md) | V1.2 | deferred |
| F-024 | [iOS and tablet client support](F-024-ios-tablet.md) | V1.2 | deferred |
| F-025 | [Optional browser remote](F-025-browser-remote.md) | V1.2 | deferred |
| F-026 | [LibreOffice Impress adapter](F-026-libreoffice-adapter.md) | V2.0 | deferred |
| F-027 | [Keynote adapter](F-027-keynote-adapter.md) | V2.0 | deferred |
| F-028 | [Google Slides adapter](F-028-google-slides-adapter.md) | V2.0 | deferred |
| F-029 | [Optional live animation/video preview](F-029-live-preview.md) | V2.0 | deferred |
| F-030 | [Optional voice navigation](F-030-voice-navigation.md) | V2.0 | deferred |

Create new IDs monotonically; do not reuse retired IDs. See [feature template](../templates/FEATURE_TEMPLATE.md).

### Registry rule

Fields: id, title, release, status, path, tests, depends, evidence (actual report/test references, empty before verification). Add releaseTag for released features. Verified/released requires actual evidence and every required test table row marked Passed; keep blocked checks visible and feature status below verified.
