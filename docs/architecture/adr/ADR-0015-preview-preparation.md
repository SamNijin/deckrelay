# ADR-0015 — Slide images prepared in advance, photos as JPEG

- Status: accepted for testing; not yet measured with PowerPoint
- Date: 2026-12-27
- Links: F-005; [technical specification](../../technical-spec.md), sections on the preview pipeline and image endpoint

## Context
The owner reported that slides with much image data take long to appear on the phone. Each image was exported when the phone asked for it, was thrown away when the phone moved on before it was ready, and was always a PNG. A PNG of a photo is several times larger than a JPEG.

A first version prepared images only on the computer. The owner found that the first slide appeared quickly and the others still did not, and asked for all slides to be loaded.

The specification exports the current and adjacent slides first and all others on request.

## Options
1. Keep exporting on request and only shrink the files.
2. Export the whole deck when the slideshow starts. PowerPoint draws one image at a time, so this can slow down the presentation.
3. Export a few slides ahead at once, and the rest of the deck only while nothing else happens.

## Decision
- One worker exports one image at a time. It takes the image of the current slide first if a phone waits for it, then other requests, then the current slide, its neighbors and three slides ahead, then the rest of the deck.
- The rest of the deck is exported only while a device is connected and one second after the last slide change, with a pause of 0.1 seconds between images. This part stops at 48 MB; the store holds 64 MB.
- The phone loads all slides in the background, one at a time: the current slide, then all after it, then those before it. After a slide change it waits one second before it loads slides more than three ahead. It stops when its 48 MB of image memory are nearly full.
- A finished image is kept even if the phone that asked for it has moved on. A slide that fails is not repeated in the background.
- An image above 150 KB becomes a JPEG with quality 85 if that saves at least 40 %. Text and drawings stay PNG, because they are sharper and often smaller that way. The protocol already allows both types.
- When the deck is ready, the companion shows the number of images, the time PowerPoint needed and the average size. It names no slide, title or file.

## Consequences
- Navigation still goes first in the PowerPoint queue, but a command can wait for one export that has already started, as before.
- Loading all slides soon has priority over sparing PowerPoint. Animations may be less smooth while images are still being drawn. This must be watched in TC-F-005-06.
- PowerPoint does more work in total, because slides are exported that nobody may look at.
- The phone still loads the full image for small previews. Smaller images would extend the protocol and are not part of this decision.

## Validation
`PreviewPreparationTests` cover order, reuse, failure, limits and waiting. `deck_loader_test.dart` covers the phone. `PhotoCompressorTests` run on Windows only. TC-F-005-06 must confirm the effect with a deck of photos in PowerPoint.
