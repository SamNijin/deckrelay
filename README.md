# DeckRelay

**Open-source, local-first presentation controller** for Microsoft PowerPoint, built with Flutter and a Windows C#/.NET companion.

> Project status: implementation handoff, not a released product. The folders below are intentionally clean application scaffolds. The coding agent must implement and test the code. Document revision 3.0 defines the V1.0 target.

## Start here (Claude Code / Opus)

Read the full [technical specification PDF](docs/DeckRelay_Technical_and_Engineering_Specification_v3.pdf) before writing code. The same normative specification is available in [machine-readable Markdown](docs/technical-spec.md). Read [CLAUDE.md](CLAUDE.md), the [roadmap](ROADMAP.md), and [protocol fixtures](protocol/v1-examples.json). Read the [documentation hub](docs/README.md), [feature index](docs/features/README.md), [branching policy](docs/development/BRANCHING_STRATEGY.md), [modular architecture](docs/architecture/MODULAR_ARCHITECTURE.md), [bug register](docs/bugs/README.md), and [documentation workflow](docs/development/DOCUMENTATION_WORKFLOW.md). Do not rely on this summary alone.

**Your task: implement BOTH applications end to end in this single public monorepo, following the V1.0 specification.** Do not stop after planning. Do not implement V1.1+ until V1.0 passes its acceptance gates and the owner explicitly requests the next milestone.

## One repository, two application directories

```text
deckrelay/                  # ONE public Git repository root
├── README.md
├── CLAUDE.md
├── LICENSE
├── ROADMAP.md
├── CONTRIBUTING.md
├── CODE_OF_CONDUCT.md
├── SECURITY.md
├── CHANGELOG.md
├── THIRD_PARTY_NOTICES.md
├── .gitignore
├── .github/
│   ├── ISSUE_TEMPLATE/
│   ├── PULL_REQUEST_TEMPLATE.md
│   └── workflows/
├── docs/
│   ├── DeckRelay_Technical_and_Engineering_Specification_v3.pdf
│   ├── README.md
│   ├── technical-spec.md
│   ├── features/            # 30 feature specs + registry
│   ├── bugs/                # accepted bug reports + verified fixes
│   ├── architecture/        # module boundaries and ADRs
│   ├── development/         # workflow, branch, tests/release
│   └── templates/           # feature, bug and decision templates
├── protocol/
│   └── v1-examples.json
├── scripts/
│   ├── build-all.ps1
│   ├── check-docs.py
│   └── README.md
├── assets/
│   └── README.md
├── mobile_app/                # Flutter Android (future iOS/tablet)
│   └── README.md
└── desktop_companion/         # Windows WPF/C#/.NET + API host
    └── README.md
```

- Repository name working choice: deckrelay (availability and trademark not yet verified). Only the root is a Git repository. Initialize Git at root if needed; never run git init in either application directory, create submodules, nested repos or separate public repos.
- Each application has its own dependency configuration, tests, outputs and per-service README. Shared protocol, license, issues, versioning, release notes and CI live at the root.
- Both services must be independently buildable and have one root build entry point that runs both on Windows. Build outputs stay in their respective folders and are ignored by Git.
- Future adapters remain within desktop_companion. Optional browser client assets stay in that project; no third mandatory service.
- The ZIP is a handoff and contains no Git history, SDKs, external project source, or prebuilt apps. The scaffolds are initialized by the agent, not faked with nonworking source.

## Product and release scope

| Release | Target |
|---|---|
| V1.0 | Windows + Android; live PowerPoint attach; current/previous/next static previews; Next/Previous/direct jump; secure QR pairing; state synchronization; speaker notes with opt-in; elapsed time/countdown; presenter, clicker and teleprompter modes; reconnect and cache; mock adapter; community and release readiness |
| V1.1 | Blackout/resume, laser pointer and annotations; multiple clients; presenter/viewer roles; operator controls; shared timing |
| V1.2 | Custom layouts and gestures; optional device controls; iOS/tablet; optional browser remote |
| V2.0 | Capability-based LibreOffice, Keynote and Google Slides adapters; Linux/macOS as feasible; experimental live preview/voice control only after feasibility and privacy review |

