# Windows desktop companion

One application folder in the single DeckRelay monorepo. Initialize DeckRelay.sln and WPF/.NET supporting projects **inside this folder**, not the root. Do not create a nested Git repository.

Read the [root README](../README.md), [specification](../docs/technical-spec.md) sections 03–10, and [protocol fixtures](../protocol/v1-examples.json).

## V1.0 scope

- WPF user-started host, real PowerPoint COM adapter on STA, session coordinator, eligible-slide navigation, static preview export, external change sync, timer anchor and opt-in notes extraction.
- IPresentationAdapter capability interface with mock implementation; no Office types in core/server.
- Authenticated pinned HTTPS/WSS, QR certificate fingerprint and one-time secret, bearer token/revoke, REST, WebSocket messages and errors, deduplicate commands, bounded preview cache and per-session notes-sharing privacy.
- Core, Desktop, PowerPoint and Server projects; unit/contract/API integration tests with fake adapter.
- Verify real interactive COM on Windows with installed PowerPoint. No Office in CI; record actual hardware run separately.

Future adapters and advanced controls remain here, not in new top-level repos/services. Replace this README with verified solution paths, .NET versions, restore/build/test/run/packaging, mock usage, firewall/QR pairing, release artifact and real Windows test status. Root build script expects DeckRelay.sln. This handoff contains no generated .NET source yet.

## Engineering requirements

Use the [modular architecture](../docs/architecture/MODULAR_ARCHITECTURE.md), [feature register](../docs/features/README.md), [branching](../docs/development/BRANCHING_STRATEGY.md) and [documentation workflow](../docs/development/DOCUMENTATION_WORKFLOW.md). Tests map to TC-F-NNN-NN; update actual evidence in feature docs and log accepted public defects/verified solutions in [bug register](../docs/bugs/README.md). Run the root docs checker and service tests before PR.
