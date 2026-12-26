# F-004 — Authoritative state and real-time synchronization

- Release: V1.0
- Status: implemented
- Depends on: [F-002](F-002-powerpoint-session.md), [F-003](F-003-secure-pairing.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Keep phone and PowerPoint aligned, including navigation initiated from the PC.

## User flow and requirements
- Read session via authenticated REST; connect WebSocket and receive a complete snapshot.
- Reduce session_state by revision; refresh confirmed state after host changes.
- Wait for applicable confirmed state and correlated command acknowledgement; never predict next slide.

## Modules and responsibilities
- `mobile_app/lib/features/session/{domain,data,presentation}`
- `desktop_companion/src/DeckRelay.Core/Session`
- `desktop_companion/src/DeckRelay.Server/WebSockets`

## Contract and state
- GET /api/v1/session, /api/v1/ws; SessionState v1 includes sessionId, revision, deckRevision, capabilities, timerAnchor/serverTime and notes flag.
- requestId identifies command; expectedRevision rejects conflicting state; ack and state may arrive in either order.

## Failure handling and privacy
- Ignore stale/out-of-order events within one connection, reject old IDs, invalidate session on replacement.
- No unsafe automatic commands; serialized owner handles changes and rates.

## Acceptance and test plan
Results record actual runs only; anything not executed stays **Not run**.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-004-01 | unit | Reducer accepts newest revision and both ack/state arrival orders without false confirmation. | Passed |
| TC-F-004-02 | integration | WS broadcasts actual fake-host changed state, denies stale commands and duplicate IDs. | Passed |
| TC-F-004-03 | manual | PC keyboard/clicker changes appear on phone within target on real PowerPoint. | Not run |

## Implementation and test evidence
- Implementation paths / PR: `desktop_companion/src/DeckRelay.Core/Session`, `desktop_companion/src/DeckRelay.Server/WebSockets`, `mobile_app/lib/features/session`; PR [#2](https://github.com/SamNijin/deckrelay/pull/2), [#3](https://github.com/SamNijin/deckrelay/pull/3), [#5](https://github.com/SamNijin/deckrelay/pull/5).
- Actual test command, date, environment, result and evidence: 2026-12-26, Ubuntu. .NET `SessionSocketTests` and Flutter 3.44.6 `test/features/session_domain_test.dart`: passed. TC-F-004-03 needs PowerPoint.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.
