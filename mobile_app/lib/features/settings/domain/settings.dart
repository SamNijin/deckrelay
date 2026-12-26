enum PresentationMode { presenter, clicker, teleprompter }

/// Local display preferences. Never contains anything about a presentation.
class Settings {
  const Settings({
    this.mode = PresentationMode.presenter,
    this.countdownMinutes,
    this.notesFontSize = defaultNotesFontSize,
  });

  static const defaultNotesFontSize = 22.0;
  static const minNotesFontSize = 14.0;
  static const maxNotesFontSize = 48.0;
  static const maxCountdownMinutes = 600;

  final PresentationMode mode;

  /// Null when the countdown is off.
  final int? countdownMinutes;
  final double notesFontSize;
}

abstract interface class SettingsStore {
  Settings load();

  Future<void> save(Settings settings);
}
