import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../app/composition/ports.dart';
import '../domain/settings.dart';

final settingsProvider = NotifierProvider<SettingsController, Settings>(
  SettingsController.new,
);

class SettingsController extends Notifier<Settings> {
  static const _fontStep = 4.0;

  @override
  Settings build() => ref.watch(settingsStoreProvider).load();

  void setMode(PresentationMode mode) => _update(
    Settings(
      mode: mode,
      countdownMinutes: state.countdownMinutes,
      notesFontSize: state.notesFontSize,
    ),
  );

  void setCountdown(int? minutes) => _update(
    Settings(
      mode: state.mode,
      countdownMinutes: minutes,
      notesFontSize: state.notesFontSize,
    ),
  );

  void enlargeNotes() => _setFontSize(state.notesFontSize + _fontStep);

  void shrinkNotes() => _setFontSize(state.notesFontSize - _fontStep);

  void _setFontSize(double size) => _update(
    Settings(
      mode: state.mode,
      countdownMinutes: state.countdownMinutes,
      notesFontSize: size.clamp(
        Settings.minNotesFontSize,
        Settings.maxNotesFontSize,
      ),
    ),
  );

  void _update(Settings settings) {
    state = settings;
    unawaited(ref.read(settingsStoreProvider).save(settings));
  }
}
