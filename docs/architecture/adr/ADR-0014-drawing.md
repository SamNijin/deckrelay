# ADR-0014 — Drawings as commands, shown in the overlay window

- Status: accepted for testing; off by default with PowerPoint until verified
- Date: 2026-12-26
- Links: F-015, F-014, F-017; builds on [ADR-0013](ADR-0013-pointer-overlay.md), extends [protocol v1](../../../protocol/README.md)

## Context
The presenter wants to mark the projected slide for a moment. The presentation file must not change, and nothing may be stored. The phone must not show a mark as visible to the audience when it is not.

## Options
1. PowerPoint's own ink. PowerPoint can offer to keep it in the file.
2. Stream every point while the finger moves. The audience sees the line grow, but every lost or late point needs repair.
3. Send each finished stroke as one confirmed command and draw it in the overlay window.

## Decision
- A finished stroke is one `draw` command. `undo_drawing` removes the last stroke and `clear_drawings` removes all. They use the revision check, deduplication, role check and acknowledgement of all commands.
- A stroke has one of four colors, one of two widths, and 1 to 200 points on the slide. A slide holds up to 50 strokes. The phone reduces the detail of longer lines instead of cutting them off.
- The host keeps strokes in memory. They end with the slide, the session, the presenter's control or the presenter's connection. They do not return when the slide does.
- During a black screen the strokes stay but are not shown, and new ones are refused.
- The state carries only `drawingCount`. Viewers do not receive the strokes, because their phones show the slide image and not the overlay.
- The phone shows unconfirmed strokes paler than confirmed ones.
- With PowerPoint, drawing is off. Starting the companion with `--drawing` enables it for the acceptance test.

## Consequences
- The audience sees a line when the finger lifts, not while it moves.
- A short loss of Wi-Fi removes the drawings.
- The limits of the overlay window in ADR-0013 apply here too.

## Validation
`AnnotationTests`, `RoleTests`, the shared fixtures, the app tests and the end-to-end test cover the rules. The overlay window has only been compiled. TC-F-015-03 must confirm that PowerPoint and the file stay unchanged.
