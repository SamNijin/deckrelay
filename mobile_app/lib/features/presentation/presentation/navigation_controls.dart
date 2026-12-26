import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/theme.dart';
import '../../session/application/session_controller.dart';
import '../../session/domain/session_view.dart';

/// Previous and Next for every mode, or a hint for viewers. Disabled at the ends, while a command is pending and whenever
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
    if (view.state?.isViewer ?? false) {
      return const _ViewerHint();
    }
    final controller = ref.read(sessionProvider.notifier);
    final previous = _button(
      icon: Icons.arrow_back,
      label: 'Previous',
      onPressed: view.canGoPrevious
          ? () => unawaited(controller.send(PresenterAction.previous))
          : null,
      filled: false,
    );
    final next = _button(
      icon: Icons.arrow_forward,
      label: 'Next',
      onPressed: view.canGoNext
          ? () => unawaited(controller.send(PresenterAction.next))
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

/// Takes the place of the buttons, so a viewer does not wonder why they are off. The text has a
/// limited height, because enlarged text must not push the slide or the notes away.
class _ViewerHint extends ConsumerWidget {
  const _ViewerHint();

  static const _maxTextHeight = 88.0;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final view = ref.watch(sessionProvider);
    final theme = Theme.of(context).textTheme;
    final number = view.state?.deviceNumber;
    final asked = view.state?.controlRequested ?? false;
    return Column(
      mainAxisSize: MainAxisSize.min,
      mainAxisAlignment: MainAxisAlignment.center,
      children: [
        ConstrainedBox(
          constraints: const BoxConstraints(maxHeight: _maxTextHeight),
          child: SingleChildScrollView(
            child: Semantics(
              liveRegion: true,
              child: Column(
                children: [
                  Text(
                    'Viewing only',
                    textAlign: TextAlign.center,
                    style: theme.titleMedium?.copyWith(
                      fontWeight: FontWeight.bold,
                    ),
                  ),
                  Text(
                    '${number == null ? '' : 'This is device $number. '}'
                    'Another device controls the slideshow.',
                    textAlign: TextAlign.center,
                    style: theme.bodyMedium,
                  ),
                ],
              ),
            ),
          ),
        ),
        const SizedBox(height: 4),
        SizedBox(
          height: minTouchTarget,
          child: OutlinedButton(
            onPressed: view.canAskForControl
                ? ref.read(sessionProvider.notifier).askForControl
                : null,
            child: FittedBox(
              fit: BoxFit.scaleDown,
              child: Text(asked ? 'Asked for control' : 'Ask for control'),
            ),
          ),
        ),
      ],
    );
  }
}