See [ROADMAP.md](ROADMAP.md) and the PDF for acceptance criteria. V1.0 is the only implementation scope now. The vision is local-only, privacy-first, no ads, mandatory accounts, paid backend or tracking. Static previews do not reproduce live animation/video.

## System architecture

```text
Flutter mobile_app
    ⇅   pinned HTTPS + WSS over trusted LAN/hotspot
Windows desktop_companion (WPF + ASP.NET Core)
    ⇅   IPresentationAdapter / serialized STA COM
Microsoft PowerPoint (authoritative slideshow)
```

The desktop app provides a mock adapter for development without Office; mock state must never masquerade as a real presentation. Native COM and cross-device validation require Windows with installed PowerPoint and a real Android device.

## Engineering workflow (required for all contributors and coding agents)

- Before coding: open/claim an issue, read the relevant F-NNN feature doc, approve scope and tests, create a short-lived branch from protected main (e.g., feat/F-003-qr-pairing). No permanent develop branch or nested Git.
- While coding: keep feature domain/data/application/presentation boundaries in Flutter; keep Core independent and COM/WPF/server in separate .NET projects. See [modular architecture](docs/architecture/MODULAR_ARCHITECTURE.md). Use ADRs for contract or architectural changes.
- Every feature and fix updates the corresponding docs, registry/index, test evidence and changelog in the same PR. Use test IDs TC-F-NNN-NN and document actual result, environment and PR. A bug must have accepted issue, BUG-NNNN document, reproduce, confirmed cause, verified solution, regression and fix/release evidence; private vulnerabilities stay private.
- Run python3 scripts/check-docs.py before opening PR; docs-check CI is included. Actual Flutter/Windows code CI is configured after app creation. Require PR review and passing check(s); squash merge, delete feature branch. Tag verified releases only with maintainer approval.
- All 30 feature docs and 90 target acceptance tests are initially planned/deferred/not run. The bug index is intentionally empty because no runtime defects have been observed.

## Implementation order

1. Inspect toolchains and environment. Read full spec/roadmap and V1.0 feature docs. Create feature-linked issues/branches following branching policy; do not push directly to main. Initialize Flutter Android INSIDE mobile_app and the WPF solution INSIDE desktop_companion; keep existing documentation. Set pinned compatible SDK/dependency versions and test projects.
2. Implement protocol v1 models, capabilities, session/revision state, timer and notes policy in both languages. Add schema/fixture tests. Document any mismatch before resolving it.
3. Implement PowerPoint COM adapter on an STA/message loop, attach active show, stable eligible slide IDs, current state, explicit navigation, export, external events/polling, notes extraction. Create an isolated in-memory mock adapter and test domain.
4. Implement secure user-started host: pinned HTTPS/WSS, one-time QR pairing, authenticated REST/WS, token lifecycle/revoke, deduplication, session coordinator, bounded preview caching and per-session notes opt-in.
5. Build Flutter: connection, waiting, presenter, clicker, teleprompter, slide picker, timer/countdown, confirmed state, notes and caching/reconnect/error UI. Test accessible layout, Android permissions, secure storage and pin validation.
6. Run documentation checks and checks in both services. Update feature doc/registry status and actual test evidence. Record real defects/fixes in bug register. Use the fake adapter for CI and test real PowerPoint + Android over LAN separately. Follow spec sections 09 and 10; record blocked validation honestly.
7. Complete public repository: configure real application GitHub Actions workflows against project paths/SDKs alongside the included docs-check, update service README setup/run/test commands, generate realistic screenshots from working app, record license provenance, configure security reporting, build APK and Windows release artifacts. Do not publish without passing release gates and owner confirmation.
8. Deliver concise implementation report: exact commands, test evidence, unresolved limitations, release readiness. Only then propose V1.1.

## Expected user flow (V1.0)

