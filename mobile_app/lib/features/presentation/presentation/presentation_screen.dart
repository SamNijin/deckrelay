import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../annotations/presentation/drawing_screen.dart';
import '../../connection/application/connection_controller.dart';
import '../../notes/presentation/notes_panel.dart';
import '../../pointer/presentation/pointer_screen.dart';
import '../../session/application/session_controller.dart';
import '../../settings/application/settings_controller.dart';
import '../../settings/domain/settings.dart';
import '../../slide_picker/presentation/slide_picker_screen.dart';
import '../../timer/presentation/countdown_dialog.dart';
import '../../timer/presentation/shared_timer_menu.dart';
import 'blackout_controls.dart';
import 'navigation_controls.dart';
import 'presenter_view.dart';
import 'session_status_bar.dart';

/// Shell of all three modes. Status and controls stay in place; only the middle changes, so
/// switching modes never touches the session or a pending command.
class PresentationScreen extends ConsumerWidget {
  const PresentationScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    ref.listen(sessionProvider.select((view) => view.notice), (_, notice) {
      if (notice != null) {
        ScaffoldMessenger.of(context)
          ..hideCurrentSnackBar()
          ..showSnackBar(SnackBar(content: Text(notice)));
        ref.read(sessionProvider.notifier).noticeShown();
      }
    });
    final deckName = ref.watch(
      sessionProvider.select((view) => view.state?.presentationName),
    );
    final mode = ref.watch(settingsProvider.select((value) => value.mode));
    return Scaffold(
      appBar: AppBar(
        title: Text(deckName ?? 'Slideshow'),
        actions: [
          const BlackoutButton(),
          IconButton(
            onPressed: () => _openPicker(context),
            tooltip: 'Change slide',
            icon: const Icon(Icons.grid_view),
          ),
          _MoreMenu(mode: mode),
        ],
      ),
      body: SafeArea(
        child: Padding(
          padding: const EdgeInsets.fromLTRB(16, 0, 16, 12),
          child: _ModeLayout(mode),
        ),
      ),
    );
  }

  static void _openPicker(BuildContext context) => unawaited(
    Navigator.of(
      context,
    ).push(MaterialPageRoute<void>(builder: (_) => const SlidePickerScreen())),
  );
}

/// Keeps the controls full size on every screen. Tall screens stack status, content and controls;
/// short landscape screens put the controls beside the content.
class _ModeLayout extends StatelessWidget {
  const _ModeLayout(this.mode);

  static const _shortHeight = 480.0;
  static const _maxStatusShare = 0.3;

  final PresentationMode mode;

  @override
  Widget build(BuildContext context) => LayoutBuilder(
    builder: (context, constraints) {
      final height = constraints.maxHeight;
      final isShort = height < _shortHeight && constraints.maxWidth > height;
      final content = switch (mode) {
        PresentationMode.presenter => const PresenterView(),
        PresentationMode.teleprompter => const NotesPanel(),
        PresentationMode.clicker => null,
      };
      if (isShort) {
        return Row(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Expanded(
              flex: content == null ? 1 : 2,
              child: SingleChildScrollView(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    const SessionStatusBar(),
                    if (content != null) ...[
                      const SizedBox(height: 8),
                      SizedBox(height: height, child: content),
                    ],
                  ],
                ),
              ),
            ),
            const SizedBox(width: 12),
            Expanded(
              flex: content == null ? 3 : 1,
              child: NavigationControls(
                fill: true,
                axis: content == null ? Axis.horizontal : Axis.vertical,
              ),
            ),
          ],
        );
      }
      return Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          ConstrainedBox(
            constraints: BoxConstraints(maxHeight: height * _maxStatusShare),
            child: const SingleChildScrollView(child: SessionStatusBar()),
          ),
          const SizedBox(height: 8),
          if (content == null)
            const Expanded(child: NavigationControls(fill: true))
          else ...[
            Expanded(child: content),
            const SizedBox(height: 12),
            const NavigationControls(),
          ],
        ],
      );
    },
  );
}

class _MoreMenu extends ConsumerWidget {
  const _MoreMenu({required this.mode});

  final PresentationMode mode;

  static const _modes = {
    PresentationMode.presenter: 'Presenter mode',
    PresentationMode.clicker: 'Clicker mode',
    PresentationMode.teleprompter: 'Teleprompter mode',
  };

  static void _setCountdown(BuildContext context, WidgetRef ref) => unawaited(
    showDialog<void>(
      context: context,
      builder: (_) => CountdownDialog(
        title: 'Countdown on this phone',
        minutes: ref.read(settingsProvider).countdownMinutes,
        onChanged: ref.read(settingsProvider.notifier).setCountdown,
      ),
    ),
  );

  @override
  Widget build(
    BuildContext context,
    WidgetRef ref,
  ) => PopupMenuButton<VoidCallback>(
    tooltip: 'Modes and options',
    onSelected: (action) => action(),
    itemBuilder: (_) => [
      for (final MapEntry(key: option, value: label) in _modes.entries)
        CheckedPopupMenuItem(
          checked: option == mode,
          value: () => ref.read(settingsProvider.notifier).setMode(option),
          child: Text(label),
        ),
      const PopupMenuDivider(),
      PopupMenuItem(
        value: () => _setCountdown(context, ref),
        child: const Text('Countdown on this phone…'),
      ),
      ...sharedTimerItems(context, ref),
      if (ref.read(sessionProvider).canPoint)
        PopupMenuItem(
          value: () => unawaited(
            Navigator.of(context).push(
              MaterialPageRoute<void>(builder: (_) => const PointerScreen()),
            ),
          ),
          child: const Text('Pointer…'),
        ),
      if (ref.read(sessionProvider).mayDraw)
        PopupMenuItem(
          value: () => unawaited(
            Navigator.of(context).push(
              MaterialPageRoute<void>(builder: (_) => const DrawingScreen()),
            ),
          ),
          child: const Text('Draw…'),
        ),
      PopupMenuItem(
        value: () =>
            unawaited(ref.read(connectionProvider.notifier).disconnect()),
        child: const Text('Disconnect'),
      ),
    ],
  );
}
