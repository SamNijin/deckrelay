# Modular architecture and code conventions

The product uses one public monorepo with exactly two application folders. Avoid microservices, nested repositories and duplicated shared state. The layouts below show the actual modules.

## Dependency direction

```text
mobile_app
  UI (widgets) -> application (Riverpod controllers/use cases)
              -> domain (models, ports, pure rules)
  data (REST/WS/cache implementations) -> domain ports
  app composition root wires implementations into providers
              |
              | protocol/v1-examples.json (language-neutral contract)
              v
desktop_companion
  Desktop (WPF UI & composition) -> Core (domain, ports, coordinator)
                       |          ^
                       v          |
  Server (HTTP/WS/auth, DTOs) -----+
  PowerPoint (COM adapter) --------+ implements Core ports
  Mock (synthetic adapter) --------+
```

Flutter and C# share semantics, not source or host filesystem. Never reference .NET files from Dart, or Flutter internals from desktop. Core domain must not reference WPF, ASP.NET or Office COM. API DTO mapping separates protocol from internal types; adapter owns host-specific types. Compose dependencies through constructors/providers; no global mutable singleton state.

## Flutter layout (mobile_app/)

```text
lib/
  main.dart
  app/               # screen choice, theme
    composition/     # ports wired to implementations; tests override these
  core/
    network/         # pinned HTTPS/WSS transport, backoff
    security/        # credential, secure storage
    platform/        # clock, keeping the screen awake
  features/
    connection/      # F-003 pairing
    session/         # F-004, F-006, F-011 confirmed state, commands, reconnect
    preview/         # F-005 image cache
    presentation/    # F-010, F-013 modes and controls
    slide_picker/    # F-007
    notes/           # F-008
    timer/           # F-009
    settings/        # local preferences
  shared/widgets/
test/
  core/ features/ app/
  e2e/               # against the real .NET server
  support/           # fakes and fixtures
```

Each feature has domain/ (entities, pure rules, abstract repositories), data/ (DTO mapping, API/local repository implementations), application/ (controller/provider/use cases), and presentation/ (widgets/screens). Create only layers needed for its responsibility; do not create meaningless wrappers or empty layers. Domain knows neither Flutter widgets, Riverpod nor the network library. Presentation receives typed state and sends intentions; no networking or secret storage in widgets. Application owns pending/confirmed state, not duplicate state per screen. Data implements narrow domain ports; networking in core; reusable UI in shared.

**Cross-feature dependency rule:** connection supplies authenticated transport via a port; session supplies read-only state and command coordinator via public domain/application interfaces. Preview, notes, timer, slide picker and modes consume it; they do not import private internals or each other's state. Keep one session controller. Use immutable typed models, explicit error categories, injected clock/cache/transport for tests, and dispose subscriptions on session change/revoke.

## Desktop layout (desktop_companion/)

```text
DeckRelay.sln
src/
  DeckRelay.Desktop/       # WPF views & viewmodels, DI/lifetime
  DeckRelay.Core/
    Adapters/              # IPresentationAdapter, capabilities
    Session/               # authoritative snapshot, revision
    Navigation/            # eligible-slide & command policy
    Preview/               # cache ports, keys and priorities
    Notes/                 # content access policy
    Timer/                 # authoritative anchor
  DeckRelay.PowerPoint/
    Com/                   # STA dispatch, attach, COM lifetime
    Session/
    Navigation/
    Preview/
    Notes/
  DeckRelay.Mock/          # synthetic adapter only
  DeckRelay.DevHost/       # console host over the mock, not released (ADR-0005)
  DeckRelay.Server/
    Security/              # TLS, pairing, auth/revoke/rate limit
    Endpoints/             # REST DTOs and route handlers
    WebSockets/            # transport, validated command messages
    Serialization/
    PreviewStore/
tests/
  DeckRelay.Core.Tests/
  DeckRelay.Server.Tests/
  DeckRelay.Adapter.ContractTests/
  DeckRelay.PowerPoint.Tests/  # rules only; COM is checked manually
  DeckRelay.Desktop.Tests/     # view models
```

Core should be portable and free of WPF/COM dependencies. Server validates auth, parses/serializes transport and delegates state changes to Core; no direct COM calls in endpoints. Desktop creates adapter/server/coordinator, owns start/stop and viewmodel state; no business or network logic mixed into WPF views. PowerPoint owns one STA queue/message loop, reference lifetime, Office-busy handling and read-only preview/notes. Mock implements the same ports using explicit synthetic state. Use separate class libraries for meaningful boundaries rather than one huge service. Future adapter providers remain under desktop_companion/src; use capability flags rather than PowerPoint assumptions in core/client.

## Shared contract and quality

- protocol/v1-examples.json and specification define session, revision, capabilities, auth, command/ack and notes contract. Typed DTOs in both languages, strict required fields, ignore additive unknown capability fields safely, and explicit protocol version migration for breaking changes. Contract tests assert both languages accept the same fixture shape.
- Small cohesive classes/functions: one responsibility, clear names, explicit boundaries, no giant utility file, duplicated command handlers, speculative abstractions or utility "god class". Error-handling/logging policy is shared, not swallowed exceptions. Async work cancellable, UI thread not blocked.
- Dart format, flutter analyze, typed tests; C# nullable reference types, .editorconfig/format, compiler warnings reviewed, async CancellationToken and DI; lock versions. Prefer plain testable services over reflection/magic. Avoid hard-coded labels, addresses, tokens and secret defaults.
- Keep test structure adjacent to module identity; use TC-F-NNN-NN mapping in test names/comments/report. Unit test pure state and policy, fake adapter contract, API/WS integration, Flutter widget/integration, actual hardware manual checklist.
- For architectural changes, add ADR (context/options/decision/tradeoffs/migration/test impact), review dependency impact; update module diagram and feature docs. Do not break independent builds: Flutter Android compiles without .NET, Windows service builds without Flutter. Root script orchestrates, does not couple projects.

## Initial decisions

See [ADR index](adr/README.md). Update this page when a module moves.
