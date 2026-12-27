import 'package:flutter/material.dart';

/// Smallest comfortable touch target for controls used without looking.
const minTouchTarget = 56.0;

/// Colors of the logo: sand, ink and sage. The main color is a darker sage, because white text on
/// the sage of the logo would be hard to read.
const _sage = Color(0xFF565839);

final _light = ColorScheme.fromSeed(
  seedColor: _sage,
  primary: _sage,
  onPrimary: Colors.white,
  primaryContainer: const Color(0xFFDEDDC3),
  onPrimaryContainer: const Color(0xFF262824),
  surface: const Color(0xFFF6F2E9),
  onSurface: const Color(0xFF262824),
  onSurfaceVariant: const Color(0xFF5A584C),
  surfaceContainerLow: const Color(0xFFF3EEE3),
  surfaceContainer: const Color(0xFFEFE9DC),
  surfaceContainerHigh: const Color(0xFFEAE3D4),
  surfaceContainerHighest: const Color(0xFFE5DDCC),
);

final _dark = ColorScheme.fromSeed(
  seedColor: _sage,
  brightness: Brightness.dark,
  primary: const Color(0xFFCBCAA8),
  onPrimary: const Color(0xFF2D2F1B),
  primaryContainer: const Color(0xFF46482F),
  onPrimaryContainer: const Color(0xFFEBE9D9),
  surface: const Color(0xFF1B1C19),
  onSurface: const Color(0xFFEAE4D6),
  onSurfaceVariant: const Color(0xFFCAC5B5),
  surfaceContainerLow: const Color(0xFF22231F),
  surfaceContainer: const Color(0xFF262824),
  surfaceContainerHigh: const Color(0xFF31332E),
  surfaceContainerHighest: const Color(0xFF3C3E38),
);

ThemeData buildTheme(Brightness brightness) {
  final colors = brightness == Brightness.light ? _light : _dark;
  final buttonShape = RoundedRectangleBorder(
    borderRadius: BorderRadius.circular(12),
  );
  return ThemeData(
    colorScheme: colors,
    filledButtonTheme: FilledButtonThemeData(
      style: FilledButton.styleFrom(
        minimumSize: const Size(minTouchTarget, minTouchTarget),
        shape: buttonShape,
      ),
    ),
    outlinedButtonTheme: OutlinedButtonThemeData(
      style: OutlinedButton.styleFrom(
        minimumSize: const Size(minTouchTarget, minTouchTarget),
        shape: buttonShape,
      ),
    ),
    inputDecorationTheme: const InputDecorationTheme(
      border: OutlineInputBorder(),
    ),
  );
}
