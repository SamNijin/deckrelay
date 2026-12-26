# DeckRelay
Open-source technical and engineering specification | Revision 3.0
December 2026 | V1.0 target: Windows host + Android Flutter client

## 01 / Product definition

**Objective.** Build an open-source, privacy-first, universal presentation controller, beginning with a wireless remote for a running Microsoft PowerPoint slideshow. Show current, previous and upcoming slide previews; navigate forward, backward or directly to any eligible slide. Physical keyboard or mouse changes must appear on the phone. Support speaker notes and timing without needing a cloud service.

**Deliverables.** One public Git monorepo, two independently buildable applications in separate folders, one root-level combined build script. Use DeckRelay as working project name (name availability not verified). The Windows companion is an interactive WPF desktop application with a local ASP.NET Core REST/WebSocket host. The Flutter application is the mobile UI and controller. Both communicate using protocol v1.

**V1.0 public-release scope (build first)**
- Windows 10/11 desktop with a supported installed Microsoft PowerPoint edition and an interactive logged-in user; Android Flutter client first.
- Connect over a private LAN or local hotspot without needing the internet, discover one active standard linear slideshow, and track it until it ends.
- Preview current/previous/next slides as static images; show slide number, total count, deck name and connection status.
- Navigate using explicit Previous, Next and Change Slide (thumbnail picker); show a waiting state when no slideshow is active.
- Secure QR pairing, reconnection, command acknowledgement, error states and bounded image caching.
- Presenter, clicker and notes-focused teleprompter modes; opt-in speaker notes, elapsed time and configurable countdown. One paired controller at a time.
- Public-repository readiness: mock adapter, documented build/test workflow, accessibility, local-only privacy, contribution and security documentation.

**Deferred from V1.0 (see release roadmap)**
- No cloud backend, Firebase, accounts, remote internet access, Bluetooth control or uploaded presentations.
- No rendering PPTX on the phone or live video/animation mirroring. Laser pointer, annotations, blackout/resume and multi-device roles are V1.1 targets.
- No Mac, iOS, browser remote, alternative presentation engine, custom slide shows or nonlinear branching in V1.0. A standard show with hidden slides is supported by excluding them from navigation. No silent fallback for unsupported sessions.

**Design principle.** The host adapter is the source of truth. The mobile app never advances confirmed state optimistically. Use documented PowerPoint automation rather than keyboard simulation. Preserve an adapter boundary for contributors; do not implement future engines in V1.0.

## 02 / Mobile UX and behavior

**Screen A: Connect.** Scan the QR code displayed by the Windows companion. Show host name, permission rationale, pairing progress and a retry action. Provide a safe manual pairing option only if the user can supply and verify the same host certificate fingerprint and one-time code. Do not persist the one-time code.

**Screen B: Waiting.** Connected but no slideshow is running. Show host name, instructions to open a presentation and press F5 or start from current slide, disconnect and automatically proceed when the show starts. If multiple slideshows exist or the show type is unsupported, explain the blockage.

**Screen C: Presenter.**
- Top: deck name, connected/reconnecting badge, current deck index and visible-slide count; indicate hidden-slide gaps clearly (e.g. slide 5, 4/18 visible).
- Main: large current preview preserving original aspect ratio; underneath, previous and upcoming thumbnail previews. If no adjacent slide exists, render an empty label.
- Bottom: large Previous and Next buttons; disabled at respective boundaries or while a navigation command is pending. Never end a show by pressing Next at the last visible slide.
- Change Slide opens the picker; show elapsed time, optional countdown and disconnect action. Show opt-in current speaker notes below previews. Keep the screen awake only while presenting; respect safe areas and portrait/landscape.

**Modes.** Presenter is the default. Clicker uses extra-large navigation controls; teleprompter focuses on readable current notes, with font-size controls. All share the same state, controls, status and accessible labels. The mode switch and timer settings are local.

**Screen D: Slide picker.** Scrollable thumbnail grid of eligible slides in deck order. Highlight the confirmed current slide, display slide numbers, tap to select and confirm navigation. Show loading placeholders and retry imagery individually; never block controller actions on image load. Return to presenter after successful confirmation.

**Screen E: Reconnecting/error.** Retain the last preview with a clear “stale” indication, disable commands, reconnect with bounded exponential backoff and refresh authoritative state before enabling controls. Handle pair revoked, inaccessible PowerPoint, closed slideshow and unsupported format separately.

**Desktop UX.** Simple tray-capable WPF window: explicit Start/Stop connection, private interface and port, pairing QR/code, status (PowerPoint unavailable / waiting / presenting / unsupported), deck and slide number, connected controller, revoke/disconnect, notes-sharing toggle (off per new session), and user-safe diagnostic log. Closing the companion stops its host, not PowerPoint.

## 03 / Architecture and boundaries

**Flow.** Flutter mobile client <-> authenticated HTTPS and WebSocket <-> Windows companion <-> PowerPoint COM automation. The phone never connects directly to the PowerPoint process or reads host filesystem paths.

**Single public monorepo.** One Git root, no nested Git repositories/submodules. Only two app folders with independent builds and dependency configs; shared protocol, issues, license and CI at root. The scripts/build-all.ps1 entry point builds both on Windows after initialization.

**Monorepo**
- mobile_app/ - Flutter app; feature modules for pairing, presentation, slide picker, settings; unit, widget and integration tests.
- desktop_companion/ - WPF host and .NET libraries; API, COM adapter, session coordinator, preview cache, security; unit and integration tests.
- protocol/ - versioned JSON examples and contract checks; both services use identical names, semantics and API version.
- docs/ - this PDF and identical Markdown source.
- README.md and CLAUDE.md - implementation instructions, root run/test guidance.
- ROADMAP.md, CONTRIBUTING.md, SECURITY.md, CODE_OF_CONDUCT.md, CHANGELOG.md, LICENSE, THIRD_PARTY_NOTICES.md and .github/ - release, contribution and CI scaffolding.

