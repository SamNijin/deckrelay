# Documentation-first engineering workflow

Every feature and accepted bug must have a durable, reviewable document in this same repository. The GitHub issue tracker is where people discuss and triage; versioned docs preserve contracts, decisions and verified solutions. No doc, no complete feature or closed-as-fixed bug.

## Documentation map

- [Technical specification](../technical-spec.md) — product and normative cross-service contract.
- [Feature index](../features/README.md) + [registry](../features/registry.json) — one doc per feature, stable F-NNN ID, owner modules, release and status.
- [Bug register](../bugs/README.md) + [registry](../bugs/registry.json) — one public, sanitized record per accepted defect with stable BUG-NNNN ID and solution evidence when fixed.
- [Troubleshooting](../troubleshooting.md) — anticipated symptoms/workarounds, explicitly not confirmed bugs.
- [Modular architecture](../architecture/MODULAR_ARCHITECTURE.md) + [ADRs](../architecture/adr/README.md) — boundaries and significant decisions.
- [Test/release plan](TESTING_AND_RELEASE.md), [branching](BRANCHING_STRATEGY.md), [changelog](../../CHANGELOG.md), [roadmap](../../ROADMAP.md).

## Feature lifecycle

1. **Proposal:** allocate next F-NNN ID, add spec via [feature template](../templates/FEATURE_TEMPLATE.md), update human index and JSON registry. Link GitHub issue, target release and prerequisites; capture why, behavior, owner modules, data/contract, failure modes and acceptance test IDs.
2. **Approval:** maintainers approve only within target release; deferred roadmap features stay deferred until authorized. Identify dependencies, capabilities and acceptance tests; approve ADR for cross-module/API/security changes.
3. **Implementation:** branch per strategy. Add code within correct service module, unit/contract/widget/integration tests with TC-F-NNN-NN identifiers or mapping, update docs and registry. Mark in_progress only when work begins.
4. **Verification:** run applicable tests and record actual command, environment/version, date, result, test path/CI URL or sanitized evidence. Mark implemented only when code exists; verified only after required automated and real-platform checks. Mark blocked checks explicitly. No placeholder "passed" or screenshots of a mock advertised as real PowerPoint.
5. **Release:** after maintained gates and approval, mark released in feature doc and registry with tag, update README/roadmap/changelog. Record known limitations and linked defects. Unimplemented features never appear as working functionality.

Allowed feature states: planned, deferred, in_progress, implemented, verified, released, retired. Keep doc + JSON registry + human index aligned. Retire rather than reuse an ID. Update behavior/contract changes and relevant test cases in the same PR; new feature doc required before code. Status is evidence, not optimism.

## Bug lifecycle and solution records

1. Receive GitHub report with expected vs actual behavior, environment, exact steps, privacy-safe evidence, affected feature ID. For security issues use private process in SECURITY.md; never commit sensitive exploit details to public docs.
2. Triage: classify severity, affected versions, assign owner, deduplicate, attempt reproduction using synthetic data. Create public bug record for each accepted non-sensitive issue—even if root cause unknown—and add it to registry/index with issue URL and status. A rejected/duplicate issue links to original; do not fabricate a fix.
3. Reproduce: record actual result and scope, minimal fixture, logs (redacted). Add failing regression or explicit blocked check; determine root cause from evidence. Update severity/status.
4. Fix: branch fix/BUG-NNNN-slug, implement smallest safe change in correct module, add regression test ID and update feature doc if behavior changes. Record technical solution, files/modules changed, alternatives/workaround, PR/commit, tested versions, and residual risks.
5. Verify: rerun reproduction and regression plus affected service checks; record actual command, date/environment/result/evidence. Mark fixed only after solution verified; record merged PR and target/fixed version. On release, note actual release tag. If unable to reproduce, label status/due follow-up; never write speculative cause as fact.

Use [bug template](../templates/BUG_TEMPLATE.md); [illustrative sample](../bugs/examples/example-late-notes.md) shows format only and is not a real bug. Public docs include sanitized user-facing symptoms, confirmed root cause and remediation; private notes/credentials/presentation contents do not belong in Git. For security incidents, create a sanitized advisory only after approved coordinated disclosure.

## Documentation checks and PR gates

Run from repository root:

```sh
python3 scripts/check-docs.py
```

The script checks Markdown relative file links, unique feature IDs, registry/doc status and release, per-feature test IDs, feature dependency references, bug record fields and verified-fix evidence placeholders, and one-repo scaffold constraints. It checks documentation structure, not actual code/runtime validity. The included docs-check workflow uses least-privilege PR/push and runs this script. Application CI must be configured after Flutter/.NET implementation.

For each PR:
- Feature or bug ID and updated docs/registry, relevant test evidence.
- If shared API changed: fixtures, typed models, version/migration and approved ADR.
- For user-visible change: README/feature guide/changelog and synthetic screenshots if useful.
- For security or license change: private security workflow/provenance review, no sensitive info.
- Maintainer reviews accuracy, code/module boundaries, evidence and release gate. No independent review claims until real reviewers exist.

If nothing user-facing changes, record why docs are unaffected in PR; update architecture/ADR for meaningful internal refactoring. Do not append generic filler; keep records actionable and searchable.
