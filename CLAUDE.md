# Claude Code / Opus instructions

## Mission

Implement DeckRelay V1.0 as a public, local-first, open-source PowerPoint controller. Read root README.md, the complete docs/DeckRelay_Technical_and_Engineering_Specification_v3.pdf (or docs/technical-spec.md), ROADMAP.md, CONTRIBUTING.md, SECURITY.md, THIRD_PARTY_NOTICES.md and protocol/v1-examples.json before editing code. Also read docs/README.md, all V1.0 feature docs from docs/features/README.md and registry.json, docs/architecture/MODULAR_ARCHITECTURE.md, docs/development/BRANCHING_STRATEGY.md, DOCUMENTATION_WORKFLOW.md and TESTING_AND_RELEASE.md in that same development folder, and docs/bugs/README.md. The specification and protocol fixtures are normative; if they conflict, document and resolve before writing dependent code.

## Repo rules

- One monorepo at this root, exactly two application directories: mobile_app/ (Flutter) and desktop_companion/ (C#/.NET WPF, core and host). Never create nested Git repositories, submodules, a second repository or a third service. Keep GitHub issues, CI, license, protocol and release artifacts centrally managed.
- Initialize/build/test each project in its own folder. The root scripts/build-all.ps1 must orchestrate both after implementation; verify and improve with real SDKs/project paths. Keep existing documentation.
- Place future adapters in desktop_companion; optional browser assets are not a separate third service. Prefer small, testable modules, lock dependency versions, keep build output and credentials out of Git.
- This scaffold has no runnable app code. Create implementation; do not merely create another plan or claim fake test results.

## Documentation, Git and modular code mandate

- Work on one short-lived issue/feature branch (feat/F-NNN-slug, fix/BUG-NNNN-slug, docs/... or chore/...) from develop and merge it into develop by PR with a merge commit; only the owner merges develop into main. Never push directly to main, develop or a release branch, and never delete branches unless the owner asks. Use focus-scoped conventional-style commits and PR review/checks. If workspace has no GitHub repository, create no public repo or push without owner approval; still prepare local branches and honest evidence when permitted.
- Every product feature must have its F-NNN spec and test IDs before coding, linked issue, actual module paths, behavior and contract, failure/privacy and acceptance. Keep feature document, registry/index, implementation and tests updated together. Mark planned/in_progress/implemented/verified/released only from actual evidence. Deferred remain deferred.
- Accepted public defect: assign BUG-NNNN, link issue/affected feature, reproduce, record verified root cause, workaround, solution and files, regression test and actual verification evidence, merged PR and fixed/release version. Update bug registry/index and feature doc. Report vulnerabilities privately, never leak confidential data. Do not count illustrative examples as real bugs.
- Enforce Flutter domain/data/application/presentation feature modules with shared session providers and injected ports; .NET Core independent of COM/WPF/ASP.NET, separate adapter/server/UI composition, mock and tests. No business logic in widgets/routes, no duplicate state or giant classes. New significant decisions require ADR; no breaking contract drift.
- Run python3 scripts/check-docs.py before PR and record outcome; docs CI exists in scaffold, application CI is implemented with app code. If code is blocked, update documentation honestly, preserve status and provide exact validation instructions.

## V1.0 implementation

Implement in the order specified in README/spec section 13: contract and capability models, genuine native PowerPoint COM adapter on Windows (STA/message loop), mock adapter, secure HTTPS/WSS host, Flutter UI and state, tests/integration, packaging and community documentation. The V1.0 app includes current/previous/upcoming static previews, Next/Previous/jump, physical-PC synchronization, notes opt-in, elapsed/countdown timer, presenter/clicker/teleprompter modes, secure pairing, reconnect and error handling. Use server-confirmed state, never optimistic navigation.

The owner authorized V1.1 (blackout, roles/multiple clients, operator mode, shared timer, laser, annotations) on 2026-12-26, before V1.0 acceptance. On the same day the owner decided to release V1.0 and V1.1 together as V1.1.0, only after the acceptance checks of both. Do not implement V1.2+ (iOS/browser, alternate engines, streaming/voice) until the owner authorizes it. Keep a capability-oriented IPresentationAdapter boundary now; avoid speculative platform code.

## Safety and test requirements

Use interactive COM, serialized calls, explicit slide IDs and eligible order; do not simulate keys or quit/modify Office. Never expose the server publicly, bypass TLS validation, log tokens/notes/slide data or persist notes; use explicit per-session sharing and clear notes on revoke/disable/disconnect. Mock development must be clearly labeled and use synthetic content. No fake green tests, vendor source, binaries or proprietary assets. Study reference repositories, but use original UI and respect exact upstream licensing with notices and provenance.

Run available Flutter and .NET lint/build/tests plus mock/fixture/integration tests. Real COM and Android LAN acceptance must be tested on supported hardware; if blocked, record what is unverified with exact run instructions. Retain included documentation workflow and configure application CI only after real project scaffolds exist; no "pass" claims for unavailable runners. Update both service READMEs, root README, roadmap/checklist, changelog and release status. Prepare APK/Windows artifact, checksums and actual signing status when possible.

Do not publish automatically. Resolve LICENSE copyright holder, verify third-party licensing, configure private vulnerability reporting and obtain maintainer release approval. Keep a single Git root. Deliver implemented code and verification evidence; don't broaden scope.
