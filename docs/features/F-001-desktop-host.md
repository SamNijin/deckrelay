# F-001 — Desktop host lifecycle

- Release: V1.0
- Status: in_progress
- Depends on: None (foundation)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Provide an explicit, discoverable Windows companion that starts the local service only when the operator asks.

## User flow and requirements
- Launch in an interactive Windows session; default LAN listener off.
- Choose a valid private LAN adapter and configurable port (default 8765), Start, view status and pairing QR, then Stop or close.
- Show Office availability, show status, controller identity, notes-sharing state and revoke.

## Modules and responsibilities
- `desktop_companion/src/DeckRelay.Desktop (WPF view models and composition root)`
- `desktop_companion/src/DeckRelay.Server (host startup/shutdown)`
- `desktop_companion/src/DeckRelay.Core (lifecycle/coordinator)`

## Contract and state
- WPF owns host lifetime; close/Stop revokes credentials, cancels work, purges previews and never quits PowerPoint.
- Capabilities reflect actual adapter availability; the configured LAN address must be reachable, not localhost or 0.0.0.0.

## Failure handling and privacy
- Handle port already in use, firewall denial and adapter disconnect with human-readable errors; no automatic firewall bypass.
- Logs contain no notes, slides, QR secrets, bearer tokens or filesystem paths.

## Acceptance and test plan
Results record actual runs only; anything not executed stays **Not run**.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-001-01 | unit | Start/stop is idempotent; cancellation and cleanup happen once. | Passed |
| TC-F-001-02 | integration | Bind only the selected private interface; verify port conflict is reported. | Passed |
| TC-F-001-03 | manual | Start/stop WPF with PowerPoint open and verify Office remains running. | Not run |

## Implementation and test evidence
- Implementation paths / PR: `desktop_companion/src/DeckRelay.Server/{CompanionHost,ProtocolListener,HostOptions}.cs`, `desktop_companion/src/DeckRelay.Desktop`; PR [#3](https://github.com/SamNijin/deckrelay/pull/3), [#4](https://github.com/SamNijin/deckrelay/pull/4).
- Actual test command, date, environment, result and evidence: 2026-12-26, Ubuntu, .NET SDK 10.0.405, `HostLifecycleTests` and `MainViewModelTests`: passed. 2026-12-27: the package was started under Wine 10 on Linux with synthetic slides, and the window was checked by screenshot. Connecting a phone cannot be tested there, because Wine does not support the certificate. This does not replace the Windows checks. TC-F-001-03 needs Windows with PowerPoint.
- Known defects: [BUG-0001](../bugs/BUG-0001-powerpoint-attach.md), in progress.
- Update this file and the feature register in the same PR as code and tests.
