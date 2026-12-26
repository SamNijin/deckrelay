import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../application/timer_provider.dart';
import '../domain/presentation_timer.dart';

/// Elapsed time and the optional countdown. Overtime is written out, not only colored.
class TimerLabel extends ConsumerWidget {
  const TimerLabel({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final reading = ref.watch(timerProvider);
    if (reading == null) {
      return const SizedBox.shrink();
    }
    final theme = Theme.of(context);
    final remaining = reading.remaining;
    return Wrap(
      spacing: 16,
      children: [
        Text(
          '${reading.sinceAttachment ? 'Since attachment' : 'Elapsed'} '
          '${formatDuration(reading.elapsed)}'
          '${reading.paused ? ', paused' : ''}',
          style: theme.textTheme.titleMedium,
        ),
        if (remaining != null)
          Text(
            '${reading.isOvertime ? 'Overtime' : 'Left'} '
            '${formatDuration(remaining)}',
            style: theme.textTheme.titleMedium?.copyWith(
              color: reading.isOvertime ? theme.colorScheme.error : null,
              fontWeight: reading.isOvertime ? FontWeight.bold : null,
            ),
          ),
      ],
    );
  }
}
