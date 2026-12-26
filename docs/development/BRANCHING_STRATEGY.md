# Branching and release strategy

**Decision:** two permanent branches in one public monorepo ([ADR-0009](../architecture/adr/ADR-0009-permanent-develop-branch.md)). Task branches merge into `develop`. `develop` merges into `main` through a pull request that the owner approves and merges.

This is the policy, not a claim that branch protection is already configured. There is one root .git directory, with no nested repositories, submodules or service-specific main branches. Task branches stay short: finish and merge one before it drifts from `develop`.

## Branch naming

| Branch | When | Base | Merge target |
|---|---|---|---|
| main | Permanent and protected; only work the owner approved | Initial public import | Release tags |
| develop | Permanent staging branch; collects reviewed work for testing before main | main | main, merged by the owner |
| feat/F-003-qr-pairing | One approved feature or small vertical slice | develop | develop |
| fix/BUG-0001-late-notes | A triaged public defect | develop | develop |
| docs/F-008-notes-clarity | Docs-only change | develop | develop |
| refactor/F-004-state-reducer | Internal improvement, no new behavior | develop | develop |
| chore/dependency-refresh | Maintenance and dependency updates | develop | develop |
| release/1.0 | Optional short-lived stabilization/maintenance branch only if main moves ahead | approved commit or published tag | main and develop by forward-port; tag patch there if needed |
| hotfix/BUG-0002-token-revoke | Urgent fix for a supported released line | main, applicable release branch or published tag | maintenance line or main, then forward-port to develop |

Examples are illustrative identifiers, not actual bugs or branches. External contributors fork the same repo and open PRs into upstream; maintainers manage the one canonical public repo. Use issue number for docs/chore work when no feature or bug ID applies. Never encode personal data, credentials, or private project information in names.

## Workflow (every feature or fix)

1. Open or claim a GitHub issue, link the feature doc or bug record. Confirm approved milestone, acceptance criteria and scope.
2. Ensure clean worktree and update develop. Branch from current develop. Keep one concern per branch; split large features into reviewable vertical slices that keep develop usable behind disabled capabilities.
3. Read feature/module contract before coding. Write regression/acceptance tests first where practical, implement, update docs/test evidence and changelog in the same branch.
4. Commit focused changes with useful messages; run docs validation and applicable app checks locally. Push branch to fork/remote; open draft PR early if useful.
5. PR links issue, feature ID or bug ID, affected modules/protocol, test output, screenshots with synthetic content, limitations, docs and any ADR. Obtain reviewer sign-off and passing required checks; resolve comments.
6. Merge into develop with a merge commit when approved and all checks pass. Do not squash. Keep the branch; only the owner decides to delete branches. Keep durable bug resolution and feature status in versioned docs. GitHub closes linked issues only when the change reaches main.
7. Test develop as staging: run the **Build apps** workflow on the develop branch and try the packages on real devices. When develop is ready, open a pull request from develop to main that lists its content, test evidence and unverified checks. The owner merges it with a merge commit. Contributors and coding agents never merge into main.

### Example commands (maintainer)

```bash
git switch develop
git pull --ff-only
git switch -c feat/F-003-qr-pairing
# implement feature, tests and docs
python3 scripts/check-docs.py
git add mobile_app desktop_companion docs protocol
git commit -m "feat(pairing): validate host certificate pin (F-003)"
git push -u origin feat/F-003-qr-pairing
# Open a pull request into develop on GitHub; merge only after required gates.
```

Avoid staging unrelated files; inspect git diff --staged. Fork contributors sync from upstream develop. Never force-push main, develop or a release branch; if your own feature branch is rebased, use force-with-lease only when coordinated and not shared. Prefer a normal merge from develop on shared branches. No direct pushes to main or develop other than explicitly approved initial repository import.

## Commit convention

Use Conventional Commit-style messages: feat(scope): ..., fix(scope): ..., docs(scope): ..., refactor(scope): ..., test(scope): ..., chore(scope): ..., ci(scope): .... Include feature/bug ID when relevant and issue link in PR. Examples:

- feat(previews): cache by deck revision (F-005)
- fix(notes): discard late responses after sharing disabled (BUG-0001)
- docs(workflow): clarify mobile test procedure

For a breaking API change, mark BREAKING CHANGE in the PR/commit and record an ADR, contract migration and release version. Do not change the protocol just to match implementation drift.

## GitHub protection for main and develop (maintainer setup before public launch)

GitHub offers new pull requests against the default branch, `main`, so select `develop` as the base for task branches. Turn off automatic deletion of head branches.

Configure branch rules/ruleset for main and develop: PR required; no force push/deletion; required passing unique status checks (deckrelay-docs, deckrelay-flutter, deckrelay-end-to-end and deckrelay-windows-mock); resolve conversations; require one independent approving review when there is a review team. Solo bootstrap: state in README that independent review is unavailable, use PR + required CI, no fabricated approval; enable independent approval once a reviewer exists. Keep bypass restricted to documented emergency maintainer policy; use private security reports for vulnerabilities and least privilege for CI. Require code-owner/maintainer review of security, protocol and adapter changes once reviewer identities are established.

## Releases and hotfixes

- Version app releases with SemVer tags (v1.0.0, v1.0.1, etc.) on verified commits. Both app builds derive release version from the same tag; protocol version stays independent.
- Release gate for V1.1.0, the first release (V1.0 and V1.1 together): documentation, tests and actual Windows/Android evidence; license review; APK + Windows package, checksums, signing status, changelog and tested-platform matrix. Maintainer explicitly approves release; tag and publish only then.
- Default: release from protected main. A temporary release/1.0 branch is allowed when stabilization or patching a supported tag is necessary while main moves forward.
- Hotfix: privately coordinate security-sensitive issues; create hotfix branch from affected supported line, reproduce, add regression test and bug record or sanitized advisory, PR and test, tag patch after approval. Forward-port the fix to develop, and to main if it was not made there (or reconcile), and update release notes so it is not lost. Never rewrite/reuse released tags.
- Revert an unsafe merge via reviewed revert PR, document affected version and remediation; do not delete history.

References: [GitHub protected branches](https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-protected-branches/about-protected-branches). Validate exact repository plan/settings when creating the public repo.
