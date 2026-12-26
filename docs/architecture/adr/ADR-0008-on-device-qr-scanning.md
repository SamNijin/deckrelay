# ADR-0008 — QR scanning without Google ML Kit

- Status: accepted
- Date: 2026-12-26
- Links: F-003; replaces the `mobile_scanner` suggestion in [specification](../../technical-spec.md) section 03

## Context
The specification suggests `mobile_scanner` where appropriate. On Android it bundles Google ML Kit, which is proprietary. ML Kit adds Google's data transport services to the app and, according to [Google's disclosure](https://developers.google.com/ml-kit/android-data-disclosure), sends device, app and performance data to Google. DeckRelay promises no telemetry and local network use only.

## Options
1. Keep `mobile_scanner` and remove ML Kit's transport components from the manifest. This relies on undocumented behavior and keeps a proprietary dependency.
2. Use `flutter_zxing`. It has no telemetry but compiles native C++ during the build.
3. Use the Flutter team's `camera` plugin for frames and `zxing2`, a pure Dart decoder.

## Decision
Option 3. `decodeQr` is a pure function over the brightness plane of a frame. The scan screen decodes one frame at a time in a background isolate and drops the rest. Frames are never stored.

The camera plugin also declares microphone and storage permissions and requires a camera. The app manifest removes all three, and audio is disabled in code.

## Consequences
- Every scanning dependency is open source, and the app contains no analytics transport.
- Decoding can be tested without a camera.
- Decoding is probably slower than ML Kit and less tolerant of blur. Manual entry remains available.
- `zxing2` was last released in June 2025. The decoder sits behind one function, so it can be replaced.

## Validation
`test/features/connection_qr_decoder_test.dart` covers row padding, rotation, low contrast, noise and malformed frames. CI fails if the merged manifest regains analytics components or unwanted permissions. Scanning with a physical camera is still open (TC-F-003-03).