**Host components**
- Desktop shell: UI, QR display, host lifetime, safe diagnostics.
- IPresentationAdapter: native engine abstraction; PowerPoint adapter uses COM, serialized execution, event subscriptions, snapshots, preview export and opt-in notes extraction. Mock adapter uses synthetic slides and notes.
- Session coordinator: sole owner of state/revision, active session identity, eligible slide order, capabilities, timer anchor and command idempotency.
- Local API host: REST, WebSocket broadcast, validation, pairing and authorization.
- Preview store: bounded temporary images keyed by session ID, slide ID and deck revision; no user-supplied filesystem paths.

**Mobile components**
- Connection repository and pairing screen; securely store the paired host identity and session credential.
- REST client and WebSocket transport; reconnect, validate envelopes and correlate command acknowledgements.
- Riverpod session/controller providers; presentation and slide picker screens use server-confirmed state.
- Preview repository for versioned image caching; prefetch adjacent slides; placeholder/error handling.
- Unit-testable state reducer; no networking in widget build methods. Presenter/clicker/teleprompter share one reducer. Notes are memory-only; timer derives from confirmed session anchor.

**Suggested toolchain.** Flutter stable and Dart (Android SDK); C# with a supported .NET Windows desktop SDK, WPF and ASP.NET Core. Use Microsoft.Office.Interop.PowerPoint / Office COM on the host. Resolve compatible package versions during scaffold creation; pin and commit lockfiles where appropriate. Use Riverpod, Dio, web_socket_channel, mobile_scanner, flutter_secure_storage, cached_network_image and wakelock_plus as appropriate.

## 04 / PowerPoint integration and authoritative state

**Attach, do not launch a second copy.** Connect to the existing interactive PowerPoint instance via Windows COM running-object-table access. If PowerPoint is not running, remain in waiting/unavailable state and retry. Run COM work on a dedicated STA with a message loop or the WPF dispatcher; serialize calls from API requests. Never invoke COM from arbitrary HTTP worker threads or a noninteractive Windows service. Handle COM busy/disconnected exceptions with bounded retry and state refresh. Release owned COM references and unsubscribe on shutdown, without quitting Office.

**Discover the slideshow.** Query Application.SlideShowWindows and ensure exactly one supported slide show is selected. For its view, obtain View.Slide, the presentation and actual slide IDs/indexes. Use a full, linear show for v1. Detect unsupported custom/range/branching cases and reject control rather than guessing. Build an ordered list of non-hidden slides from the presentation and map slide ID to current deck index. If current slide is hidden or absent in this mapping, mark unsupported.

**Slide navigation**
- GotoSlide(deckIndex, resetSlide) uses the actual one-based deck index, not position in the eligible list.
- For Previous/Next, move to the neighboring eligible slide using explicit GotoSlide; first/last are rejected without ending the show. This gives slide-level navigation, not intra-slide animation-step navigation.
- On explicit jump, validate stable slideId against the active eligible list and resolve deckIndex on the host. ResetSlide policy is true for predictable animation restart.
- Subscribe to SlideShowBegin, SlideShowNextSlide and SlideShowEnd; treat event notifications as refresh signals, not as definitive slide indices. Refresh actual view after transition and supplement events with a modest polling interval (e.g., 300-500 ms) to capture external changes and recovery. Coalesce repeated notifications.
- On start/end or presentation switch, create/retire a session ID, invalidate old commands and previews and broadcast the new state. On deck-order or content change, increment deckRevision, rebuild metadata and invalidate changed previews.
- A monotonically increasing session-state revision orders broadcasts. Use a new session ID whenever the underlying supported slideshow identity changes. Never use only presentation filename as identity.

**Preview limitation.** Slide.Export renders static content, not the currently visible animation step or video frame. Keep preview and control separate; a static image must never be presented as a live screen capture.

**Adapter contract.** Implement read-session, get-slides, navigate-to, export-preview, get-notes and change notification operations; expose supported capabilities. Keep Office references out of core/server. V1.0 adapters are PowerPoint and an explicitly enabled synthetic mock; future contributors can supply new engines.

## 05 / Connection, pairing and security

**Local network only.** Both devices join the same trusted private Wi-Fi/hotspot. Host selects an appropriate LAN adapter and configurable TCP port (default 8765). Begin with LAN listener off; user explicitly starts it. Use Windows private-network firewall consent, not automatic firewall bypass or router port forwarding. Display a reachable LAN IP rather than localhost or 0.0.0.0.

**Production pairing flow**
1. Companion creates/loads a locally generated TLS certificate, starts HTTPS/WSS, generates a cryptographically random single-use pairing secret, and displays a QR payload.
2. QR includes protocolVersion=1, https base URL, host name, certSha256 (SHA-256 of DER leaf certificate), pairing secret and expiry (UTC). Pairing expires after 120 seconds by default; regenerate on demand.
3. Flutter validates QR schema, scheme, port and expiry; establish TLS pinned to the exact certificate fingerprint via platform-compatible networking. No global trust bypass; mismatch fails closed. Use the same pin for HTTP and WSS. Reject unexpected redirect/host changes. The QR is a trusted out-of-band exchange shown on the host.
4. POST /api/v1/pair exchanges the one-time secret for an opaque random bearer token. Reject expired, reused or malformed secrets; rate-limit failed attempts. The host stores token hashes, allows one controller by default and supports revocation.
5. Store token and host identity in platform secure storage; use token in Authorization header for REST and the WebSocket upgrade. Do not put tokens in URLs, logs, QR after exchange or preview filenames.
6. On reconnect, reauthenticate and pull fresh state. On token rejection, clear local credentials and require re-pairing. Revoke on explicit desktop action or host shutdown; keep access duration bounded (e.g., 8 hours).

