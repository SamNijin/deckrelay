import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../shared/widgets/message_view.dart';
import '../../preview/application/preview_providers.dart';
import '../../preview/domain/slide_summary.dart';
import '../../preview/presentation/slide_preview.dart';
import '../../session/application/session_controller.dart';
import '../../session/domain/session_view.dart';

/// Grid of visible slides. A tap asks for confirmation; only then is one command sent. The screen
/// closes once the computer has confirmed the slide.
class SlidePickerScreen extends ConsumerStatefulWidget {
  const SlidePickerScreen({super.key});

  @override
  ConsumerState<SlidePickerScreen> createState() => _SlidePickerScreenState();
}

class _SlidePickerScreenState extends ConsumerState<SlidePickerScreen> {
  Future<void> _choose(SlideSummary slide) async {
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        scrollable: true,
        title: Text('Go to slide ${slide.deckIndex}?'),
        content: Text(slide.title ?? 'The audience will see this slide.'),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(context).pop(false),
            child: const Text('Cancel'),
          ),
          FilledButton(
            onPressed: () => Navigator.of(context).pop(true),
            child: const Text('Go'),
          ),
        ],
      ),
    );
    if (confirmed != true || !mounted) {
      return;
    }
    final moved = await ref
        .read(sessionProvider.notifier)
        .navigate(NavigationAction.gotoSlide, slideId: slide.slideId);
    if (moved && mounted) {
      Navigator.of(context).pop();
    }
  }

  @override
  Widget build(BuildContext context) {
    final view = ref.watch(sessionProvider);
    return Scaffold(
      appBar: AppBar(
        title: const Text('Change slide'),
        bottom: view.pending == null
            ? null
            : const PreferredSize(
                preferredSize: Size.fromHeight(4),
                child: LinearProgressIndicator(
                  semanticsLabel: 'Waiting for the computer',
                ),
              ),
      ),
      body: SafeArea(
        child: switch (ref.watch(slideListProvider)) {
          AsyncValue(isLoading: true) => const Center(
            child: CircularProgressIndicator(semanticsLabel: 'Loading slides'),
          ),
          AsyncValue(hasError: true) => MessageView(
            icon: Icons.refresh,
            title: 'Slides could not be loaded',
            message: 'Controls still work. Try loading the list again.',
            actions: [
              FilledButton(
                onPressed: () => ref.invalidate(slideListProvider),
                child: const Text('Try again'),
              ),
            ],
          ),
          AsyncValue(:final value?) when value.isNotEmpty => _grid(view, value),
          _ => const MessageView(
            icon: Icons.slideshow,
            title: 'No slideshow',
            message: 'The slideshow has ended.',
          ),
        },
      ),
    );
  }

  Widget _grid(SessionView view, List<SlideSummary> slides) {
    final scale = MediaQuery.textScalerOf(context).scale(1);
    return Column(
      children: [
        if (!view.isLive)
          const Padding(
            padding: EdgeInsets.all(12),
            child: Text('Reconnecting. The list may not be current.'),
          ),
        Expanded(
          child: GridView.builder(
            padding: const EdgeInsets.all(12),
            gridDelegate: SliverGridDelegateWithMaxCrossAxisExtent(
              maxCrossAxisExtent: 220,
              mainAxisExtent: 128 + 44 * scale,
              crossAxisSpacing: 12,
              mainAxisSpacing: 12,
            ),
            itemCount: slides.length,
            itemBuilder: (_, index) => _SlideTile(
              slide: slides[index],
              view: view,
              onChosen: () => _choose(slides[index]),
            ),
          ),
        ),
      ],
    );
  }
}

class _SlideTile extends StatelessWidget {
  const _SlideTile({
    required this.slide,
    required this.view,
    required this.onChosen,
  });

  final SlideSummary slide;
  final SessionView view;
  final VoidCallback onChosen;

  @override
  Widget build(BuildContext context) {
    final colors = Theme.of(context).colorScheme;
    final state = view.state;
    final isCurrent = state?.currentSlideId == slide.slideId;
    final title = slide.title;
    final enabled = view.canNavigate && !isCurrent;
    return Semantics(
      button: true,
      enabled: enabled,
      selected: isCurrent,
      label:
          'Slide ${slide.deckIndex}${title == null ? '' : ', $title'}'
          '${isCurrent ? ', current' : ''}',
      excludeSemantics: true,
      onTap: enabled ? onChosen : null,
      child: Material(
        color: isCurrent ? colors.primaryContainer : colors.surfaceContainer,
        shape: RoundedRectangleBorder(
          borderRadius: BorderRadius.circular(12),
          side: isCurrent
              ? BorderSide(color: colors.primary, width: 3)
              : BorderSide.none,
        ),
        clipBehavior: Clip.antiAlias,
        child: InkWell(
          onTap: enabled ? onChosen : null,
          child: Padding(
            padding: const EdgeInsets.all(8),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Expanded(
                  child: SlidePreview(
                    previewKey: state?.sessionId == null
                        ? null
                        : (
                            sessionId: state!.sessionId!,
                            deckRevision: state.deckRevision,
                            slideId: slide.slideId,
                          ),
                    label: 'Slide ${slide.deckIndex}',
                    decodeWidth: 480,
                  ),
                ),
                const SizedBox(height: 6),
                Text(
                  isCurrent
                      ? '${slide.deckIndex} · Current'
                      : '${slide.deckIndex}',
                  style: const TextStyle(fontWeight: FontWeight.bold),
                ),
                if (title != null)
                  Text(title, maxLines: 1, overflow: TextOverflow.ellipsis),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
