import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../preview/presentation/slide_touch_surface.dart';
import '../../session/application/session_controller.dart';
import '../application/drawing_controller.dart';
import '../domain/stroke.dart';

const _colors = {
  StrokeColor.red: Color(0xFFFF0000),
  StrokeColor.blue: Color(0xFF1E90FF),
  StrokeColor.green: Color(0xFF32CD32),
  StrokeColor.yellow: Color(0xFFFFD700),
};

/// Draws above the slide. The presentation itself never changes.
class DrawingScreen extends ConsumerStatefulWidget {
  const DrawingScreen({super.key});

  @override
  ConsumerState<DrawingScreen> createState() => _DrawingScreenState();
}

class _DrawingScreenState extends ConsumerState<DrawingScreen> {
  StrokeColor _color = StrokeColor.red;
  StrokeWidth _width = StrokeWidth.thin;

  @override
  Widget build(BuildContext context) {
    final view = ref.watch(sessionProvider);
    final drawing = ref.watch(drawingProvider);
    final controller = ref.read(drawingProvider.notifier);
    final count = view.state?.drawingCount ?? 0;
    final hint = !view.isLive
        ? 'Reconnecting. Drawings were removed.'
        : view.state?.blackedOut ?? false
        ? 'The screen is black. Show the slide to draw.'
        : !view.mayDraw
        ? 'Drawing is not available now.'
        : drawing.waiting.isNotEmpty
        ? 'Sending…'
        : count == 0
        ? 'Draw on the slide. Changing the slide removes it.'
        : 'Drawings on the slide: $count';
    return Scaffold(
      appBar: AppBar(
        title: const Text('Draw'),
        actions: [
          IconButton(
            onPressed: view.canDraw && count > 0
                ? () => unawaited(controller.undo())
                : null,
            tooltip: 'Undo last drawing',
            icon: const Icon(Icons.undo),
          ),
          IconButton(
            onPressed: view.canDraw && count > 0
                ? () => unawaited(controller.clear())
                : null,
            tooltip: 'Remove all drawings',
            icon: const Icon(Icons.delete_outline),
          ),
        ],
      ),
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
                  onStart: (x, y) => controller.start(x, y, _color, _width),
                  onMove: controller.move,
                  onEnd: controller.end,
                  overlay: CustomPaint(painter: _StrokePainter(drawing)),
                ),
              ),
              const SizedBox(height: 12),
              Wrap(
                alignment: WrapAlignment.center,
                spacing: 8,
                children: [
                  for (final MapEntry(key: color, value: shown)
                      in _colors.entries)
                    IconButton(
                      onPressed: () => setState(() => _color = color),
                      isSelected: color == _color,
                      tooltip: '${color.name} pen',
                      icon: Icon(Icons.circle_outlined, color: shown),
                      selectedIcon: Icon(Icons.check_circle, color: shown),
                    ),
                  IconButton(
                    onPressed: () => setState(
                      () => _width = _width == StrokeWidth.thin
                          ? StrokeWidth.thick
                          : StrokeWidth.thin,
                    ),
                    isSelected: _width == StrokeWidth.thick,
                    tooltip: 'Thick line',
                    icon: const Icon(Icons.line_weight),
                  ),
                ],
              ),
            ],
          ),
        ),
      ),
    );
  }
}

/// Paints unconfirmed strokes paler, so they are not mistaken for what the audience sees.
class _StrokePainter extends CustomPainter {
  const _StrokePainter(this.drawing);

  final DrawingView drawing;

  @override
  void paint(Canvas canvas, Size size) {
    for (final stroke in drawing.confirmed) {
      _paintStroke(canvas, size, stroke, 1);
    }
    for (final stroke in [...drawing.waiting, ?drawing.current]) {
      _paintStroke(canvas, size, stroke, 0.5);
    }
  }

  void _paintStroke(Canvas canvas, Size size, Stroke stroke, double opacity) {
    final paint = Paint()
      ..color = _colors[stroke.color]!.withValues(alpha: opacity)
      ..style = PaintingStyle.stroke
      ..strokeCap = StrokeCap.round
      ..strokeJoin = StrokeJoin.round
      ..strokeWidth =
          size.height * (stroke.width == StrokeWidth.thick ? 0.012 : 0.005);
    final first = stroke.places.first;
    final path = Path()
      ..moveTo(first.x * size.width, first.y * size.height)
      ..lineTo(first.x * size.width, first.y * size.height);
    for (final place in stroke.places.skip(1)) {
      path.lineTo(place.x * size.width, place.y * size.height);
    }
    canvas.drawPath(path, paint);
  }

  @override
  bool shouldRepaint(_StrokePainter old) => !identical(old.drawing, drawing);
}