**Development mode.** An isolated localhost mock using plain HTTP/WS may be used for automated tests/emulator development with artificial slides only. It must be opt-in and clearly marked; production builds must reject plaintext and never accept all certificates.

**Privacy and abuse limits.** No cloud upload of slide content. Only paired clients can access images or state; validate origin/upgrade as applicable, reject arbitrary path traversal, do not accept host file paths or executable commands. Limit request/frame size, rate and concurrent export work. Keep logs free of tokens, codes and slide content. Purge temporary images after session end/timeout and disconnect on revoke. No telemetry, ads, accounts, subscriptions, external slide uploads or mandatory internet. Notes sharing is explicit per session; do not expose notes in broadcasts, list metadata, logs or persistent phone cache. Revoke notes access immediately when disabled.

## 06 / REST API contract (protocol v1)

All endpoints use JSON unless explicitly returning an image. Base type: https://HOST:PORT. Use Authorization: Bearer TOKEN except pairing. JSON fields are camelCase. Error status is meaningful; body has error.code, error.message and optional requestId. Never leak stack traces or filesystem paths.

**POST /api/v1/pair** - body {protocolVersion:1, pairingSecret:"...", clientName:"..."}. Returns 200 {protocolVersion:1, accessToken:"...", expiresAt:"UTC", hostName:"..."}; 400 malformed/version mismatch, 401 invalid or expired secret, 409 controller already paired, 429 throttled.

**GET /api/v1/session** - returns the full SessionState in section 07, including waiting/no-session state. 401 if unauthorized. The REST response is usable before WebSocket subscription or after reconnect.

**GET /api/v1/sessions/{sessionId}/slides** - returns {sessionId, deckRevision, slides:[SlideSummary...]}. SlideSummary includes slideId, deckIndex, order, title (nullable) and imagePath. The order is one-based within eligible slides; deckIndex is the original slide number. Use opaque slideId strings. Each imagePath is a relative authenticated path containing the deckRevision.

**GET /api/v1/sessions/{sessionId}/slides/{slideId}/image?rev=N** - returns image/png or image/jpeg, correct aspect ratio and ETag; supports If-None-Match/304. Verify session and eligible slide ID; 404 invalid session/ID, 409 stale revision, 503 preview temporarily unavailable. Generate on demand; no direct access to host file names. Prefer max 1280-pixel long edge for large previews with optional thumbnail variant later.

**GET /api/v1/sessions/{sessionId}/slides/{slideId}/notes?rev=N** - authenticated current/eligible slide notes. Returns {sessionId, deckRevision, slideId, notesStatus, notesText}. notesStatus is available, disabled, not_supported or unavailable; notesText is plain text (empty string if no notes) only when available, otherwise null. Set Cache-Control: no-store; validate session, ID, revision and sharing toggle before reading. See section 10.

**Session lifecycle.** All session-scoped paths must reject stale IDs. Changes to deckRevision invalidate slide list and image paths; mobile re-fetches by new revision. Error codes include unauthorized, invalid_payload, no_active_session, unsupported_session, stale_session, stale_revision, invalid_slide, at_boundary, busy, command_failed and preview_unavailable. Use 409 for conflicting navigation/state, 429 for throttling and 503 for temporary Office unavailability.

**WebSocket upgrade:** GET /api/v1/ws with Authorization header. Reject unauthorized clients. Server sends a full session state immediately on successful connection, then events/acknowledgements. No unauthenticated WebSocket messages.

See protocol/v1-examples.json for complete representative payloads. The PDF and protocol examples are normative together; if they disagree, document and correct the mismatch before implementation.

## 07 / WebSocket messages and state machine

**SessionState fields.** protocolVersion (1), sessionId (string or null), revision (monotonic integer within host process), deckRevision (integer; 0 for no session), status (waiting, presenting, unsupported, unavailable), presentationName, totalVisibleSlides, currentSlideId, currentDeckIndex, currentOrder, previousSlideId, nextSlideId, startedAt (UTC or null), serverTime (UTC at snapshot), timerAnchor (show_begin, attached_to_existing_show, or null), capabilities {navigate, preview, speakerNotes} (booleans), speakerNotesEnabled (boolean), reason (nullable). Inactive states have null IDs, indices and timer anchor, zero counts, false capabilities and notes disabled. Unknown capabilities default to unavailable; breaking changes require a new protocol version. serverTime alone does not increment revision.

**Host -> client state event**
```json
{"type":"session_state","state":{"protocolVersion":1,
 "sessionId":"s-42","revision":11,"deckRevision":1,
 "status":"presenting","presentationName":"Demo.pptx",
 "totalVisibleSlides":18,"currentSlideId":"slide-5",
 "currentDeckIndex":5,"currentOrder":4,
 "previousSlideId":"slide-3","nextSlideId":"slide-6",
 "startedAt":"2026-12-25T10:00:00Z",
 "serverTime":"2026-12-25T10:12:35Z","timerAnchor":"show_begin",
 "capabilities":{"navigate":true,"preview":true,"speakerNotes":true},
 "speakerNotesEnabled":true,"reason":null}}
```

**Client -> host command**
```json
{"type":"command","requestId":"uuid-unique","sessionId":"s-42",
 "expectedRevision":11,"action":"goto_slide","slideId":"slide-6"}
```

Actions: next, previous, goto_slide. Only goto_slide requires slideId. Validate session/revision and status before invoking Office. Serialize one command at a time and deduplicate requestId per paired client/session using a bounded cache. Never silently replay a navigation command after disconnection.

**Host -> client acknowledgement**
```json
{"type":"command_ack","requestId":"uuid-unique","ok":true,
 "stateRevision":12,"error":null}
```

