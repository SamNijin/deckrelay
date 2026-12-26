# CI workflows

The docs-check.yml workflow is included: read-only PR/main push checks, pinned checkout v7.0.1 ([release](https://github.com/actions/checkout/releases/tag/v7.0.1)), python3 scripts/check-docs.py. It has not been run by GitHub because this is a local handoff. Run the same checker locally. After publishing, verify CI and configure main protection using the actual deckrelay-docs check.

Generate real application workflows after creating actual projects and selecting/pinning compatible SDKs/actions. Do not create fake workflows that silently skip all tests.

- On PR/push: unique deckrelay-flutter and deckrelay-windows-mock jobs for formatting/analyze/tests/appropriate builds, validate v1 fixtures with both languages; .NET tests use mock on Windows.
- All workflows located here at one Git root. Explicit working directories: mobile_app and desktop_companion; no nested repos.
- Least-privilege permissions, no secrets on untrusted PRs, pin trusted action SHAs and update with reviewed dependency changes. Real COM and cross-device Android remain manual release gates.
- On approved tag/release: APK + Windows package, checksums, actual signing status and tested platforms. Only publish with owner approval.

See [branching](../../docs/development/BRANCHING_STRATEGY.md) and [release checklist](../../docs/development/TESTING_AND_RELEASE.md).
