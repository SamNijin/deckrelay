import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../application/connection_controller.dart';

/// Pairing without a camera. The fingerprint is required, so this is as strict as the QR code.
class ManualPairingScreen extends ConsumerStatefulWidget {
  const ManualPairingScreen({super.key});

  @override
  ConsumerState<ManualPairingScreen> createState() =>
      _ManualPairingScreenState();
}

class _ManualPairingScreenState extends ConsumerState<ManualPairingScreen> {
  final _address = TextEditingController(text: 'https://');
  final _fingerprint = TextEditingController();
  final _code = TextEditingController();

  @override
  void dispose() {
    _address.dispose();
    _fingerprint.dispose();
    _code.dispose();
    super.dispose();
  }

  void _submit() {
    unawaited(
      ref
          .read(connectionProvider.notifier)
          .pairManually(
            address: _address.text,
            fingerprint: _fingerprint.text,
            code: _code.text,
          ),
    );
    // Progress and errors appear on the connect screen.
    Navigator.of(context).pop();
  }

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(title: const Text('Enter details')),
    body: SafeArea(
      child: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          const Text(
            'Open Pair manually in DeckRelay on your computer and copy the '
            'three values exactly. The fingerprint proves that you reach the '
            'right computer.',
          ),
          const SizedBox(height: 16),
          _field(_address, 'Address', TextInputType.url),
          _field(_fingerprint, 'Fingerprint', TextInputType.text, lines: 3),
          _field(_code, 'Code', TextInputType.visiblePassword),
          FilledButton(onPressed: _submit, child: const Text('Pair')),
        ],
      ),
    ),
  );

  Widget _field(
    TextEditingController controller,
    String label,
    TextInputType type, {
    int lines = 1,
  }) => Padding(
    padding: const EdgeInsets.only(bottom: 16),
    child: TextField(
      controller: controller,
      decoration: InputDecoration(labelText: label),
      keyboardType: type,
      minLines: 1,
      maxLines: lines,
      autocorrect: false,
      enableSuggestions: false,
    ),
  );
}