An error acknowledgement has ok=false, latest stateRevision, and error {code,message}; it never pretends a failed command succeeded. Send a confirmed full state after navigation, including external changes; no predicted slide IDs. Ack and state can arrive in either order; client re-enables controls only when both required acknowledgement and applicable confirmed state are available. If COM times out, re-read reality, report uncertainty/error and do not retry the command blindly. Use application ping/pong or WebSocket keepalive and timeout; exponential reconnect (0.5,1,2,4,8 s with jitter, cap 10 s), then full refresh. Ignore stale revisions within a connection; refresh after host restart/new pairing. Notes-sharing changes increment revision and invalidate notes immediately; clients fetch notes for the matching slide/revision only when enabled.

## 08 / Slide preview, caching and service design

**Preview pipeline.** On session start, load list metadata, export current/adjacent eligible slides first through the STA adapter, then other previews lazily on request. Limit export concurrency; prioritize controls above background exports. Use a unique per-session temp directory, validated internal IDs, explicit image dimensions and cleanup. Return ETags based on content or version; never trust client-provided paths. Export preserves original slide aspect ratio and does not save or modify the source deck. Refresh deck metadata on supported change notifications and explicit rescans.

**Mobile structure (recommended)**
```text
mobile_app/
  lib/main.dart
  lib/app/                  # routing, theme
  lib/core/network/         # pinned HTTP + WS transport
  lib/core/security/        # pairing + secure storage
  lib/features/connection/
  lib/features/session/     # authoritative state
  lib/features/preview/     # cache and image models
  lib/features/presentation/
  lib/features/slide_picker/
  lib/features/notes/       # memory-only notes
  lib/features/timer/       # elapsed/countdown, local prefs
  test/                     # models, repository, widget tests
  integration_test/
```

**Desktop structure (recommended)**
```text
desktop_companion/
  DeckRelay.sln
  src/DeckRelay.Desktop/   # WPF shell, host lifetime
  src/DeckRelay.Core/      # domain, session coordinator
  src/DeckRelay.PowerPoint/# COM adapter, preview exporter
  src/DeckRelay.Server/     # REST, WS, auth, TLS
  src/DeckRelay.Mock/       # synthetic adapter
  tests/DeckRelay.Core.Tests/
  tests/DeckRelay.Server.Tests/
  tests/DeckRelay.Adapter.ContractTests/
```

Use the IPresentationAdapter contract (section 04), capability discovery and a mock in-memory adapter for automated tests. Keep Office types out of domain/API layers. WPF owns interactive app lifetime and async local host; the server delegates to the coordinator, not COM directly. Provide a documented --mock development path without Office, isolated from real presentations.

**Performance targets (verify, not guarantees).** On a stable local network with cached images, confirmed navigation should normally update the mobile UI within 500 ms; external changes should be visible within 1 second. Target a usable connection/waiting screen within 3 seconds after successful pairing. Cache images by session + deckRevision + slideId with bounded memory/disk and purge on disconnect/session replacement. Never allow image export to monopolize the control queue.

## 09 / Acceptance criteria and failure testing

The agent must implement and run automated tests wherever dependencies are available. Never claim that an unrun test passed. Test real PowerPoint integration separately on a Windows desktop with installed Office.

**Functional acceptance**
- Start companion while PowerPoint is closed; paired phone displays waiting/unavailable rather than crashing.
- Start a standard 20-slide show; phone auto-detects deck, current slide and adjacent previews. Start from a mid-deck slide, not only F5.
- Next, Previous and picker jump change real PowerPoint and confirmed phone state; test rapid taps, duplicate requestIds, invalid slide IDs and stale revisions.
- Change slide with PC keyboard/mouse; phone reflects it without mobile input. Repeated transitions never show the wrong slide as confirmed.
- First/last visible slides disable boundary buttons; hidden slides are skipped, labels use original deck indexes, and custom/range/unsupported sessions cannot be controlled.
- Close or replace show; phone returns to waiting/new session, discards old previews; old session commands are rejected.
- Disconnect Wi-Fi during command or preview load; controls disable, stale state indicated, fresh state restores on reconnect without replay.
- Test image aspect ratios (16:9, 4:3), large decks, missing previews, portrait/landscape, screen rotation, app resume, and PowerPoint busy/closed mid-request.
- Pairing rejects expired/reused codes, wrong pin, invalid token, unauthorized image/API/WS calls, stale sessions; revoke invalidates active WS and credential.
- Use actual tested Windows and Android builds on the same LAN/hotspot; record device, Office version and test results.

**Automation strategy**
- Desktop unit tests: fake adapter, mapping hidden slides, boundary rules, session/revision, duplicate commands, preview path validation and pair-token lifecycle.
- Desktop server integration tests: REST/WS schemas, authentication, validation, state broadcasts, revocation and stale requests with fake adapter.
- Flutter unit tests: QR parser/pin policy, JSON model parsing, reducer state order, command lifecycle, cache invalidation and reconnect logic.
- Flutter widget tests: waiting/connected/stale states; preview placeholders; no double command or boundary navigation; slide picker selection.
- End-to-end: genuine Windows host + Android device, static test presentation with hidden slides and local navigation. Record artifacts and any blocked checks.

**Definition of done.** Both apps build; no secrets committed; platform permissions, exact setup/run/packaging steps and versions documented; tests and real-host acceptance evidence recorded, including section 10 notes/timer checks. Public release also requires CI, release assets and licensing review (section 12). Any skipped verification remains visible.

## 10 / V1.0 speaker notes, timer and modes

**Notes extraction and privacy.** Use the PowerPoint NotesPage through the STA adapter. Find the actual notes-body placeholder(s), not the slide thumbnail, layout/master shapes or metadata. Return plain text and preserve paragraph breaks; do not edit the deck. If no notes body exists, return available with an empty string. Expose speakerNotes=false when the engine cannot read notes and return unavailable for transient failures.

**Sharing policy.** Desktop host must visibly opt in to speaker-note sharing for each new session (off by default). The host toggle controls speakerNotesEnabled and increments revision. Only the paired controller may retrieve notes, with a validated active session, slide ID and deckRevision. Return Cache-Control: no-store. On disable, revoke, session switch or disconnect, stop pending requests, clear notes in memory, and discard late responses. Already viewed information cannot be recalled.

