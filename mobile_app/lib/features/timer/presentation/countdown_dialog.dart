import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../settings/application/settings_controller.dart';
import '../../settings/domain/settings.dart';

/// Sets the local countdown. It never affects the slideshow.
class CountdownDialog extends ConsumerStatefulWidget {
  const CountdownDialog({super.key});

  @override
  ConsumerState<CountdownDialog> createState() => _CountdownDialogState();
}

class _CountdownDialogState extends ConsumerState<CountdownDialog> {
  late final TextEditingController _minutes = TextEditingController(
    text: '${ref.read(settingsProvider).countdownMinutes ?? 30}',
  );
  String? _error;

  @override
  void dispose() {
    _minutes.dispose();
    super.dispose();
  }

  void _save() {
    final minutes = int.tryParse(_minutes.text);
    if (minutes == null ||
        minutes < 1 ||
        minutes > Settings.maxCountdownMinutes) {
      setState(() => _error = 'Enter 1 to ${Settings.maxCountdownMinutes}.');
      return;
    }
    _close(minutes);
  }

  void _close(int? minutes) {
    ref.read(settingsProvider.notifier).setCountdown(minutes);
    Navigator.of(context).pop();
  }

  @override
  Widget build(BuildContext context) => AlertDialog(
    title: const Text('Countdown'),
    scrollable: true,
    content: TextField(
      controller: _minutes,
      keyboardType: TextInputType.number,
      autofocus: true,
      onSubmitted: (_) => _save(),
      decoration: InputDecoration(labelText: 'Minutes', errorText: _error),
    ),
    actions: [
      TextButton(onPressed: () => _close(null), child: const Text('Turn off')),
      FilledButton(onPressed: _save, child: const Text('Set')),
    ],
  );
}
