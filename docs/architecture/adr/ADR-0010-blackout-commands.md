# ADR-0010 — Blackout as explicit, confirmed commands

- Status: accepted; not yet run against PowerPoint
- Date: 2026-12-26
- Links: F-016, F-004, F-006; extends [protocol v1](../../../protocol/README.md)

## Context
The presenter can hide the projected slide and show it again from the phone. The PC keyboard can do the same at any time, so both sides may act at once. In PowerPoint, changing the slide during a blackout is expected to end it.

## Options
1. One toggle command. It does the opposite of what the presenter wants if the PC changed the screen a moment earlier.
2. Two explicit commands, `blackout` and `resume`, confirmed from the engine's real state.
3. Simulated B key presses. The project forbids key injection, and the result cannot be confirmed.

For slide changes during a blackout: allow them, or refuse them until the slide is shown again.

## Decision
- Use two explicit commands with the same request IDs, revision check and acknowledgement as navigation. Repeating a command that is already in effect succeeds without calling the engine.
- The state carries `blackedOut`, read from the engine. The capability `blackout` says whether the host supports it.
- Slide changes from the phone are refused with `blacked_out`. Otherwise a tap on Next could show a slide to the audience by surprise. The PC keyboard keeps working, and the phone follows it.
- A lost connection does not change the screen. A new show starts visible.
- The fields and commands are additions, so the protocol stays at version 1. An app without them ignores the fields, and an app connected to an older host hides the button.
- In PowerPoint the adapter sets `SlideShowView.State`. Only the black screen counts as a blackout; the white screen does not.

## Consequences
- To change the slide unseen, the presenter must use the PC keyboard.
- `NavigationCommand` is now `PresenterCommand`, because commands no longer only navigate.

## Validation
`BlackoutTests`, the adapter contract tests, `SessionSocketTests`, the shared fixtures, the app tests and the end-to-end tests cover it with synthetic slides. Behavior in PowerPoint is open (TC-F-016-03).