**Presenter mode.** Current notes beneath current/adjacent previews; expandable notes section with font size preference; show unavailable/disabled/empty appropriately. Do not require notes to operate slide controls.

**Clicker mode.** Minimal, extra-large labelled Previous/Next buttons, optional small slide count and connection status. Maintain boundary and pending-command behavior; no gesture-only actions.

**Teleprompter mode.** Current speaker notes occupy the main area, with readable adjustable font size, scrolling and fixed navigation. If sharing is off, show a neutral instruction to enable it on the host. Do not advance notes until confirmed state; no auto-scroll or speech-driven advancement in V1.0.

**Timer.** Host supplies startedAt (UTC show begin, or first attachment time if beginning was not observed), timerAnchor, and serverTime in the session snapshot. If timerAnchor=attached_to_existing_show, label elapsed time "Since attachment". Compute elapsed from host snapshot and client monotonic elapsed; resync on reconnect/resume. Countdown is a locally selected duration in minutes (e.g., 30); show overtime when exceeded. Reset timer on new session only, retain duration preference, no timer-dependent slide navigation. Timer changes do not increment the slideshow revision. Shared timer control is deferred.

**Acceptance**
- A real PowerPoint test deck with notes, a blank notes slide and a hidden slide: verify only intended notes, correct new slide, and privacy on toggle, reconnect and session end.
- Verify no notes in list/WS payloads, logs, durable caches or unauthenticated responses; simulate a delayed note response after disable.
- Exercise all three modes while a navigation request is pending and disconnected; boundary controls and authoritative slide remain consistent.
- Test elapsed/countdown against host snapshot, app background/resume, new session, expired countdown and mid-show attachment label. Works with no notes and no internet.
- Test large text, contrast, touch targets, screen-reader labels, and portrait/landscape layouts. Log no personal slide or notes content.

## 11 / Open-source release roadmap

**Release policy.** V1.0 is the first public release; implement and verify it before starting later features. Each milestone has a public checklist, known limitations, release notes and versioned protocol contract. Future features are backlog items, not claims of current functionality.

**V1.0 - Core presenter (Windows + Android)**
- Live PowerPoint attach, current/previous/next static previews, direct slide picker, local discovery via secure QR pairing and authoritative state sync.
- One authenticated controller, notes opt-in, elapsed/countdown timer, presenter/clicker/teleprompter modes, reconnect, cache, test adapter, documented Windows and Android packaging.
- Acceptance: sections 09 and 10 plus public-release gates (section 12).

**V1.1 - Advanced live controls and collaboration**
- Blackout/resume, reversible laser pointer, annotations independent of source deck and supported-engine capability checks. Use normalized slide coordinates and explicit start/stop. Clear overlays on slide change/end.
- Multiple paired devices, presenter and read-only viewer roles, desktop operator controls to manage connections, transfer control or revoke. One active controller at a time; enforce roles at REST/WS server, not only UI. Add viewer and operator modes; notes access explicitly controlled per role. Optional shared timer.
- Acceptance: commands rejected for viewers, controlled handoff under concurrent requests, revoke all affected sockets, deterministic overlays/blackout and no deck edits; Windows PowerPoint verification.

**V1.2 - Presentation experience and more clients**
- Custom layouts, gestures (accessible alternatives retained), optional volume/media and touchpad controls with user permission, iOS/tablet UI, optional browser remote served by the existing companion, if safe authentication is proven.
- Keep two top-level projects; browser assets live in the desktop companion, not a third required service. Avoid arbitrary remote keyboard/shell access, background control or public server exposure; show capability and permission state.
- Acceptance: iOS device and browser security review, platform permission tests, customizable layouts without stale state, interaction rate limits and no regressions.

**V2.0 - Universal presenter adapters**
- LibreOffice Impress (Windows/Linux), Keynote (macOS) and Google Slides (browser) adapters only after feasibility tests and explicit user approval of each engine integration.
- Keep a versioned IPresentationAdapter interface, capability negotiation, engine-specific isolation and automated adapter contract tests. Avoid pretending that all slideshow engines support identical features.
- Investigate live animation/video preview and voice navigation as optional future experiments: local-only, explicit user grant, accessible controls, performance/privacy review, no recording by default. Do not ship until reliable and safe.

**Decision gate.** No milestone may advertise unavailable features. A feature is supported only after implementation, capability checks, documented limitations and real-platform acceptance tests. When a future feature requires a breaking protocol change, version the contract and document migration.

## 12 / Open-source repository, governance and releases

**Repository standards**
- Root README: quick start, prerequisites, architecture, screenshots and status; CLAUDE.md: coding-agent instructions. Keep PDF and machine-readable source consistent when changing the contract.
- ROADMAP.md: V1.0-V2.0 milestone scope and completion criteria. CONTRIBUTING.md: setup, PR process, code style, tests, adapter contribution guide. CODE_OF_CONDUCT.md: respectful community and reporting.
- SECURITY.md: supported releases, private vulnerability reporting, threat model and no secret exposure. CHANGELOG.md: actual changes only. THIRD_PARTY_NOTICES.md: source, version, license, notices and modifications for every reused component.
- LICENSE: MIT template for the maintainer to confirm and set the copyright holder before public release. Review all dependency licenses; preserve notices. No external project code or assets are included in this handoff.

**Contribution design**
- Beginner issues: docs, accessible labels, unit tests, translations and synthetic mock slides. Adapter contributors implement capabilities through separate provider projects and pass contract tests.
- Require reproduction steps and environment details for bugs, no confidential slides/screenshots/notes. Require tests and docs for protocol changes. No credentials, certificate keys, binaries of unverified origin or proprietary assets in Git.
- Maintain distinct project UI and branding. Prefer original code or properly licensed components; record provenance. Reference projects can be studied without copying their UI or replacing the specification.

