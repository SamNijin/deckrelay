import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/theme.dart';
import '../../session/application/session_controller.dart';
import '../../session/domain/session_view.dart';

/// Previous and Next for every mode. Disabled at the ends, while a command is pending and whenever
/// the state is not confirmed.
class NavigationControls extends ConsumerWidget {
  const NavigationControls({
    this.fill = false,
    this.axis = Axis.horizontal,
    super.key,
  });

  /// Fills the available space, for use without looking.
  final bool fill;

  /// Vertical puts Next, the more frequent action, at the bottom.
  final Axis axis;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final view = ref.watch(sessionProvider);
    final controller = ref.read(sessionProvider.notifier);
    final previous = _button(
      icon: Icons.arrow_back,
      label: 'Previous',
      onPressed: view.canGoPrevious
          ? () => unawaited(controller.navigate(NavigationAction.previous))
          : null,
      filled: false,
    );
    final next = _button(
      icon: Icons.arrow_forward,
      label: 'Next',
      onPressed: view.canGoNext
          ? () => unawaited(controller.navigate(NavigationAction.next))
          : null,
      filled: true,
    );
    final buttons = Flex(
      direction: axis,
      crossAxisAlignment: fill
          ? CrossAxisAlignment.stretch
          : CrossAxisAlignment.center,
      children: [
        Expanded(child: previous),
        const SizedBox.square(dimension: 12),
        Expanded(flex: fill ? 2 : 1, child: next),
      ],
    );
    return Column(
      mainAxisSize: MainAxisSize.min,
      children: [
        // Reserves its height, so the buttons do not move when a command starts.
        SizedBox(
          height: 4,
          child: view.pending == null
              ? null
              : const LinearProgressIndicator(
                  semanticsLabel: 'Waiting for the computer',
                ),
        ),
        const SizedBox(height: 4),
        if (fill) Expanded(child: buttons) else buttons,
      ],
    );
  }

  Widget _button({
    required IconData icon,
    required String label,
    required VoidCallback? onPressed,
    required bool filled,
  }) {
    final content = FittedBox(
      fit: BoxFit.scaleDown,
      child: Padding(
        padding: const EdgeInsets.symmetric(vertical: 12),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Icon(icon, size: fill ? 72 : 28),
            Text(label, style: TextStyle(fontSize: fill ? 28 : 18)),
          ],
        ),
      ),
    );
    return ConstrainedBox(
      constraints: const BoxConstraints(minHeight: minTouchTarget),
      child: filled
          ? FilledButton(onPressed: onPressed, child: content)
          : OutlinedButton(onPressed: onPressed, child: content),
    );
  }
}
