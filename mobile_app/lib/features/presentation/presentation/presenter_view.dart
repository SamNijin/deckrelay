import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../notes/presentation/notes_panel.dart';
import '../../preview/domain/preview_cache.dart';
import '../../preview/presentation/slide_preview.dart';
import '../../session/application/session_controller.dart';
import '../../session/domain/session_state.dart';

/// Current slide with its neighbors, and notes below or beside them.
class PresenterView extends ConsumerWidget {
  const PresenterView({super.key});

  static const _notesHeight = 260.0;
  static const _neighborHeight = 96.0;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final state = ref.watch(sessionProvider.select((view) => view.state));
    if (state == null) {
      return const SizedBox.shrink();
    }
    final current = SlidePreview(
      previewKey: _key(state, state.currentSlideId),
      label: 'Current slide ${state.currentDeckIndex}',
    );
    final neighbors = _Neighbors(state: state, height: _neighborHeight);
    return LayoutBuilder(
      builder: (context, constraints) {
        if (constraints.maxWidth > constraints.maxHeight) {
          return Row(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Expanded(flex: 3, child: current),
              const SizedBox(width: 16),
              Expanded(
                flex: 2,
                child: _Scrolling(
                  children: [
                    neighbors,
                    const SizedBox(height: 12),
                    const SizedBox(height: _notesHeight, child: NotesPanel()),
                  ],
                ),
              ),
            ],
          );
        }
        return _Scrolling(
          children: [
            // Leaves the start of the notes visible, which shows that the view scrolls.
            SizedBox(
              height: (constraints.maxHeight * 0.5).clamp(120, 720),
              child: current,
            ),
            const SizedBox(height: 12),
            neighbors,
            const SizedBox(height: 12),
            const SizedBox(height: _notesHeight, child: NotesPanel()),
          ],
        );
      },
    );
  }
}

class _Scrolling extends StatelessWidget {
  const _Scrolling({required this.children});

  final List<Widget> children;

  @override
  Widget build(BuildContext context) => SingleChildScrollView(
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: children,
    ),
  );
}

class _Neighbors extends StatelessWidget {
  const _Neighbors({required this.state, required this.height});

  final SessionState state;
  final double height;

  @override
  Widget build(BuildContext context) => Row(
    crossAxisAlignment: CrossAxisAlignment.start,
    children: [
      Expanded(
        child: _neighbor('Previous', state.previousSlideId, 'Start of show'),
      ),
      const SizedBox(width: 12),
      Expanded(child: _neighbor('Up next', state.nextSlideId, 'End of show')),
    ],
  );

  Widget _neighbor(String caption, String? slideId, String emptyLabel) =>
      Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          // The image or empty label announces itself.
          ExcludeSemantics(child: Text(caption)),
          const SizedBox(height: 4),
          SizedBox(
            height: height,
            child: SlidePreview(
              previewKey: _key(state, slideId),
              label: slideId == null ? emptyLabel : '$caption slide',
              decodeWidth: 480,
            ),
          ),
        ],
      );
}

PreviewKey? _key(SessionState state, String? slideId) {
  final sessionId = state.sessionId;
  return sessionId == null || slideId == null
      ? null
      : (
          sessionId: sessionId,
          deckRevision: state.deckRevision,
          slideId: slideId,
        );
}