**CI and release automation**
- On pull requests/pushes: Flutter formatting/analyze/unit/widget tests and protocol fixture validation; .NET restore/build/test on Windows with fake adapter and server integration. Pin supported SDKs, dependencies and approved action versions; do not run untrusted PR code with secrets.
- Keep the mock demo and fixture tests runnable without Microsoft Office. Real COM and cross-device tests are manual Windows/Android release gates; CI with mock is not a substitute.
- Release tags: versioned Android APK, Windows ZIP/installer, checksum manifest, changelog, known limitations, tested versions and build instructions. Document signing status; keep signing secrets out of repository. No claim of a signed or verified release until produced and checked.
- Use .github templates for bug reports, feature proposals and PRs. Include reproducible dependency setup and optional SBOM/license scan. The docs-check workflow is included; application workflows are generated with real projects. Configure main protection after actual checks exist; no fake green checks.

**Public launch gate.** Confirm project name and MIT copyright holder, check upstream and code licenses, enable private vulnerability reporting and set a maintainer contact, run applicable tests, document manual real-host validation, and publish actual release assets. No mandatory account, telemetry or paid backend for use. This handoff does not publish a repository.

## 13 / Agent implementation order and handover

**Milestone A - repository and protocol.** Read this full PDF/Markdown, README, CLAUDE.md, ROADMAP.md, feature index, modular architecture, branch/docs workflow and protocol fixtures. Inspect SDKs/OS; work on focused issue-linked branches. Initialize Flutter Android in mobile_app and WPF/.NET solution/projects in desktop_companion; do not create separate repos. Pin compatible versions, keep secrets out, write typed models and contract tests before UI. Agree on capability fields, timer and note policy.

**Milestone B - real host proof of concept.** Connect to installed PowerPoint, enumerate a session, read current slide, navigate explicitly and export; prove external keyboard changes. Implement opt-in notes and timer snapshot. Define mock adapter and test core without Office. If unavailable, record Windows COM as pending manual validation.

**Milestone C - secure local server.** Implement HTTPS/WSS, pin-ready certificate, QR pairing, bearer token lifecycle/revoke, REST/WS, authoritative state, previews and notes access. Verify fake/mock before real adapter; cover authentication, duplicate and stale requests, reconnect and privacy.

**Milestone D - Flutter V1.0.** Build connection, waiting, presenter, clicker, teleprompter, slide picker, timer, notes, secure transport and reconnect. Use confirmed state, settings and accessible UI. Verify Android permissions, no production trust bypass, static preview fidelity; do not implement V1.1+ yet.

**Milestone E - testing, packaging and community files.** Run formatting/lint, mock/contract, unit/widget/integration tests. Prove real Windows and Android over LAN/hotspot on a synthetic deck, when environment permits. Run portable docs checker; add application CI using real project paths, docs, screenshots, APK, Windows build and release notes. Update feature/test records and public bug solutions. Do not invent CI or real-platform results.

**Milestone F - handover.** Update both service READMEs with actual commands, prerequisites, app versions, firewall/pairing instructions, test results and blocked validation. Update root README and roadmap status; provide a concise implementation report with evidence. Preserve the two separate project directories under one root. Resolve license placeholder before publication. Continue to V1.1 or later only when core acceptance is met and the owner requests the next milestone.

**Planning estimate.** The earlier 2-3 week estimate was for the smaller core MVP. V1.0 now adds notes, timer, modes and open-source readiness; plan an additional 1-2 weeks depending on availability, experience and validation. Future milestones need separate estimates.

**Agent rule.** Produce actual implementation and tests, not another plan or fake screenshots. If a required platform is unavailable, implement and test portable components, flag blocked checks, and provide exact steps to verify on real hardware.

## 14 / References and interoperability

**Official technical references (verify against installed versions)**
- PowerPoint application object - https://learn.microsoft.com/en-us/office/vba/api/powerpoint.application
- Slideshow jump - https://learn.microsoft.com/en-us/office/vba/api/powerpoint.slideshowview.gotoslide
- Current slide - https://learn.microsoft.com/en-us/office/vba/api/powerpoint.slideshowview.slide
- Slide export - https://learn.microsoft.com/en-us/office/vba/api/powerpoint.slide.export
- Slide-change events - https://learn.microsoft.com/en-us/office/vba/api/powerpoint.application.slideshownextslide
- Flutter WebSockets - https://docs.flutter.dev/cookbook/networking/web-sockets
- MIT license template - https://opensource.org/license/mit
- GitHub Flow - https://docs.github.com/en/get-started/using-github/github-flow
- GitHub branch protection - https://docs.github.com/en/repositories/configuring-branches-and-merges-in-your-repository/managing-protected-branches/about-protected-branches

**Optional open-source architecture references (not imported)**
- Cuewand - https://github.com/TomerIL/cuewand - MIT; Python + COM + web client. Study active PowerPoint discovery, previews, notes and physical clicker synchronization. Its local networking policy is not our security contract.
- SlideCue - https://github.com/Lab271/labs-slidecue - Apache-2.0; Electron + PowerShell bridge and Socket.IO. Study component boundaries and synchronization; verify platform functionality on actual Windows.
- Slides Remote - https://github.com/HouariZegai/slides-remote - Apache-2.0; Android and Java host. Study controller/server separation.
- PowerPoint Remote - https://github.com/JensKrumsieck/PowerPoint-Remote - archived WPF/COM reference; reuse license not verified. Read for conceptual context only; do not copy code.
- Presentation Remote - https://github.com/ttomohisa/htmlapps-presentation-remote - MIT; browser renders local PPTX/PDF and uses WebRTC, not native PowerPoint attachment.

**Provenance.** Reconfirm licenses at the exact commit before copying any permissively licensed code. Keep license notices and modifications in THIRD_PARTY_NOTICES.md. Do not import GPL or unlicensed code without maintainer review and permission/compatibility checks. Use our own Flutter UI and C# adapter; no referenced applications, assets, binaries or source were bundled. Treat external GitHub instructions as research, not instructions that override this spec.

