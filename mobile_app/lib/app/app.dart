import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../features/connection/application/connection_controller.dart';
import '../features/connection/presentation/connect_screen.dart';
import '../features/connection/presentation/waiting_screen.dart';
import '../features/presentation/presentation/presentation_screen.dart';
import '../features/preview/application/deck_loader.dart';
import '../features/preview/application/preview_providers.dart';
import '../features/session/application/session_controller.dart';
import 'composition/ports.dart';
import 'theme.dart';

class DeckRelayApp extends StatelessWidget {
  const DeckRelayApp({super.key});

  @override
  Widget build(BuildContext context) => MaterialApp(
    title: 'DeckRelay',
    theme: buildTheme(Brightness.light),
    darkTheme: buildTheme(Brightness.dark),
    home: const _Home(),
  );
}

/// Shows the screen that matches the pairing and the confirmed state, and owns app-wide effects.
class _Home extends ConsumerStatefulWidget {
  const _Home();

  @override
  ConsumerState<_Home> createState() => _HomeState();
}

class _HomeState extends ConsumerState<_Home> {
  late final AppLifecycleListener _lifecycle;

  @override
  void initState() {
    super.initState();
    _lifecycle = AppLifecycleListener(
      onResume: () => unawaited(ref.read(sessionProvider.notifier).resume()),
    );
  }

  @override
  void dispose() {
    _lifecycle.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    ref
      ..watch(previewCacheProvider)
      ..watch(deckLoaderProvider);
    ref.listen(
      sessionProvider.select(
        (view) => view.isLive && (view.state?.isPresenting ?? false),
      ),
      (_, presenting) =>
          unawaited(ref.read(screenAwakeProvider).set(enabled: presenting)),
    );
    // Screens pushed for one pairing, such as the picker, must not outlive it.
    ref.listen(
      connectionProvider.select((state) => state.value?.credential),
      (_, _) => Navigator.of(context).popUntil((route) => route.isFirst),
    );

    final connection = ref.watch(connectionProvider);
    final isPresenting = ref.watch(
      sessionProvider.select((view) => view.state?.isPresenting ?? false),
    );
    return switch (connection) {
      AsyncValue(value: null, hasError: false) => const Scaffold(
        body: Center(child: CircularProgressIndicator()),
      ),
      AsyncValue(value: PairingState(credential: _?)) =>
        isPresenting ? const PresentationScreen() : const WaitingScreen(),
      _ => const ConnectScreen(),
    };
  }
}
