import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../session/application/session_controller.dart';

/// Hides the slide from the audience and brings it back. It sits in the title bar, so the way back
/// is always visible. Absent when the host cannot do it.
class BlackoutButton extends ConsumerWidget {
  const BlackoutButton({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final view = ref.watch(sessionProvider);
    final state = view.state;
    if (state == null || !state.capabilities.blackout) {
      return const SizedBox.shrink();
    }
    // Sends what the label says. A toggle could do the opposite if the PC changed it meanwhile.
    final blackout = !state.blackedOut;
    final onPressed = view.canSetBlackout
        ? () => unawaited(
            ref.read(sessionProvider.notifier).setBlackout(blackout: blackout),
          )
        : null;
    return blackout
        ? IconButton(
            onPressed: onPressed,
            tooltip: 'Make screen black',
            icon: const Icon(Icons.visibility_off),
          )
        : IconButton.filled(
            onPressed: onPressed,
            tooltip: 'Show slide',
            icon: const Icon(Icons.visibility),
          );
  }
}
