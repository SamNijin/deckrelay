# ADR-0007 — Pinned dart:io transport and memory-only content

- Status: accepted
- Date: 2026-12-26
- Links: F-003, F-004, F-005, F-008, F-011; refines [ADR-0003](ADR-0003-local-security.md)

## Context
The specification suggests Dio, web_socket_channel and cached_network_image where appropriate. REST and the WebSocket upgrade must share one certificate pin, and slide content should not reach the phone's disk.

## Options
1. The suggested packages, each configured separately for pinning.
2. One `dart:io` `HttpClient`, which can also perform the WebSocket upgrade.

## Decision
Use one `HttpClient` for everything. It trusts no certificate authority, so the pin check sees every certificate. Proxies and redirects are off. The app has no plaintext mode in any build; loopback hosts are accepted only outside release builds.

- `HostTransport` is the only network port. Repositories map JSON to domain types, and tests replace the port.
- Images live in a 48 MB in-memory cache keyed by session, deck revision and slide. cached_network_image is not used because it writes to disk.
- Notes exist only in a provider that is disposed when no screen shows them, and rebuilt on any change of link, session, slide or sharing.
- A lost certificate match or a rejected credential deletes the pairing. A new pairing always needs the user.

## Consequences
- Fewer dependencies and one place to review for TLS.
- Images load again after the app restarts.
- Restarting the connection on the computer changes the certificate, so the phone asks for a new code (see [ADR-0004](ADR-0004-ephemeral-host-credentials.md)).

## Validation
`test/e2e` runs this transport against the real server over TLS, including a wrong fingerprint. Behavior on a physical Android device is still open (TC-F-003-03).
