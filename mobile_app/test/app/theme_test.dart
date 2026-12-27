import 'package:deckrelay/app/theme.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  double contrast(Color a, Color b) {
    final (x, y) = (a.computeLuminance() + 0.05, b.computeLuminance() + 0.05);
    return x > y ? x / y : y / x;
  }

  for (final brightness in Brightness.values) {
    test('text stays readable in the ${brightness.name} theme', () {
      final colors = buildTheme(brightness).colorScheme;
      for (final (text, background) in [
        (colors.onPrimary, colors.primary),
        (colors.onPrimaryContainer, colors.primaryContainer),
        (colors.onSurface, colors.surface),
        (colors.onSurface, colors.surfaceContainerHighest),
        (colors.onSurfaceVariant, colors.surface),
        (colors.onSurfaceVariant, colors.surfaceContainerHighest),
        (colors.primary, colors.surface),
        (colors.primary, colors.surfaceContainerHighest),
        (colors.error, colors.surface),
        (colors.onSecondaryContainer, colors.secondaryContainer),
      ]) {
        expect(contrast(text, background), greaterThanOrEqualTo(4.5));
      }
    });
  }
}
