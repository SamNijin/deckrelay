# Bug register and verified solutions

**Status:** both accepted bugs are fixed and released in beta versions. The final version has not been released, and the acceptance checks on real hardware are not complete.

Use this durable index plus [registry.json](registry.json). For each accepted public issue, allocate a unique BUG-NNNN ID, document the report/reproduction and add a record in this folder using [bug template](../templates/BUG_TEMPLATE.md). Record root cause and verified solution on fixing it; link GitHub issue, feature, PR, regression tests and release version.

| Bug ID | Affected feature | Severity | Status | Record |
|---|---|---|---|---|
| BUG-0001 | F-002, F-001 | High | released | [PowerPoint disturbed while opening; silent failed start](BUG-0001-powerpoint-attach.md) |
| BUG-0002 | F-002 | High | released | [Slideshow shown as "PowerPoint is not running"](BUG-0002-slideshow-not-detected.md) |

Allowed states: reported, triaged, reproduced, in_progress, fixed, released, cannot_reproduce, duplicate, closed_not_planned. Fixed requires evidence of actual solution and verified regression, not just a workaround or hypothesis. Affected versions and GitHub issue/PR links must reflect actual data; future release tags remain pending until tagged. Update index/registry/feature docs/changelog in the same PR as fixes.

- See [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md) for full lifecycle and [branching strategy](../development/BRANCHING_STRATEGY.md) for fix/hotfix.
- [Illustrative example](examples/example-late-notes.md) shows a possible late-response race; it is NOT an actual detected or fixed defect and is not in the registry.
- [Troubleshooting guide](../troubleshooting.md) lists anticipated failure modes, not observed bugs.
- Security issues must be reported privately via [SECURITY.md](../../SECURITY.md). Do not publish exploit details, slide content or secrets in public bug records.

### Machine-readable registry fields

Each accepted non-sensitive issue object uses id, title, status, severity (critical/high/medium/low/triage_pending), featureIds (array of known feature IDs), issue (actual issue URL), path (relative BUG-NNNN-slug.md). For fixed/released records, include rootCause, solutionSummary, verificationEvidence (real report/command link or reference), mergedPR (real PR link), regressionTests (array of relevant IDs), fixedVersion once released. Add matching human index row. Never populate fixed fields with placeholders.
