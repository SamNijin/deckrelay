# F-030 — Optional voice navigation

- Release: V2.0
- Status: deferred
- Depends on: [F-006](F-006-slide-navigation.md), [F-013](F-013-accessibility.md), [F-017](F-017-multi-device-roles.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Explore accessible voice commands for explicit presenter navigation without mandatory cloud speech services.

## User flow and requirements
- Opt in to microphone and listening state, use limited commands with confirmation or confidence policy.
- Show command feedback, permit quick stop and non-voice alternatives.

## Modules and responsibilities
- `mobile_app/lib/features/voice`
- `mobile_app/lib/core/permissions`
- `mobile_app/lib/features/presentation/application`

## Contract and state
- Reuse confirmed navigation commands; future local speech/permission ADR before implementation; no voice-specific host control bypass.

## Failure handling and privacy
- Never listen in background without consent, store recordings by default or send audio to cloud silently.
- Accidental/ambiguous recognition must not navigate.

## Acceptance and test plan
Every check starts as **not run**; implement tests and link actual evidence before changing status.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-030-01 | unit | Uncertain phrase produces no command; revoked permission stops listening. | Not run |
| TC-F-030-02 | integration | Recognized command uses same pending/revision/role gates. | Not run |
| TC-F-030-03 | manual | Microphone opt-in, accessibility, noise and recognition tests. | Not run |

## Implementation and test evidence
- Implementation paths / PR: pending.
- Actual test command, date, environment, result and evidence: not run.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.

## Release gate
This is a roadmap proposal, not an instruction to implement it in V1.0. Obtain owner approval for the milestone, validate platform feasibility/security, add ADR and protocol tests if needed, then promote to planned.
