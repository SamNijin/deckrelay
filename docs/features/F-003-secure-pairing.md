# F-003 — Secure QR pairing and revocation

- Release: V1.0
- Status: implemented
- Depends on: [F-001](F-001-desktop-host.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Pair a single controller locally without accounts, cloud services or unsafe certificate handling.

## User flow and requirements
- Companion generates one-time 120-second QR secret and displays HTTPS base URL, host name, certificate SHA-256 fingerprint and expiry.
- Flutter validates QR and pins exact host certificate for HTTPS and WSS; exchanges secret for opaque token and stores it securely.
- Host can revoke/Stop; phone clears token on rejection and re-pairs explicitly.

## Modules and responsibilities
- `mobile_app/lib/features/connection/{domain,data,presentation}`
- `mobile_app/lib/core/security and core/network`
- `desktop_companion/src/DeckRelay.Server/Security`

## Contract and state
- POST /api/v1/pair and Authorization: Bearer token; single-use secret, hashed bearer token, expiry, rate limiting.
- Pin both HTTP and WS; reject unexpected host redirects. Production never accepts plaintext or trust-all TLS.

## Failure handling and privacy
- Expired/reused/malformed codes, mismatch, 409 controller already paired and unauthorized cases show explicit retry/re-pair.
- No tokens in URLs, logs or persistent QR; mock plaintext limited to opt-in synthetic local testing.

## Acceptance and test plan
Results record actual runs only; anything not executed stays **Not run**.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-003-01 | unit | QR parser rejects malformed, expired, wrong scheme/host and certificate mismatch. | Passed |
| TC-F-003-02 | integration | Unauthorized REST/image/notes/WS calls fail; expiry/reuse/revoke invalidates sockets. | Passed |
| TC-F-003-03 | manual | Real Android securely pairs on trusted LAN; wrong pin fails closed. | Not run |

## Implementation and test evidence
- Implementation paths / PR: `desktop_companion/src/DeckRelay.Server/Security`, `mobile_app/lib/core/{security,network}`, `mobile_app/lib/features/connection`; PR [#3](https://github.com/SamNijin/deckrelay/pull/3), [#5](https://github.com/SamNijin/deckrelay/pull/5), [#6](https://github.com/SamNijin/deckrelay/pull/6).
- Actual test command, date, environment, result and evidence: 2026-12-26, Ubuntu. .NET SDK 10.0.405 `PairingTests` over loopback TLS; Flutter 3.44.6 `test/core/security_test.dart`, `test/features/connection_qr_decoder_test.dart` and `test/app/app_test.dart`; `test/e2e/host_e2e_test.dart` (wrong fingerprint, revocation) against the real .NET host: passed. TC-F-003-03 needs a real phone on a LAN.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.
