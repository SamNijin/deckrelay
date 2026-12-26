# ADR-0002 — Authoritative adapter and modular boundaries

- Status: accepted design (handoff, not runtime evidence).
- Context: PowerPoint must be the source of truth and future engines may differ; real Office is unavailable in ordinary CI.
- Options: keyboard injection; direct COM from endpoints; adapter interface and single coordinator.
- Decision: Core defines IPresentationAdapter/capabilities; PowerPoint COM adapter executes on STA and fake uses synthetic content. Coordinator serializes commands and emits confirmed snapshots. Server maps DTOs; WPF composition root. Flutter features share one session reducer and narrow ports.
- Tradeoffs: more explicit contracts and mapping; real platform tests still required. Avoid direct endpoint COM or duplicate mobile state.
- Validation: dependency direction, adapter contract tests, snapshot/revision and hidden slide tests, real PowerPoint/Android checks. See [modular architecture](../MODULAR_ARCHITECTURE.md).
