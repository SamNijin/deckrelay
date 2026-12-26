import 'dart:async';

import 'package:camera/camera.dart';
import 'package:flutter/foundation.dart';
import 'package:flutter/material.dart';

import '../../../shared/widgets/message_view.dart';
import '../domain/qr_decoder.dart';

/// Returns the text of the first QR code it sees. The camera runs only while this screen is open,
/// and frames are decoded on the device and then dropped.
class ScanScreen extends StatefulWidget {
  const ScanScreen({super.key});

  @override
  State<ScanScreen> createState() => _ScanScreenState();
}

class _ScanScreenState extends State<ScanScreen> with WidgetsBindingObserver {
  CameraController? _camera;
  String? _error;
  bool _opening = false;
  bool _decoding = false;
  bool _done = false;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
    unawaited(_open());
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    if (state == AppLifecycleState.resumed) {
      if (_camera == null) unawaited(_open());
    } else if (state == AppLifecycleState.paused) {
      unawaited(_close());
    }
  }

  @override
  void dispose() {
    WidgetsBinding.instance.removeObserver(this);
    unawaited(_camera?.dispose());
    super.dispose();
  }

  Future<void> _open() async {
    if (_opening) return;
    _opening = true;
    CameraController? camera;
    try {
      final cameras = await availableCameras();
      final description =
          cameras
              .where((c) => c.lensDirection == CameraLensDirection.back)
              .firstOrNull ??
          cameras.firstOrNull;
      if (description == null) throw CameraException('noCamera', null);
      camera = CameraController(
        description,
        ResolutionPreset.high,
        enableAudio: false,
        imageFormatGroup: ImageFormatGroup.yuv420,
      );
      await camera.initialize();
      await camera.startImageStream(_onFrame);
      final state = WidgetsBinding.instance.lifecycleState;
      if (!mounted || state == AppLifecycleState.paused) {
        await camera.dispose();
        return;
      }
      setState(() {
        _camera = camera;
        _error = null;
      });
    } on Exception catch (error) {
      await camera?.dispose();
      if (!mounted) return;
      final denied =
          error is CameraException &&
          error.code.startsWith('CameraAccessDenied');
      setState(
        () => _error = denied
            ? 'DeckRelay uses the camera only to read the pairing code. '
                  'Allow it in the system settings, or go back and enter the '
                  'details manually.'
            : 'Go back and enter the details manually.',
      );
    } finally {
      _opening = false;
    }
  }

  Future<void> _close() async {
    final camera = _camera;
    if (camera == null) return;
    setState(() => _camera = null);
    await camera.dispose();
  }

  Future<void> _onFrame(CameraImage image) async {
    // One frame at a time: anything that arrives meanwhile is dropped, not queued.
    if (_done || _decoding || !mounted) return;
    _decoding = true;
    try {
      final luma = image.planes.first;
      final text = await compute(
        decodeQr,
        LumaFrame(
          bytes: luma.bytes,
          width: image.width,
          height: image.height,
          rowStride: luma.bytesPerRow,
        ),
      );
      if (text != null && !_done && mounted) {
        _done = true;
        Navigator.of(context).pop(text);
      }
    } finally {
      _decoding = false;
    }
  }

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(title: const Text('Scan code')),
    body: SafeArea(
      child: Column(
        children: [
          Expanded(child: _viewfinder()),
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

  Widget _viewfinder() {
    final error = _error;
    if (error != null) {
      return MessageView(
        icon: Icons.no_photography,
        title: 'Camera not available',
        message: error,
      );
    }
    final camera = _camera;
    if (camera == null) {
      return const Center(child: CircularProgressIndicator());
    }
    return Center(child: CameraPreview(camera));
  }
}
