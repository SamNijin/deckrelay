import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../preview/presentation/slide_touch_surface.dart';
import '../../session/application/session_controller.dart';
import '../application/pointer_controller.dart';

/// Touching the slide here shows the pointer to the audience.
class PointerScreen extends ConsumerWidget {
  const PointerScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final view = ref.watch(sessionProvider);
    final pointing = ref.watch(pointerProvider);
    final pointer = ref.read(pointerProvider.notifier);
    final hint = !view.isLive
        ? 'Reconnecting. The pointer is off.'
        : view.state?.blackedOut ?? false
        ? 'The screen is black. Show the slide to use the pointer.'
        : !view.canPoint
        ? 'The pointer is not available now.'
        : pointing
        ? 'The audience sees the pointer.'
        : 'Touch the slide to show the pointer.';
    return Scaffold(
      appBar: AppBar(title: const Text('Pointer')),
      body: SafeArea(
        child: Padding(
          padding: const EdgeInsets.all(12),
          child: Column(
            children: [
              Semantics(
                liveRegion: true,
                child: Text(hint, textAlign: TextAlign.center),
              ),
              const SizedBox(height: 12),
              Expanded(
                child: SlideTouchSurface(
                  onStart: pointer.start,
                  onMove: pointer.move,
                  onEnd: pointer.stop,
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
