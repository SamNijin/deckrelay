import 'package:flutter/material.dart';
import 'package:mobile_scanner/mobile_scanner.dart';

import '../../../shared/widgets/message_view.dart';

/// Returns the text of the first QR code it sees. The camera runs only while this screen is open.
class ScanScreen extends StatefulWidget {
  const ScanScreen({super.key});

  @override
  State<ScanScreen> createState() => _ScanScreenState();
}

class _ScanScreenState extends State<ScanScreen> {
  bool _done = false;

  void _onDetect(BarcodeCapture capture) {
    final text = capture.barcodes.firstOrNull?.rawValue;
    if (!_done && text != null) {
      _done = true;
      Navigator.of(context).pop(text);
    }
  }

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(title: const Text('Scan code')),
    body: SafeArea(
      child: Column(
        children: [
          Expanded(
            child: MobileScanner(
              onDetect: _onDetect,
              errorBuilder: (context, error) => MessageView(
                icon: Icons.no_photography,
                title: 'Camera not available',
                message:
                    error.errorCode == MobileScannerErrorCode.permissionDenied
                    ? 'DeckRelay uses the camera only to read the pairing '
                          'code. Allow it in the system settings, or go back '
                          'and enter the details manually.'
                    : 'Go back and enter the details manually.',
              ),
            ),
          ),
          const Padding(
            padding: EdgeInsets.all(16),
            child: Text(
              'Point the camera at the code on your computer.',
              textAlign: TextAlign.center,
            ),
          ),
        ],
      ),
    ),
  );
}
