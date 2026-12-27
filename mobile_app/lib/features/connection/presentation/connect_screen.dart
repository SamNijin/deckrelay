import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../shared/widgets/message_view.dart';
import '../application/connection_controller.dart';
import 'manual_pairing_screen.dart';
import 'scan_screen.dart';

class ConnectScreen extends ConsumerWidget {
  const ConnectScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final connection = ref.watch(connectionProvider).value;
    final isPairing = connection?.isPairing ?? false;
    return Scaffold(
      appBar: AppBar(
        title: const Text('DeckRelay'),
        actions: [
          IconButton(
            onPressed: () =>
                showLicensePage(context: context, applicationName: 'DeckRelay'),
            icon: const Icon(Icons.info_outline),
            tooltip: 'Licenses',
          ),
        ],
      ),
      body: SafeArea(
        child: MessageView(
          icon: Icons.cast_connected,
          showLogo: true,
          title: isPairing ? 'Pairing…' : 'Connect to your computer',
          message:
              connection?.notice ??
              'Start the connection in DeckRelay on your computer, then scan '
                  'the code it shows. Both devices must use the same Wi-Fi.',
          busy: isPairing,
          actions: [
            FilledButton.icon(
              onPressed: isPairing ? null : () => _scan(context, ref),
              icon: const Icon(Icons.qr_code_scanner),
              label: const Text('Scan code'),
            ),
            TextButton(
              onPressed: isPairing
                  ? null
                  : () => Navigator.of(context).push(
                      MaterialPageRoute<void>(
                        builder: (_) => const ManualPairingScreen(),
                      ),
                    ),
              child: const Text('Enter details manually'),
            ),
          ],
        ),
      ),
    );
  }

  Future<void> _scan(BuildContext context, WidgetRef ref) async {
    final text = await Navigator.of(
      context,
    ).push(MaterialPageRoute<String>(builder: (_) => const ScanScreen()));
    if (text != null) {
      unawaited(ref.read(connectionProvider.notifier).pairWithQr(text));
    }
  }
}
