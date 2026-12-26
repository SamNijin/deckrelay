# Contributing to DeckRelay

Thank you for helping build a local-first open-source presentation remote. Setup and test commands are in the [mobile](mobile_app/README.md) and [desktop](desktop_companion/README.md) READMEs. See also [technical specification](docs/technical-spec.md), [roadmap](ROADMAP.md), [branching strategy](docs/development/BRANCHING_STRATEGY.md), [modular architecture](docs/architecture/MODULAR_ARCHITECTURE.md) and [documentation workflow](docs/development/DOCUMENTATION_WORKFLOW.md).

## Repository and development

1. Fork/clone the one repository, make a short-lived issue-linked branch from `develop`, keep both apps inside their existing folders; do not create a nested Git repository.
2. Read the two service READMEs and protocol contract. Set up compatible Flutter/Android and .NET Windows SDKs. For real PowerPoint integration, use an interactive Windows PC with installed desktop PowerPoint; use the documented synthetic mock for automated development without Office.
3. Start from an issue and [feature doc](docs/features/README.md) or [bug record](docs/bugs/README.md). Keep changes focused. Update docs/registry/test evidence alongside code. Use stable IDs and add ADR when needed. Include type-safe models, formatted code, tests for failure paths, accessibility and clear docs. New engine adapters must implement IPresentationAdapter capabilities and pass shared contract tests. Do not prematurely implement roadmap features.
4. Run python3 scripts/check-docs.py, relevant Flutter analyze/test and .NET build/test, plus root scripts/build-all.ps1 on Windows if you have it. If you change the protocol, run the end-to-end tests too. Document real hardware checks separately from mock tests.
5. Open a pull request into `develop` (GitHub suggests `main`, so change the base) with what changed, why, test commands/results, compatibility and security/privacy impact. Include screenshots only with synthetic presentation content. Note any tests you could not run.

## Community and provenance

Good first issues: documentation, accessibility labels, test fixtures, localization, theme and layout improvements. No secret keys, tokens, private slides/notes, production screenshots, unlicensed code or binaries. Document exact upstream versions/licenses and attribution in THIRD_PARTY_NOTICES.md before reuse; release licensing is reviewed by maintainer. Follow [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md). For vulnerabilities, see [SECURITY.md](SECURITY.md), not public issues.

All PRs are reviewed for license compatibility, architecture, test evidence, and the approved release scope. Contributors should not add mandatory telemetry, accounts, paid services, public listeners or unsafe certificate bypass.
