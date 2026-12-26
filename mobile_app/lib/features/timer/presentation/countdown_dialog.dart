import 'package:flutter/material.dart';

import '../../settings/domain/settings.dart';

/// Asks for a planned length in minutes. It never affects the slideshow.
class CountdownDialog extends StatefulWidget {
  const CountdownDialog({
    required this.title,
    required this.minutes,
    required this.onChanged,
    super.key,
  });

  final String title;
  final int? minutes;

  /// Gets null when the countdown is turned off.
  final void Function(int? minutes) onChanged;

  @override
  State<CountdownDialog> createState() => _CountdownDialogState();
}

class _CountdownDialogState extends State<CountdownDialog> {
  late final TextEditingController _minutes = TextEditingController(
    text: '${widget.minutes ?? 30}',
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
    Navigator.of(context).pop();
    widget.onChanged(minutes);
  }

  @override
  Widget build(BuildContext context) => AlertDialog(
    title: Text(widget.title),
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
