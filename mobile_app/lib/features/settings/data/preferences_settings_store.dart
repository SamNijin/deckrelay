import 'package:shared_preferences/shared_preferences.dart';

import '../domain/settings.dart';

class PreferencesSettingsStore implements SettingsStore {
  const PreferencesSettingsStore(this._preferences);

  static const _mode = 'mode';
  static const _countdown = 'countdown_minutes';
  static const _fontSize = 'notes_font_size';

  final SharedPreferences _preferences;

  @override
  Settings load() {
    final countdown = _preferences.getInt(_countdown);
    final fontSize = _preferences.getDouble(_fontSize);
    return Settings(
      mode:
          PresentationMode.values.asNameMap()[_preferences.getString(_mode)] ??
          PresentationMode.presenter,
      countdownMinutes:
          countdown != null &&
              countdown > 0 &&
              countdown <= Settings.maxCountdownMinutes
          ? countdown
          : null,
      notesFontSize: (fontSize ?? Settings.defaultNotesFontSize).clamp(
        Settings.minNotesFontSize,
        Settings.maxNotesFontSize,
      ),
    );
  }

  @override
  Future<void> save(Settings settings) async {
    await _preferences.setString(_mode, settings.mode.name);
    await _preferences.setDouble(_fontSize, settings.notesFontSize);
    final countdown = settings.countdownMinutes;
    if (countdown == null) {
      await _preferences.remove(_countdown);
    } else {
      await _preferences.setInt(_countdown, countdown);
    }
  }
}
