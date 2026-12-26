# Security policy

## Status and supported releases

No public release exists yet. The first release will be V1.1.0. It is implemented but has not passed real-device acceptance. Maintainers must populate supported versions and security patch policy after it is released.

## Reporting vulnerabilities

When the public repository is created, enable GitHub private vulnerability reporting and add a verified maintainer contact here. Report vulnerabilities privately rather than opening a public issue with exploit details, credentials, private slides or personal information. Include affected version, environment, reproduction steps using synthetic data, impact and suggested mitigation if available.

Do not disclose or exploit another user's live presentation. Coordinate disclosure with maintainers; do not promise a response time until a responsible maintainer has agreed to it.

## Security design

- Local network only; user-started private listener, no public port forwarding, no telemetry or accounts.
- Single-use expiring QR pairing secret, exact host certificate pinning for HTTPS and WSS, authenticated API/images/notes; revoke/expiry, rate limits and payload validation.
- PowerPoint session and deck revisions, idempotent command IDs, one presenter at a time with roles checked by the host on every request, no arbitrary commands/paths, no silent retry.
- Explicit per-session notes opt-in, memory-only notes, no content in logs, bounded preview cache and purge.
- Mock uses synthetic content and opt-in isolated local development; production never permits trust-all TLS or plaintext.
- CI uses least-privilege tokens and does not expose signing secrets to untrusted PRs. Third-party dependencies and license provenance must be reviewed.

Before release, test authorization, stale sessions, certificate mismatch, revoke, privacy, malformed input and denial-of-service limits using a fake adapter and actual Windows/Android acceptance criteria. Browser clients require separate security review.
