# BUG-0001 — Companion disturbs PowerPoint while it opens, and can fail to start silently

- Status: in_progress
- Severity: high
- Feature ID: [F-002](../features/F-002-powerpoint-session.md), [F-001](../features/F-001-desktop-host.md)
- GitHub issue: [#27](https://github.com/SamNijin/deckrelay/issues/27); first reported by the owner directly
- Affected version / environment: development build of 1.1.0; Windows 10 and Windows 11, exact builds and Office version not recorded
- Owner: SamNijin
- Reported / verified dates: 2026-12-27 / not verified on Windows

## Symptoms and expected behavior
- Windows 10: the companion opens, but opening PowerPoint next to it leads to something closing or not working properly. Expected: PowerPoint opens normally and the companion waits for a slideshow.
- Windows 11: `DeckRelay.exe` shows no window and no message. Expected: a window, or an explanation.

## Reproduction
Reported from real computers, not reproduced by a developer yet. Steps for Windows 10: start the companion, then open PowerPoint. Whether PowerPoint or the companion closes was not recorded.

## Root cause
Not confirmed. Code review found two defects that fit the symptoms:

- Without a slideshow, every 400 ms poll connected to PowerPoint, subscribed to its events, unsubscribed and released it. This also happened while PowerPoint was still starting, when releasing the last outside reference can make an Office application quit. Events could also arrive on other threads during a read.
- An error while the companion started ended the process without a message. The error behind the Windows 11 report is still unknown.

## Workaround
Open PowerPoint and start the slideshow before starting the companion.

## Solution
- `PowerPointSession` connects only when a PowerPoint window is visible, keeps that one connection, and releases it when the windows are gone. `RunningPowerPoint` checks for windows without calling PowerPoint.
- `ApplicationEvents` receives events on the thread that subscribed.
- `App` reports a failed start in a message box. `ErrorReport` writes error types and code locations to `%LOCALAPPDATA%\DeckRelay\error.log`, without messages, because these can contain paths or presentation names.
- The window explains when PowerPoint is open but cannot be reached.

Residual risk: a crash inside Windows or .NET itself still shows no message. The Windows event log has the details in that case.

## Regression and verification
- `AttachTests` and `ErrorReportTests`, 2026-12-27, Ubuntu, .NET SDK 10.0.400: passed. Four of the five attach tests fail with the former behavior.
- Windows 10 and 11 with real PowerPoint: **Not run**. Use TC-F-001-03, TC-F-002-03 and "Also confirm" in the [manual acceptance plan](../development/MANUAL_ACCEPTANCE.md).

## Resolution and release
Merged PR/commit: [#26](https://github.com/SamNijin/deckrelay/pull/26) contains the changes above; fixed version/tag: pending. The status stays in_progress until both Windows versions are checked.
