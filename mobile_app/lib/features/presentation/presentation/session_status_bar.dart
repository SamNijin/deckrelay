import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../session/application/session_controller.dart';
import '../../session/domain/session_view.dart';
import '../../timer/presentation/timer_label.dart';

/// Slide position, link state and time. Wraps instead of truncating when text is enlarged.
class SessionStatusBar extends ConsumerWidget {
  const SessionStatusBar({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final view = ref.watch(sessionProvider);
    final state = view.state;
    final theme = Theme.of(context);
    return Wrap(
      spacing: 16,
      runSpacing: 4,
      crossAxisAlignment: WrapCrossAlignment.center,
      children: [
        // First, because it explains why the slide buttons are off.
        if (state != null && state.blackedOut)
          Semantics(
            liveRegion: true,
            child: Text(
              'The screen is black',
              style: theme.textTheme.titleMedium?.copyWith(
                fontWeight: FontWeight.bold,
              ),
            ),
          ),
        if (state != null)
          Semantics(
            liveRegion: true,
            child: Text(
              'Slide ${state.currentDeckIndex}, '
              '${state.currentOrder} of ${state.totalVisibleSlides} visible',
              style: theme.textTheme.titleMedium,
            ),
          ),
        const TimerLabel(),
        _LinkBadge(view.link),
        if (view.link == LinkStatus.replaced)
          TextButton(
            onPressed: ref.read(sessionProvider.notifier).reconnect,
            child: const Text('Use this connection'),
          ),
      ],
    );
  }
}

/// States the link in words and with an icon, so it does not depend on color.
class _LinkBadge extends StatelessWidget {
  const _LinkBadge(this.link);

  final LinkStatus link;

  @override
  Widget build(BuildContext context) {
    final colors = Theme.of(context).colorScheme;
    final live = link == LinkStatus.live;
    final color = live ? colors.primary : colors.error;
    return Semantics(
      liveRegion: true,
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          Icon(live ? Icons.wifi : Icons.wifi_off, size: 18, color: color),
          const SizedBox(width: 6),
          Flexible(
            child: Text(switch (link) {
              LinkStatus.live => 'Connected',
              LinkStatus.replaced => 'Connected elsewhere, not current',
              _ => 'Reconnecting, not current',
            }, style: TextStyle(color: color, fontWeight: FontWeight.w600)),
          ),
        ],
      ),
    );
  }
}
