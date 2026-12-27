# BUG-0002 — Phone shows "PowerPoint is not running" when a slideshow starts

- Status: released
- Severity: high
- Feature ID: [F-002](../features/F-002-powerpoint-session.md)
- GitHub issue: [#31](https://github.com/SamNijin/deckrelay/issues/31); first reported by the owner directly
- Affected version / environment: 1.1.0-beta.2 on Windows; Windows and PowerPoint versions not recorded
- Owner: SamNijin
- Reported / verified dates: 2026-12-27 / confirmed by the owner on 2026-12-27

## Symptoms and expected behavior
The phone is connected. When the slideshow starts in PowerPoint, the phone says that PowerPoint is not running. Expected: the phone shows the current slide and its controls.

## Reproduction
Reported from a real computer, not reproduced with real PowerPoint by a developer yet. Steps: connect the phone, open a presentation, press F5.

## Root cause
Most likely cause, from code review. The problem is gone with the fix, but which defect caused it was not recorded. These defects fit the symptoms. The first two are reproduced with a stand-in for PowerPoint:

- The window handle of the show was required to read a show, although only the pointer and drawings need it.
- One slide title that could not be read made the whole show unreadable.
- PowerPoint counted as open only if it had one of two known window classes. A show in another kind of window looked like a closed PowerPoint (introduced with the change for BUG-0001).
- The phone used "PowerPoint is not running" for every unknown reason, and the companion did not keep the error, so the actual cause was not visible.

## Workaround
None known.

## Solution
- `PowerPointSession` reads a show without a window handle and skips titles that cannot be read.
- `RunningPowerPoint` accepts every visible window of the PowerPoint process except the splash screen. If Windows does not list PowerPoint as running yet, it connects through the slide window.
- `SessionCoordinator.ReadFailed` reports the error behind an unavailable session. The companion shows its type under Activity and writes the code location to `error.log`. It never reaches the phone.
- The phone distinguishes "not connected" and "not answering" from "not running".

Residual risk: if PowerPoint refuses another call, the show is still unavailable, but `error.log` now names the place.

## Regression and verification
- `ShowReadingTests`, `SessionTests` and the phone's waiting screen test, 2026-12-27, Ubuntu, .NET SDK 10.0.400: passed. The two `BUG_0002` tests fail with the code of 1.1.0-beta.2.
- The owner confirmed on 2026-12-27 that a real slideshow works from the phone. Exact Windows and PowerPoint versions were not recorded. The step-by-step manual check was **not run**. It is TC-F-002-03 in the [manual acceptance plan](../development/MANUAL_ACCEPTANCE.md).

## Resolution and release
Pull request: [#30](https://github.com/SamNijin/deckrelay/pull/30), merged. First released in [v1.1.0-beta.3](https://github.com/SamNijin/deckrelay/releases/tag/v1.1.0-beta.3). Reopen the issue if it happens again.
