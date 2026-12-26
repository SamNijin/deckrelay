# Flutter mobile application

One application folder in the single DeckRelay monorepo. Initialize the Flutter Android project **inside this folder** with the compatible installed Flutter SDK. Do not initialize a Git repo or place the Windows project here.

Read the [root README](../README.md), [specification](../docs/technical-spec.md) sections 02, 05–10 and the [protocol fixtures](../protocol/v1-examples.json) before implementation.

## V1.0 scope

- QR certificate-pin pairing, secure credentials, real authenticated REST/WSS and reconnect.
- Waiting and presenter screens with confirmed current/previous/next previews, navigation and thumbnail jump picker.
- Presenter, clicker and teleprompter modes; opt-in plain-text notes in memory only, elapsed/countdown timer.
- Riverpod state, typed protocol models, capabilities, image cache, accessible error/loading states and orientation support.
- Unit, widget and integration tests using synthetic fixtures and desktop mock.

Future iOS/tablet, gesture/layout customization, collaboration, pointer, annotation and live video are roadmap items, not V1.0 scope. Update this README post-implementation with actual prerequisites, exact run/analyze/test/build commands, Android permissions, screenshots, app testing evidence and known limitations. Root build script orchestrates this and the desktop project.

This handoff folder contains no generated Flutter source yet.

## Engineering requirements

Use the [modular architecture](../docs/architecture/MODULAR_ARCHITECTURE.md), [feature register](../docs/features/README.md), [branching](../docs/development/BRANCHING_STRATEGY.md) and [documentation workflow](../docs/development/DOCUMENTATION_WORKFLOW.md). Tests map to TC-F-NNN-NN; update actual evidence in feature docs and log accepted public defects/verified solutions in [bug register](../docs/bugs/README.md). Run the root docs checker and service tests before PR.
