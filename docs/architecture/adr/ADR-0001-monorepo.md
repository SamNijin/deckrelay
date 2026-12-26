# ADR-0001 — One monorepo, two apps

- Status: accepted design (handoff, not runtime evidence). The branching part is superseded by [ADR-0009](ADR-0009-permanent-develop-branch.md).
- Context: Flutter and Windows companion must share API semantics, issues, release process and contributor docs while keeping independent builds.
- Options: separate repositories, monorepo with intertwined builds, monorepo with independent project folders.
- Decision: one public Git root; mobile_app/ and desktop_companion/ are independently built. Shared docs/protocol/CI/root scripts. Protected main, short-lived issue branches and coordinated release tags.
- Tradeoffs: shared review/contract changes simpler; CI needs appropriate per-service jobs and version discipline. No nested repos or required third service.
- Validation: root documentation checker, both independent builds, combined Windows build and GitHub protection setup. See [branching policy](../../development/BRANCHING_STRATEGY.md).
