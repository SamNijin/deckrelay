import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../application/preview_providers.dart';
import '../domain/preview_cache.dart';

/// A static slide image with its own loading and retry state. Never blocks the controls.
class SlidePreview extends ConsumerWidget {
  const SlidePreview({
    required this.previewKey,
    required this.label,
    this.decodeWidth,
    super.key,
  });

  /// Null shows [label] as an empty place, for example before the first slide.
  final PreviewKey? previewKey;

  /// Describes the slide to screen readers.
  final String label;

  /// Limits decoded size for thumbnails.
  final int? decodeWidth;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final colors = Theme.of(context).colorScheme;
    final key = previewKey;
    if (key == null) {
      return _frame(
        colors,
        Center(child: Text(label, textAlign: TextAlign.center)),
      );
    }
    return switch (ref.watch(previewProvider(key))) {
      AsyncValue(:final value?) => Semantics(
        image: true,
        label: label,
        child: Image.memory(
          value,
          fit: BoxFit.contain,
          cacheWidth: decodeWidth,
          gaplessPlayback: true,
          excludeFromSemantics: true,
          errorBuilder: (_, _, _) => _failed(colors, ref, key),
        ),
      ),
      AsyncValue(hasError: true) => _failed(colors, ref, key),
      _ => _frame(
        colors,
        Center(
          child: CircularProgressIndicator(semanticsLabel: 'Loading $label'),
        ),
      ),
    };
  }

  Widget _failed(ColorScheme colors, WidgetRef ref, PreviewKey key) => _frame(
    colors,
    Center(
      child: IconButton(
        onPressed: () => ref.invalidate(previewProvider(key)),
        tooltip: 'Reload image of $label',
        icon: const Icon(Icons.refresh),
      ),
    ),
  );

  Widget _frame(ColorScheme colors, Widget child) => DecoratedBox(
    decoration: BoxDecoration(
      color: colors.surfaceContainerHighest,
      borderRadius: BorderRadius.circular(8),
    ),
    child: SizedBox.expand(child: child),
  );
}