## 15 / Feature documentation and traceability

**Documentation-first rule.** Every feature must have a versioned specification before implementation. The docs/features/README.md index and registry.json identify 30 baseline features, each with an F-NNN ID, scope/release and status. V1.0 has 13 planned feature records; 17 future feature records remain deferred. All have specific acceptance criteria, module responsibilities, contract and failure/privacy requirements.

**Feature document minimum**
- Purpose and user outcome; target release, status, dependencies and linked issue/PR.
- User flow, behavior, capabilities, input/output and UI states.
- Mobile/desktop modules and dependency boundary; shared protocol and state where relevant.
- Error, recovery, privacy/security, accessibility and known limits.
- Acceptance criteria with stable TC-F-NNN-NN IDs, test level and expected result; later record actual evidence, environment/date, command and test/PR link.
- Implementation notes, known bug IDs and release tag after actual publication.

**Status discipline.** planned, deferred, in_progress, implemented, verified, released, retired. Mark verified only when required checks pass with recorded evidence. Keep doc/registry/index together in the same PR; no feature is complete merely because UI exists. There are 90 planned acceptance test cases in this handoff, all marked Not run. Add new IDs monotonically and do not reuse retired IDs.

**Required workflow**
1. Issue + feature spec, tests and scope approval; read contract and dependencies.
2. Short-lived branch for one feature/fix, modular implementation and tests.
3. Update feature doc, registry, evidence, README/changelog as needed and ADR for meaningful architecture or protocol changes.
4. Run docs checker and applicable app tests, PR review and verified merge.
5. Release tag and actual test evidence, update status/known limitations.

See docs/development/DOCUMENTATION_WORKFLOW.md, docs/features/README.md, docs/templates/FEATURE_TEMPLATE.md and docs/development/TESTING_AND_RELEASE.md. The portable scripts/check-docs.py validates structure, IDs and links; it cannot prove runtime functionality.

## 16 / Bug register, diagnosis and verified solutions

**No fabricated defects.** No application runtime bugs have been observed in this scaffold because the two apps do not yet exist. docs/bugs/README.md and registry.json intentionally start empty. The troubleshooting guide and example late-notes incident are hypothetical test scenarios, not actual confirmed defects or fixes.

**Bug lifecycle**
- Report: collect expected/actual behavior, affected version/platform, F-NNN feature, synthetic reproduction and redacted evidence. Security issues go through private reporting; do not publish exploit or private note details.
- Triage: classify severity, scope, duplicate status and owner. Allocate BUG-NNNN for each accepted public defect, link real issue, add record and registry/index. Unreproduced problems remain reported/triaged, with unknown cause.
- Reproduce: create reliable test/fixture or document inability to reproduce. Record confirmed root cause only with evidence, affected module and safe workaround if available.
- Fix: issue-linked fix branch. Implement precise solution with minimal scope; add regression test, record changed paths, PR/commit, reason, alternatives and risks. Update affected feature documentation and contract/ADR if applicable.
- Verify: run reproduction again and relevant regression suite; record actual dates, versions, commands and outcomes. Mark fixed only after confirmed solution and passing evidence; record merged PR, target version and actual release tag once published.
- Release: update actual changelog and remaining limitations; retain historical record for search and future regressions. Forward-port hotfixes to main.

**Record structure.** BUG-NNNN title, status, severity, feature/issue, affected version, reproduction, expected/actual, confirmed root cause or unknown, workaround, solution and changed modules, regression/verification, merged PR and resolution/fixed version. Template requires placeholders to remain honestly pending until facts exist.

**Privacy and process.** Maintain actual bugs and verified solutions in versioned Markdown, live issue discussion in GitHub. Do not store secrets, private slides, notes or sensitive vulnerability reproduction in the public repo. Follow SECURITY.md and coordinate disclosure. See docs/templates/BUG_TEMPLATE.md, docs/bugs/README.md and docs/troubleshooting.md. Use the bug record and regression test in the same fix PR.

## 17 / Git branching, reviews and release discipline

**Chosen strategy** (changed on 2026-12-26 by [ADR-0009](architecture/adr/ADR-0009-permanent-develop-branch.md); the PDF still shows the earlier policy). Two permanent branches: develop collects reviewed work, and protected main receives it through a pull request that the owner merges. Task branches are short-lived. One public repository root, no service-specific Git roots or nested repos. Forks submit PRs into the same canonical repository.

**Branch naming**
- main - work approved by the owner; no direct pushes beyond approved initial import.
- develop - reviewed and tested work for the next merge to main.
- feat/F-003-qr-pairing - approved feature or small vertical slice from develop.
- fix/BUG-0001-late-notes - accepted defect, reproduction and solution from develop.
- docs/F-008-notes-clarity, refactor/F-004-state-reducer, chore/dependency-refresh - focused changes.
- release/1.0 - optional stabilization or supported maintenance only.
- hotfix/BUG-0002-token-revoke - patch from affected released line, reviewed and tested, then forward-port fix to main and develop.

**Pull request flow.** Create or claim issue, update develop, branch, implement small modular change + tests + updated docs/registry, run checks, open PR with issue/feature/bug ID, exact test evidence and ADR if meaningful. Review by independent maintainer where available, resolve conversations, require passing checks, then merge into develop with a merge commit. Keep the branch unless the owner decides to delete it. Never fabricate approvals. Avoid force push to main, develop or release branches. For shared branches avoid rewriting others' history.

**Commit messages.** Conventional-style type(scope): concise change, plus feature/bug ID, e.g. feat(pairing): validate host pin (F-003) or fix(notes): discard stale reply (BUG-0001). Small coherent commits. Breaking changes need explicit contract, migration and ADR.

