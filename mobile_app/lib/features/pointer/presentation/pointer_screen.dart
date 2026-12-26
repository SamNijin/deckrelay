import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../preview/application/preview_providers.dart';
import '../../session/application/session_controller.dart';
import '../application/pointer_controller.dart';

/// The current slide as a touch surface. Touching it shows the pointer to the audience.
class PointerScreen extends ConsumerWidget {
  const PointerScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final view = ref.watch(sessionProvider);
    final pointing = ref.watch(pointerProvider);
    final state = view.state;
    final hint = !view.isLive
        ? 'Reconnecting. The pointer is off.'
        : state?.blackedOut ?? false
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
                child: state?.currentSlideId == null
                    ? const SizedBox.shrink()
                    : switch (ref.watch(
                        previewProvider((
                          sessionId: state!.sessionId!,
                          deckRevision: state.deckRevision,
                          slideId: state.currentSlideId!,
                        )),
                      )) {
                        AsyncValue(:final value?) => _TouchSurface(
                          image: Image.memory(
                            value,
                            gaplessPlayback: true,
                            semanticLabel:
                                'Current slide ${state.currentDeckIndex}',
                          ),
                        ),
                        AsyncValue(hasError: true) => const Center(
                          child: Text(
                            'The slide image could not be loaded, so the '
                            'pointer cannot be aimed.',
                          ),
                        ),
                        _ => const Center(
                          child: CircularProgressIndicator(
                            semanticsLabel: 'Loading slide',
                          ),
                        ),
                      },
              ),
            ],
          ),
        ),
      ),
    );
  }
}

/// Covers exactly the image, without the space around it, so shares of its size are shares of the
/// slide.
class _TouchSurface extends ConsumerStatefulWidget {
  const _TouchSurface({required this.image});

  final Widget image;

  @override
  ConsumerState<_TouchSurface> createState() => _TouchSurfaceState();
}

class _TouchSurfaceState extends ConsumerState<_TouchSurface> {
  final GlobalKey _imageKey = GlobalKey();

  /// The first finger points; others are ignored.
  int? _finger;

  void _handle(PointerEvent event, void Function(double x, double y) action) {
    final box = _imageKey.currentContext!.findRenderObject()! as RenderBox;
    final place = box.globalToLocal(event.position);
    if (!box.size.isEmpty) {
      action(place.dx / box.size.width, place.dy / box.size.height);
    }
  }

  void _end(PointerEvent event) {
    if (event.pointer == _finger) {
      _finger = null;
      ref.read(pointerProvider.notifier).stop();
    }
  }

  @override
  Widget build(BuildContext context) => SizedBox.expand(
    child: FittedBox(
      child: Listener(
        behavior: HitTestBehavior.opaque,
        onPointerDown: (event) {
          if (_finger == null) {
            _finger = event.pointer;
            _handle(event, ref.read(pointerProvider.notifier).start);
          }
        },
        onPointerMove: (event) {
          if (event.pointer == _finger) {
            _handle(event, ref.read(pointerProvider.notifier).move);
          }
        },
        onPointerUp: _end,
        onPointerCancel: _end,
        child: KeyedSubtree(key: _imageKey, child: widget.image),
      ),
    ),
  );
}
