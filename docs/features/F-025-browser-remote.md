# F-025 — Optional browser remote

- Release: V1.2
- Status: deferred
- Depends on: [F-003](F-003-secure-pairing.md), [F-004](F-004-state-sync.md), [F-017](F-017-multi-device-roles.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Offer an installation-free optional browser client served by the existing companion, without adding another required service.

## User flow and requirements
- Desktop explicitly enables browser access; pair trusted browser with supported security model.
- Show confirmed presentation and allowed controls; match platform capability.

## Modules and responsibilities
- `desktop_companion/src/DeckRelay.Server/BrowserAssets`
- `desktop_companion/src/DeckRelay.Server/Security`

## Contract and state
- Future browser-compatible authentication and TLS trust/host validation; ADR and security review before adding routes.
- Keep two top-level apps; browser assets belong to desktop companion.

## Failure handling and privacy
- No session tokens in URLs, no public tunnels, no CORS/CSRF bypass; validate Origin/session and viewer permissions.
- Do not assume mobile certificate-pinning strategy transfers directly to browsers.

## Acceptance and test plan
Every check starts as **not run**; implement tests and link actual evidence before changing status.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-025-01 | contract | Browser auth, CSRF/origin and unauthorized requests. | Not run |
| TC-F-025-02 | integration | State and role-based control match mobile on supported browser. | Not run |
| TC-F-025-03 | manual | Trusted LAN browser pairing, privacy threat review before release. | Not run |

## Implementation and test evidence
- Implementation paths / PR: pending.
- Actual test command, date, environment, result and evidence: not run.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.

## Release gate
This is a roadmap proposal, not an instruction to implement it in V1.0. Obtain owner approval for the milestone, validate platform feasibility/security, add ADR and protocol tests if needed, then promote to planned.
