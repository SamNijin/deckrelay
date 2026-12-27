# Architecture decision records

ADRs explain significant technical decisions and alternatives. ADR-0001 to ADR-0003 came with the specification; later ones were made during implementation. An ADR is not proof that something works.

| ADR | Decision | State |
|---|---|---|
| [ADR-0001](ADR-0001-monorepo.md) | One monorepo, two applications, short-lived branches | Accepted design |
| [ADR-0002](ADR-0002-adapter-boundary.md) | Authoritative adapter, modular dependency direction | Accepted design |
| [ADR-0003](ADR-0003-local-security.md) | Local-only pinned HTTPS/WSS, notes privacy | Accepted design |
| [ADR-0004](ADR-0004-ephemeral-host-credentials.md) | Certificates and previews live only in memory | Accepted |
| [ADR-0005](ADR-0005-portable-dev-host.md) | Portable development host over the real server | Accepted |
| [ADR-0006](ADR-0006-late-bound-powerpoint.md) | Late-bound PowerPoint automation | Accepted; real PowerPoint unverified |
| [ADR-0007](ADR-0007-mobile-transport.md) | Pinned dart:io transport and memory-only content | Accepted |
| [ADR-0008](ADR-0008-on-device-qr-scanning.md) | QR scanning without Google ML Kit | Accepted; physical camera unverified |
| [ADR-0009](ADR-0009-permanent-develop-branch.md) | Permanent develop branch, owner-approved main | Accepted |
| [ADR-0010](ADR-0010-blackout-commands.md) | Blackout as explicit, confirmed commands | Accepted; real PowerPoint unverified |
| [ADR-0011](ADR-0011-roles-and-control.md) | Host-enforced device roles and transfer of control | Accepted; physical phones unverified |
| [ADR-0012](ADR-0012-shared-timer.md) | One host-side timer shared by all devices | Accepted; physical phones unverified |
| [ADR-0013](ADR-0013-pointer-overlay.md) | Laser pointer in an overlay window | Accepted for testing; off by default with PowerPoint |
| [ADR-0014](ADR-0014-drawing.md) | Drawings as commands, shown in the overlay window | Accepted for testing; off by default with PowerPoint |
| [ADR-0015](ADR-0015-preview-preparation.md) | Slide images prepared in advance, photos as JPEG | Accepted for testing |

Use [ADR template](../../templates/ADR_TEMPLATE.md) for any change to contract, platform, security, roles, architecture or dependencies. Do not rewrite an obsolete accepted ADR silently; supersede it with rationale and migration.