1. Launch Windows companion, explicitly start local connection and open PowerPoint slideshow.
2. Scan host QR from Android. Receive confirmed session and current/adjacent previews.
3. Select Presenter, Clicker or Teleprompter. Enable notes sharing on PC if desired; phone shows actual notes only after opt-in.
4. Press Next/Previous or select a slide; PC changes first, mobile confirms result. PC-side changes also update phone.
5. Review elapsed/countdown. If Wi-Fi drops, controls disable and app re-syncs before enabling them.
6. Closing/replacing the show returns phone to waiting/new session. Revoke on desktop to invalidate access.

## Build and run (scaffold status)

Run the portable documentation checker from the root before any PR: python3 scripts/check-docs.py.

Initial checks, from repository root:

```powershell
flutter --version
flutter doctor
dotnet --info
# Initialize Flutter ONLY here, after preserving the scaffold README
Push-Location mobile_app
flutter create --platforms=android --project-name deckrelay .
Pop-Location
# Initialize WPF/.NET solution + libraries under desktop_companion
# using a compatible installed Windows .NET SDK.
```

After both applications have been implemented, run the root build:

```powershell
.\scripts\build-all.ps1
```

The script expects mobile_app/pubspec.yaml and desktop_companion/DeckRelay.sln and runs restore, analyze/test and Release builds. It intentionally fails with a helpful message until the actual projects exist. The agent must update and verify it against the created projects.

Individual commands after implementation (confirm exact versions and paths in service READMEs):

```powershell
Push-Location mobile_app
flutter pub get
flutter analyze
flutter test
flutter build apk
Pop-Location

dotnet restore desktop_companion/DeckRelay.sln
dotnet build desktop_companion/DeckRelay.sln -c Release
dotnet test desktop_companion/DeckRelay.sln -c Release
```

The real desktop requires PowerPoint on an interactive Windows session; CI uses a fake adapter. The user must explicitly start LAN hosting and approve private-network firewall access. Do not expose to the public internet.

## Core guardrails

- PowerPoint/adapter is authoritative: never simulate success, fabricate state or silently replay commands.
- No keyboard injection in V1.0. Use real COM on STA; do not quit Office or alter source files.
- QR certificate pinning for HTTP and WebSocket, no production plaintext/trust-all, no tokens in URLs/logs; revoke, rate limits and bounded retry.
- Notes off per new session; no durable notes cache or note content in broadcasts/logs; a delayed note response must not bypass revocation.
- Skip hidden slides, enforce boundaries, reject unsupported sessions. Preview is static, not live video.
- Use capability interface; no unsupported V1.1+ controls/engines. No scope creep, no unrequested cloud functionality, no unverified dependencies.
- Study open-source references in spec section 14 only; source reuse requires exact-version license, notices and provenance. No copied proprietary UI/assets; do not import unlicensed/GPL components without review.
- Do not claim real-host testing, CI passing, release signing or published apps without evidence.

## Open-source participation

[Contribution guidelines](CONTRIBUTING.md) · [Code of conduct](CODE_OF_CONDUCT.md) · [Security policy](SECURITY.md) · [Changelog](CHANGELOG.md) · [Roadmap](ROADMAP.md) · [Third-party notices](THIRD_PARTY_NOTICES.md)

**License plan:** [MIT template](LICENSE). The maintainer must confirm the copyright holder and license compatibility before publishing. No third-party source is bundled in this handoff.

## V1.0 public-release checklist

- [ ] Both real app projects and root build work from one Git root.
- [ ] Feature docs/registry and bug records maintained, actual tests linked, short-lived branches/PRs and protected main configured.
- [ ] PowerPoint attach, navigation, previews and PC-side sync verified.
- [ ] Notes opt-in, timer/countdown, three modes and accessible states verified.
- [ ] Pairing, pinning, revoke, stale sessions, boundaries, hidden slides, reconnect and privacy checks pass.
- [ ] Mock runs without Office; CI and fixture tests configured and verified.
- [ ] Real Windows + Android validation documented with actual versions.
- [ ] Build artifacts, checksum, signing status, installation and release notes documented.
- [ ] Root/service READMEs and contributions/security templates finalized.
- [ ] License copyright holder, notices and private vulnerability reporting confirmed.
- [ ] Open issues/blocked checks clearly reported; no falsely marked releases.
