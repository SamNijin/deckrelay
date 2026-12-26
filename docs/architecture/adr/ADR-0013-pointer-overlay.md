# ADR-0013 — Laser pointer in an overlay window

- Status: accepted for testing; off by default with PowerPoint until verified
- Date: 2026-12-26
- Links: F-014, F-015, F-017; extends [protocol v1](../../../protocol/README.md)

## Context
The presenter wants to point at the projected slide from the phone. The project forbids moving the mouse, sending keys and changing the presentation. F-014 also requires checking the behavior with the real engine before enabling it.

## Options
1. PowerPoint's own laser pointer. We found no documented way to place it from outside without moving the mouse.
2. Draw on the slide through PowerPoint. PowerPoint can offer to keep such drawings in the file.
3. A transparent window of the companion above the slide.

## Decision
- The companion shows the pointer in its own window. The window takes no focus and no clicks, and exists only on the screen.
- The adapter reports where the slide is on the screen, in physical pixels and without the black bars. Without that area, the pointer is not offered.
- Places are shares of the slide's width and height, from 0 to 1.
- Pointer messages are not commands. They have no revision and no answer, because the next move replaces the last one. The host ignores moves off the slide, for another slide or session, from anyone but the presenter, and above 60 per second.
- The pointer disappears when the slide, session, role, connection or screen state changes, when the finger leaves the slide, and after two seconds without a message.
- After a slide change the finger must touch again, so the pointer never lands on a slide the presenter did not aim at.
- With PowerPoint the pointer is off. Starting the companion with `--pointer` enables it for the acceptance test.

## Consequences
- Screen sharing of only the PowerPoint window does not include the pointer. Sharing the whole screen does.
- The companion is now DPI-aware per monitor, which can change how its window looks on mixed screens.
- In mock mode there is no slideshow window, so nothing appears on the computer.

## Validation
`PointerTests`, `RoleTests`, the area calculation in `RuleTests`, the shared fixtures, the app tests and the end-to-end test cover the rules. The overlay window has only been compiled. TC-F-014-03 decides whether it can be enabled by default.
