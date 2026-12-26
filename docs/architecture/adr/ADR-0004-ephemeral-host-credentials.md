# ADR-0004 — Host credentials and previews live only in memory

- Status: accepted
- Date: 2026-12-26
- Links: F-001, F-003, F-005; refines [ADR-0003](ADR-0003-local-security.md)

## Context
The specification lets the companion create or load its TLS certificate, and requires every credential to be revoked when the host stops. It also asks for per-session temporary images with cleanup.

## Options
1. Persist the certificate, protected with DPAPI. The fingerprint stays stable across runs.
2. Create a certificate for each run.
3. Keep previews in a temporary directory, or in bounded memory.

## Decision
Create a new P-256 certificate on every Start and never store it. Stopping already forces a new pairing, so a stable fingerprint would save the user nothing and would leave a private key to protect. Keep previews in a 64 MiB least-recently-used memory store. An adapter may write a temporary export file but must delete it immediately after reading it.

## Consequences
- Restarting the connection always needs a new QR scan.
- No private key or slide image is left on disk after a crash, apart from one export in progress.
- On Windows the key passes through a user key container that is deleted with the certificate, because Windows TLS cannot use an in-memory key.

## Validation
`HostLifecycleTests` checks that restarting changes the fingerprint and that stopping revokes access. `ContentEndpointTests` and `ContentServiceTests` check eviction. The Windows key container behavior is first exercised by the `deckrelay-windows-mock` CI job.
