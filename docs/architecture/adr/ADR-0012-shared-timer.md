# ADR-0012 — One host-side timer shared by all devices

- Status: accepted; not yet run on physical phones
- Date: 2026-12-26
- Links: F-019, F-009, F-017; extends [protocol v1](../../../protocol/README.md)

## Context
In V1.0 each phone shows the time since the show began and can set its own countdown. With several devices, the presenter wants everyone to see the same countdown and to pause or reset it. Device clocks may be wrong, and devices join and reconnect at any time.

## Options
1. Send timer events and let each device keep its own clock. A device that misses an event is wrong until the next one.
2. Send the end time. It depends on the device's clock and cannot express a pause.
3. Keep the timer on the host and send its elapsed time with every state.

## Decision
- Each session has one shared timer on the host. It starts with the V1.0 timer anchor, so nothing changes until the presenter uses it. A new session gets a new timer.
- The state carries the elapsed time at its `serverTime`. A device adds its own monotonic time since it received that state. Every new state corrects the drift.
- The presenter can set or clear a planned length and pause, resume or reset the timer. These are ordinary commands with the same revision check, deduplication and role check. They never reach the presentation app.
- The operator has no timer controls in the companion window. The presenter covers the need, and one source of changes is easier to follow.
- The countdown on a single phone stays. The shared planned length replaces it on screen while one is set.
- Reset asks for confirmation on the phone, because the time so far cannot be restored.

## Consequences
- A timer change and a slide change at the same moment can refuse one of them with `stale_revision`, as with other commands.
- V1.0 apps ignore the shared timer and keep showing the time since the show began.
- If someone changes the computer's clock during a show, the elapsed time jumps by that amount.

## Validation
`SharedTimerTests`, `RoleTests`, the shared fixtures, the app tests and the end-to-end test cover it with synthetic slides. Several physical devices are open (TC-F-019-03).
