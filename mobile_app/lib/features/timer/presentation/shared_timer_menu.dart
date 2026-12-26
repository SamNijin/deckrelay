import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../session/application/session_controller.dart';
import '../../session/domain/session_view.dart';
import 'countdown_dialog.dart';

/// Menu entries that change the timer on every device. Empty unless this phone may do that.
List<PopupMenuEntry<VoidCallback>> sharedTimerItems(
  BuildContext context,
  WidgetRef ref,
) {
  final view = ref.read(sessionProvider);
  final timer = view.state?.sharedTimer;
  if (timer == null || !view.canChangeTimer) {
    return const [];
  }
  // Sends what the label says, even if the timer changed while the menu was open.
  void send(PresenterAction action, {int? minutes}) => unawaited(
    ref.read(sessionProvider.notifier).send(action, minutes: minutes),
  );
  return [
    const PopupMenuDivider(),
    PopupMenuItem(
      value: () => unawaited(
        showDialog<void>(
          context: context,
          builder: (_) => CountdownDialog(
            title: 'Countdown on all devices',
            minutes: timer.minutes,
            onChanged: (minutes) =>
                send(PresenterAction.timerSet, minutes: minutes),
          ),
        ),
      ),
      child: const Text('Countdown on all devices…'),
    ),
    PopupMenuItem(
      value: () => send(
        timer.running
            ? PresenterAction.timerPause
            : PresenterAction.timerResume,
      ),
      child: Text(timer.running ? 'Pause timer' : 'Resume timer'),
    ),
    PopupMenuItem(
      value: () => unawaited(
        _confirmReset(context, () => send(PresenterAction.timerReset)),
      ),
      child: const Text('Reset timer…'),
    ),
    const PopupMenuDivider(),
  ];
}

/// The time so far cannot be restored, so a slip of the finger must not lose it.
Future<void> _confirmReset(BuildContext context, VoidCallback reset) async {
  final confirmed = await showDialog<bool>(
    context: context,
    builder: (context) => AlertDialog(
      title: const Text('Reset timer?'),
      content: const Text('It starts again from zero on all devices.'),
      scrollable: true,
      actions: [
        TextButton(
          onPressed: () => Navigator.of(context).pop(false),
          child: const Text('Cancel'),
        ),
        FilledButton(
          onPressed: () => Navigator.of(context).pop(true),
          child: const Text('Reset'),
        ),
      ],
    ),
  );
  if (confirmed ?? false) {
    reset();
  }
}
