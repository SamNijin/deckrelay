# ADR-0005 — Portable development host

- Status: accepted
- Date: 2026-12-26
- Links: F-012, F-011; extends [ADR-0002](ADR-0002-adapter-boundary.md)

## Context
The WPF companion runs only on Windows. Contributors and CI need the real server, with synthetic slides, on any system, and mobile tests need a host they can control.

## Options
1. Only a `--mock` switch in the WPF application.
2. A fake server written in Dart for the mobile tests.
3. A small console program that composes the real server with the synthetic adapter.

## Decision
Add `desktop_companion/src/DeckRelay.DevHost`, a console composition root over `DeckRelay.Server` and `DeckRelay.Mock`. It is a development tool inside the existing desktop application folder, not a third service, and it is not part of a release. The WPF application keeps its own `--mock` switch.

## Consequences
- Mobile tests run against the same server code that ships.
- A phone can be tested over a real LAN without Windows, with synthetic content only.
- Loopback and plaintext are accepted only with a synthetic adapter; `CompanionHost` enforces this for every composition root.

## Validation
`HostLifecycleTests` covers the bind rules. The cross-application tests use this host.
