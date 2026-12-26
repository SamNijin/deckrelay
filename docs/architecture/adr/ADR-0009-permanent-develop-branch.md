# ADR-0009 — Permanent develop branch

- Status: accepted by the project owner
- Date: 2026-12-26
- Links: supersedes the trunk-based part of [ADR-0001](ADR-0001-monorepo.md) and of [specification](../../technical-spec.md) section 17

## Context
The original policy merged every task branch straight into `main`, with squash merges and no `develop` branch. For V1.0 the owner chose to collect the work on `develop` and to approve what reaches `main` in one step.

## Options
1. Keep trunk-based development. There are fewer branches, but every task needs the owner's decision about `main`.
2. Keep `develop` permanently. Task branches merge there, and the owner merges `develop` into `main`.

## Decision
Option 2.

- `develop` is the staging branch: test packages are built from it and tried before anything reaches `main`.
- Task branches start from `develop` and merge into it through a pull request.
- `main` changes only through a pull request from `develop`, or from a hotfix branch. The owner merges it.
- Pull requests use merge commits, so individual commits stay visible and stacked branches need no rebasing.
- Branches are kept after merging. Only the owner decides to delete one.

## Consequences
- `main` contains only work that the owner approved.
- `develop` can be ahead of `main`, so hotfixes must also be merged back into `develop`.
- The number of branches grows until the owner cleans them up.
- The PDF specification still describes the old policy. This ADR and the [branching strategy](../../development/BRANCHING_STRATEGY.md) take precedence.

## Validation
Pull requests #1 to #8 used this flow, and all required checks ran on them.