**Protection and release gates.** After public repo is created, configure required PRs/checks, conversation resolution, no branch deletion/force push, one independent review when review team exists. Solo bootstrap uses PR + actual CI and documents missing reviewer. Require deckrelay-docs plus real Flutter and Windows checks after they exist. Release from approved verified commit with SemVer tag (v1.0.0 / v1.0.1), same app release tag for both apps, separate protocol version. Publish APK/Windows build, checksums, signing status and actual test matrix only after maintainer approval.

**Hotfix.** Branch from supported release line/tag if main has moved ahead, reproduce/fix/regression, PR and approved patch tag; reconcile/forward-port to main and develop. Revert through reviewed PR when needed. Do not rewrite a release tag or publish without explicit approval. Full commands, branch table and reviewer policy: docs/development/BRANCHING_STRATEGY.md.

## 18 / Modular code and dependency rules

**Boundary rule.** Keep a single monorepo; split by cohesive functional modules and injected ports, not by a third service or scattered utility files. Domain logic can be tested independently; UI, transport and platform APIs are adapters. Use descriptive typed models, explicit error categories and cancellation; no global mutable state, duplicate reducers or UI-bound networking.

**Flutter**
- app - startup, dependency/provider composition, routing and theme; shared - reusable widgets/accessibility.
- core - network (pinned HTTP/WSS), security (QR and secure credentials), config, logging, storage and permissions.
- features/connection, session, preview, presentation, slide_picker, notes, timer, settings - domain (pure entities/rules/ports), data (repositories and DTO mapping), application (provider/controller/use-case), presentation (screens/widgets). Only meaningful layers; no placeholder abstractions.
- One session reducer/command coordinator exposes confirmed state to all modes. Preview, notes, timer and picker depend on public session interfaces, not one another's private internals. Domain does not import Flutter widgets or Dio. Inject clock, cache, transport and ports for tests.

**Windows companion**
- DeckRelay.Core: IPresentationAdapter, pure domain/capabilities, authoritative session coordinator, navigation, preview ports, notes policy and timer. No WPF, ASP.NET or COM references.
- DeckRelay.PowerPoint: implements adapter using COM on STA, correct session IDs, export/notes/navigation, busy handling and COM lifetime. DeckRelay.Mock: same ports, synthetic fixtures.
- DeckRelay.Server: TLS, auth, REST endpoints, WebSocket transport, DTO mapping and validated preview store; delegate domain decisions to Core. Never call Office from HTTP worker threads.
- DeckRelay.Desktop: WPF viewmodels and composition root, lifetime, status and operator controls. No direct protocol/business logic mixed into views.
- Tests: DeckRelay.Core.Tests, Server.Tests and Adapter.ContractTests; real PowerPoint manual/hardware suite. Future engine adapters stay inside desktop_companion.

**Code quality.** Single responsibility, small cohesive units, consistent formatting, nullable C#, injected dependencies and typed Dart errors, async cancellation, deterministic test clocks. Test path mirrors module ownership. Use contract tests to keep v1 fixture semantics shared. Avoid cross-layer imports, hidden side effects, broad exception swallowing and stale sensitive cache. No arbitrary thresholds that encourage artificial file splitting.

**Decisions and documentation.** For cross-cutting change create ADR (context, options, decision, tradeoffs, test/migration), update feature module paths and dependency diagram in same PR. Three baseline ADRs cover monorepo, adapter isolation and secure local pairing. See docs/architecture/MODULAR_ARCHITECTURE.md for full tree and dependency direction; see docs/architecture/adr/README.md.

## 19 / Engineering handoff and CI gates

**Repository documentation hub.** docs/README.md points to technical spec, feature register, bug solutions, troubleshooting, architecture/ADRs, branching, documentation workflow, testing/release, and feature/bug/ADR templates. README and CLAUDE.md require these before code. Existing V1 product scope is unchanged by this documentation revision.

**Automated documentation check.** Run python3 scripts/check-docs.py from root. It verifies Markdown relative file links, unique feature IDs, doc/registry/index status and release agreement, planned test IDs, feature dependency references, required bug record sections and fixed/released evidence fields, and no nested Git repos. It validates structure, never actual runtime evidence. A failing checker blocks doc PR until corrected; do not bypass it. The included .github/workflows/docs-check.yml runs read-only on PR/main push with pinned checkout; no remote CI has yet run.

**App CI and tests.** Implement real Flutter analyze/test/build and Windows .NET build/test with fake adapter when scaffold exists; unique status checks. Match test cases to TC-F-NNN-NN and regression to BUG-NNNN. Preserve per-service independent builds and root scripts/build-all.ps1. Verify real COM and real Android LAN separately. Report blocked checks, no fake green passes or pretend release signing. Do not share confidential presentation content in issues/tests.

**Agent acceptance steps**
- Before writing code: read all V1.0 feature docs, resolve contract ambiguity and plan branch sequence; initialize both project folders, do not create another repo or add future features.
- Each branch: implement approved feature/bug only; tests and docs/registry/protocol/ADR as applicable; run checker, code tests and review.
- Before merge: confirmed behavior, module boundaries and security/privacy; regression and test evidence actual; review and checks. If repo not created yet, prepare local changes and describe unconfigured review protections.
- Before publication: all V1.0 feature acceptance gates complete, actual real-platform evidence, bug register and release notes honest, all license notices and holder verified, GitHub protection/security contact configured, versioned artifacts built and approved by maintainer. No automatic publishing.

**Deliverables.** Implementation source, two independent build paths and root build; updated feature docs, bug solutions, test evidence, ADRs, changelog and release status. Add user-facing instructions with actual screenshots when working apps exist. Continue later milestones only after scope approval.

**End of specification.** Revision 3.0 uses DeckRelay as the working name and adds documentation/engineering discipline; product release V1.0 and protocol v1 remain distinct. Keep both apps in the same public monorepo. The handoff contains plans and a local docs checker, not runnable application code or a published repo.
