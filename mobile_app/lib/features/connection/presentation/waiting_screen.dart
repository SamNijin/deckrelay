import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../shared/widgets/message_view.dart';
import '../../session/application/session_controller.dart';
import '../../session/domain/session_state.dart';
import '../../session/domain/session_view.dart';
import '../application/connection_controller.dart';

/// Paired, but there is no slideshow to control.
class WaitingScreen extends ConsumerWidget {
  const WaitingScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final view = ref.watch(sessionProvider);
    final hostName = ref.watch(
      connectionProvider.select((state) => state.value?.credential?.hostName),
    );
    final (icon, title, message) = _describe(view);
    return Scaffold(
      appBar: AppBar(title: Text(hostName ?? 'DeckRelay')),
      body: SafeArea(
        child: MessageView(
          icon: icon,
          title: title,
          message: message,
          busy:
              view.link == LinkStatus.connecting ||
              view.link == LinkStatus.reconnecting,
          actions: [
            if (view.link == LinkStatus.replaced)
              FilledButton(
                onPressed: ref.read(sessionProvider.notifier).reconnect,
                child: const Text('Use this connection'),
              ),
            OutlinedButton(
              onPressed: () =>
                  unawaited(ref.read(connectionProvider.notifier).disconnect()),
              child: const Text('Disconnect'),
            ),
          ],
        ),
      ),
    );
  }

  static (IconData, String, String) _describe(SessionView view) =>
      switch (view.link) {
        LinkStatus.connecting => (
          Icons.wifi_find,
          'Connecting…',
          'Reaching your computer.',
        ),
        LinkStatus.reconnecting => (
          Icons.wifi_off,
          'Reconnecting…',
          'The computer cannot be reached. Check that both devices use the '
              'same Wi-Fi and that the connection is started.',
        ),
        LinkStatus.replaced => (
          Icons.devices,
          'Connected elsewhere',
          'Another DeckRelay connection from this phone is active.',
        ),
        LinkStatus.live => _describeHost(view.state),
      };

  static (IconData, String, String) _describeHost(SessionState? state) =>
      switch ((state?.status, state?.reason)) {
        (SessionStatus.unsupported, final reason) => (
          Icons.block,
          'This slideshow cannot be controlled',
          switch (reason) {
            'custom_show' =>
              'Custom shows are not supported. Start the full '
                  'slideshow on your computer.',
            'slide_range' =>
              'The show is limited to some slides. Set it to show all slides '
                  'on your computer.',
            'multiple_shows' =>
              'More than one slideshow is running. Close all but one.',
            'end_of_show' => 'The slideshow has reached its end screen.',
            'current_slide_hidden' =>
              'A hidden slide is showing. Move to a visible slide on your '
                  'computer to continue.',
            _ => 'Start a standard slideshow on your computer.',
          },
        ),
        (SessionStatus.unavailable, 'presentation_app_busy') => (
          Icons.hourglass_empty,
          'PowerPoint is busy',
          'Close any open dialog in PowerPoint on your computer.',
        ),
        (SessionStatus.unavailable, 'presentation_app_not_installed') => (
          Icons.error_outline,
          'PowerPoint is not installed',
          'DeckRelay needs desktop PowerPoint on your computer.',
        ),
        (SessionStatus.unavailable, 'presentation_app_not_connected') => (
          Icons.link_off,
          'PowerPoint is open but not connected',
          'On your computer, click another window once. If that does not '
              'help, start PowerPoint and DeckRelay normally, not as '
              'administrator.',
        ),
        (SessionStatus.unavailable, 'presentation_app_unreachable') => (
          Icons.sync_problem,
          'PowerPoint is not answering',
          'Close any open dialog in PowerPoint on your computer. If that does '
              'not help, see Activity in the DeckRelay window.',
        ),
        (SessionStatus.unavailable, _) => (
          Icons.power_settings_new,
          'PowerPoint is not running',
          'Open your presentation in PowerPoint on your computer.',
        ),
        _ => (
          Icons.slideshow,
          'Ready',
          'Open a presentation on your computer and press F5 to start. '
              'Controls appear here automatically.',
        ),
      };
}
