# EXAMPLE ONLY — Hypothetical late speaker-notes response

This is illustrative documentation, not an actual reproduced defect, allocated bug ID or implemented fix. Do not add it to the bug sample registry, claim it was observed or mark tests as passed.

- Status: hypothetical
- Feature: [F-008 speaker notes](../../features/F-008-speaker-notes.md)
- Severity: could be high if private notes appear after revocation; classification requires actual triage.
- GitHub issue/PR/version: none; no runtime implementation exists.

## Symptoms and expected behavior
If a notes response arrives after the desktop disabled sharing, stale notes might appear. Expected: note memory clears immediately and obsolete responses are discarded.

## Reproduction (proposed test, not run)
1. With synthetic mock session, enable note sharing and request slide notes with artificial delay.
2. Disable sharing before response is released.
3. Deliver pending response. Assert no note content in UI or memory.

## Root cause (hypothesis, not confirmed)
A repository completion could update state without checking session, deck revision and current sharing epoch.

## Workaround (proposed)
Disable sharing and disconnect; do not rely on this as verified remediation.

## Solution (proposed, not implemented)
Cancel pending requests and check session/slide/deck revision and sharing epoch on delivery; clear notes on disable and revoke. Implement in notes application controller and test fake delay. Do not change unrelated networking or UI.

## Regression and verification
Proposed TC-F-008-01 plus API no-store and revocation checks. Actual command: not run. Evidence: none. Do not mark fixed until real reproduction and regression verified.

## Resolution and release
No actual issue, PR, commit or release. When a real defect is confirmed, allocate a BUG-NNNN record and replace hypotheses with evidence, linking the actual fix.
