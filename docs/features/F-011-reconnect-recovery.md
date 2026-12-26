# F-011 — Reconnect, offline and error recovery

- Release: V1.0
- Status: implemented
- Depends on: [F-003](F-003-secure-pairing.md), [F-004](F-004-state-sync.md), [F-005](F-005-slide-previews.md), [F-008](F-008-speaker-notes.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Maintain reliable controls during network loss and Office interruptions without replaying uncertain commands.

## User flow and requirements
- On disconnect, keep last preview marked stale, clear notes and disable navigation.
- Bounded exponential reconnect with jitter, authenticate, pull full session and discard stale/old IDs.
- If revoked or pin mismatch, require new explicit pairing; display connection or Office-specific reason.

## Modules and responsibilities
- `mobile_app/lib/core/network`
- `mobile_app/lib/features/connection/application`
- `mobile_app/lib/features/session/application`
- `desktop_companion/src/DeckRelay.Server/WebSockets`

## Contract and state
- WebSocket keepalive and reconnect; expectedRevision/requestId; no silent resend.
- Backoff 0.5/1/2/4/8s with jitter cap 10s; fresh REST/WS state before enabling.

## Failure handling and privacy
- Handle duplicate, delayed/out-of-order messages and connection loss mid-command.
- Only stale preview may remain visible temporarily; purge cache per spec and never retain notes.

## Acceptance and test plan
Results record actual runs only; anything not executed stays **Not run**.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-011-01 | unit | Backoff, revocation and stale command reduce correctly. | Passed |
| TC-F-011-02 | integration | Disconnect mid-command and reconnect without replay; new session invalidates cache. | Passed |
| TC-F-011-03 | manual | Disable Wi-Fi on phone during show; restore and confirm actual current slide. | Not run |

## Implementation and test evidence
- Implementation paths / PR: `mobile_app/lib/core/network`, `mobile_app/lib/features/session/application`; PR [#5](https://github.com/SamNijin/deckrelay/pull/5), [#6](https://github.com/SamNijin/deckrelay/pull/6).
- Actual test command, date, environment, result and evidence: 2026-12-26, Ubuntu, Flutter 3.44.6. `session_controller_test.dart` (lost command is not repeated, images leave the cache with their session), `security_test.dart` and `test/e2e/host_e2e_test.dart` (reconnect to the current slide on the real .NET host): passed. TC-F-011-03 needs a real phone.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.
