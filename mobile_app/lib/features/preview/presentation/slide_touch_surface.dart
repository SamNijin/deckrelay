import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../session/application/session_controller.dart';
import '../application/preview_providers.dart';

/// The confirmed slide as a touch surface. Places are shares of the slide's width and height, and
/// may lie outside 0 to 1 while a finger moves off the slide.
class SlideTouchSurface extends ConsumerWidget {
  const SlideTouchSurface({
    required this.onStart,
    required this.onMove,
    required this.onEnd,
    this.overlay,
    super.key,
  });

  final void Function(double x, double y) onStart;
  final void Function(double x, double y) onMove;
  final VoidCallback onEnd;

  /// Drawn above the slide, exactly as large as it.
  final Widget? overlay;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final state = ref.watch(sessionProvider.select((view) => view.state));
    final slideId = state?.currentSlideId;
    if (state == null || slideId == null) {
      return const SizedBox.shrink();
    }
    final image = ref.watch(
      previewProvider((
        sessionId: state.sessionId!,
        deckRevision: state.deckRevision,
        slideId: slideId,
      )),
    );
    return switch (image) {
      AsyncValue(:final value?) => _TouchArea(
        onStart: onStart,
        onMove: onMove,
        onEnd: onEnd,
        child: Stack(
          children: [
            Image.memory(
              value,
              gaplessPlayback: true,
              semanticLabel: 'Current slide ${state.currentDeckIndex}',
            ),
            if (overlay case final overlay?) Positioned.fill(child: overlay),
          ],
        ),
      ),
      AsyncValue(hasError: true) => const Center(
        child: Text('The slide image could not be loaded.'),
      ),
      _ => const Center(
        child: CircularProgressIndicator(semanticsLabel: 'Loading slide'),
      ),
    };
  }
}

/// Covers exactly the image, without the space around it.
class _TouchArea extends StatefulWidget {
  const _TouchArea({
    required this.onStart,
    required this.onMove,
    required this.onEnd,
    required this.child,
  });

  final void Function(double x, double y) onStart;
  final void Function(double x, double y) onMove;
  final VoidCallback onEnd;
  final Widget child;

  @override
  State<_TouchArea> createState() => _TouchAreaState();
}

class _TouchAreaState extends State<_TouchArea> {
  final GlobalKey _slideKey = GlobalKey();

  /// Only the first finger counts.
  int? _finger;

  void _handle(PointerEvent event, void Function(double x, double y) action) {
    final box = _slideKey.currentContext!.findRenderObject()! as RenderBox;
    final place = box.globalToLocal(event.position);
    if (!box.size.isEmpty) {
      action(place.dx / box.size.width, place.dy / box.size.height);
    }
  }

  void _end(PointerEvent event) {
    if (event.pointer == _finger) {
      _finger = null;
      widget.onEnd();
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
            _handle(event, widget.onStart);
          }
        },
        onPointerMove: (event) {
          if (event.pointer == _finger) {
            _handle(event, widget.onMove);
          }
        },
        onPointerUp: _end,
        onPointerCancel: _end,
        child: KeyedSubtree(key: _slideKey, child: widget.child),
      ),
    ),
  );
}
