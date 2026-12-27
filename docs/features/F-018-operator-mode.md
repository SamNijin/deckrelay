# F-018 — Desktop operator management

- Release: V1.1
- Status: implemented
- Depends on: [F-017](F-017-multi-device-roles.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Give host operator clear control over paired devices and session permissions.

## User flow and requirements
- Show connected devices, roles, transfer requests, notes scope and revoke controls.
- One window with cards for the slideshow, devices, connection and activity. Only the controls that apply to the current state are shown. Colors follow Windows contrast themes.
- Require explicit confirmation for disruptive actions; record safe diagnostic events.
- Both apps show the same logo as app icon and in the interface. The source is `docs/brand/logo.svg`. Their colors come from the logo; text keeps a contrast of at least 4.5 to 1.

## Modules and responsibilities
- `desktop_companion/src/DeckRelay.Desktop/Devices`
- `desktop_companion/src/DeckRelay.Core/Authorization`

## Contract and state
- The window calls the coordinator and the register directly; no network endpoint can manage devices. Viewers can only ask for control. See [ADR-0011](../architecture/adr/ADR-0011-roles-and-control.md) and the [protocol](../../protocol/README.md).

## Failure handling and privacy
- Reject unauthorized device, invalid/stale transfer and races; never log credentials or note content.
- Confirm operator status from actual role state.

## Acceptance and test plan
Results record actual runs only; anything not executed stays **Not run**.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-018-01 | unit | Permission transition rules and audit metadata. | Passed |
| TC-F-018-02 | integration | Revoke client closes all its sockets and requests fail. | Passed |
| TC-F-018-03 | manual | Multiple devices, transfer and revoke via desktop UI. | Not run |

## Implementation and test evidence
- Implementation paths / PR: `desktop_companion/src/DeckRelay.Desktop/{Devices,ViewModels,Views}`, `desktop_companion/src/DeckRelay.Core/Authorization`, `mobile_app/lib/features/{session,presentation}`; [PR #18](https://github.com/SamNijin/deckrelay/pull/18), [PR #34](https://github.com/SamNijin/deckrelay/pull/34), [PR #36](https://github.com/SamNijin/deckrelay/pull/36).
- Actual test command, date, environment, result and evidence: 2026-12-26, Ubuntu. .NET SDK 10.0.405 `DevicesViewModelTests`, `RoleTests`; Flutter 3.44.6 app, domain and end-to-end tests: passed with synthetic slides. 2026-12-27: the package was started under Wine 10 on Linux with synthetic slides, and the window was checked by screenshot. Connecting a phone cannot be tested there, because Wine does not support the certificate. This does not replace the Windows checks.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.

## Release gate
The owner approved V1.1 on 2026-12-26. TC-F-018-03 must pass on Windows with two real phones before release.
