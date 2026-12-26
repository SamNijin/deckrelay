# DeckRelay

**Open-source, local-first presentation controller** for Microsoft PowerPoint, built with Flutter and a Windows C#/.NET companion.

> **Status: V1.0 in progress, nothing released.** Both applications are implemented and pass their automated tests with synthetic slides. Nothing has been tested with real PowerPoint or on a physical phone yet. The [feature index](docs/features/README.md) shows the state of each feature.

## Start here

- **Try it:** [desktop companion](desktop_companion/README.md) and [mobile app](mobile_app/README.md). Both run without PowerPoint by using synthetic slides.
- **Contribute:** [contribution guidelines](CONTRIBUTING.md), [architecture](docs/architecture/MODULAR_ARCHITECTURE.md) and [documentation hub](docs/README.md).
- **Specification:** [Markdown](docs/technical-spec.md), [PDF](docs/DeckRelay_Technical_and_Engineering_Specification_v3.pdf), and the [protocol](protocol/README.md).
- **Coding agents:** follow [CLAUDE.md](CLAUDE.md). V1.1 and later need the owner's approval after V1.0 passes acceptance.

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
│   ├── README.md            # error and close codes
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

- Before coding: open/claim an issue, read the relevant F-NNN feature doc, approve scope and tests, create a short-lived branch from `develop` (e.g., feat/F-003-qr-pairing). No nested Git. See the [branching strategy](docs/development/BRANCHING_STRATEGY.md).
- While coding: keep feature domain/data/application/presentation boundaries in Flutter; keep Core independent and COM/WPF/server in separate .NET projects. See [modular architecture](docs/architecture/MODULAR_ARCHITECTURE.md). Use ADRs for contract or architectural changes.
- Every feature and fix updates the corresponding docs, registry/index, test evidence and changelog in the same PR. Use test IDs TC-F-NNN-NN and document actual result, environment and PR. A bug must have accepted issue, BUG-NNNN document, reproduce, confirmed cause, verified solution, regression and fix/release evidence; private vulnerabilities stay private.
- Run python3 scripts/check-docs.py before opening PR; The [CI workflows](.github/workflows/README.md) run it together with the mobile, desktop and end-to-end tests. Require PR review and passing check(s); merge into `develop` with a merge commit. The owner merges `develop` into `main`. Tag verified releases only with maintainer approval.
- Feature documents record only checks that were actually run. The [manual acceptance plan](docs/development/MANUAL_ACCEPTANCE.md) lists what still needs real hardware.

## Expected user flow (V1.0)

1. Launch Windows companion, explicitly start local connection and open PowerPoint slideshow.
2. Scan host QR from Android. Receive confirmed session and current/adjacent previews.
3. Select Presenter, Clicker or Teleprompter. Enable notes sharing on PC if desired; phone shows actual notes only after opt-in.
4. Press Next/Previous or select a slide; PC changes first, mobile confirms result. PC-side changes also update phone.
5. Review elapsed/countdown. If Wi-Fi drops, controls disable and app re-syncs before enabling them.
6. Closing/replacing the show returns phone to waiting/new session. Revoke on desktop to invalidate access.

## Build and run

On Windows, with Flutter 3.44.6, the Android SDK, JDK 17 and .NET SDK 10.0.4xx installed, one script checks and packages both applications:

```powershell
.\scripts\build-all.ps1
```

On Linux or macOS, use the commands in the [mobile](mobile_app/README.md) and [desktop](desktop_companion/README.md) READMEs. Everything builds there, but the companion window and PowerPoint need Windows.

Check the documentation from any platform with `python3 scripts/check-docs.py`.

The user must start the connection explicitly and allow private networks only in Windows Firewall. Do not expose the companion to the internet.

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

**License:** [MIT](LICENSE), copyright SamNijin. Dependency licenses still need a final review before release; see the [third-party notices](THIRD_PARTY_NOTICES.md). No third-party source is included in this repository.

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
