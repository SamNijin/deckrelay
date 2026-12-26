# F-016 — Blackout and resume

- Release: V1.1
- Status: in_progress
- Depends on: [F-004](F-004-state-sync.md), [F-006](F-006-slide-navigation.md)
- Issue / PR: not assigned (create on GitHub before implementation)
- Source of truth: [technical specification](../technical-spec.md), [roadmap](../../ROADMAP.md), [documentation workflow](../development/DOCUMENTATION_WORKFLOW.md).

## Purpose
Hide the projected slide temporarily and restore it without navigating or ending the slideshow.

## User flow and requirements
- Use explicit Blackout and Resume controls; show confirmed host blackout state.
- Retain slide identity, notes and authorized previews while blacked out; slide changes from the phone are refused until the slide is shown again.

## Modules and responsibilities
- `mobile_app/lib/features/presentation`
- `desktop_companion/src/DeckRelay.Core/{Navigation,Session}`
- `desktop_companion/src/DeckRelay.PowerPoint`

## Contract and state
- Capability-gated, idempotent `blackout` and `resume` commands with revision and ack; no key injection. See [ADR-0010](../architecture/adr/ADR-0010-blackout-commands.md) and the [protocol](../../protocol/README.md).

## Failure handling and privacy
- Restore normal display on explicit command/appropriate lifecycle; report actual state on errors.
- No unapproved deck mutation or ambiguous toggle.

## Acceptance and test plan
Results record actual runs only; anything not executed stays **Not run**.

| Test ID | Level | Acceptance criterion | Result |
|---|---|---|---|
| TC-F-016-01 | unit | Idempotent repeated blackout/resume requests preserve slide identity. | Passed |
| TC-F-016-02 | integration | Viewer and stale command rejected. | Not run |
| TC-F-016-03 | manual | Real PowerPoint and projector blackout/resume verified. | Not run |

## Implementation and test evidence
- Implementation paths / PR: `desktop_companion/src/DeckRelay.Core/{Adapters,Navigation,Session}`, `desktop_companion/src/DeckRelay.PowerPoint`, `mobile_app/lib/features/{session,presentation}`; PR pending.
- Actual test command, date, environment, result and evidence: 2026-12-26, Ubuntu. .NET SDK 10.0.405 `BlackoutTests`, adapter contract tests, `SessionSocketTests`; Flutter 3.44.6 `test/app/app_test.dart`, `session_domain_test.dart` and the end-to-end test: passed with synthetic slides. TC-F-016-02 is partly covered: stale commands are refused, viewers do not exist yet. The PowerPoint call has not been run.
- Known defects: none recorded; see [bug register](../bugs/README.md). This is not a claim that the feature has no bugs.
- Update this file and the feature register in the same PR as code and tests.

## Release gate
The owner approved V1.1 on 2026-12-26. TC-F-016-03 must pass on real PowerPoint before release. Viewer rejection in TC-F-016-02 needs roles from [F-017](F-017-multi-device-roles.md); stale rejection already passes.
