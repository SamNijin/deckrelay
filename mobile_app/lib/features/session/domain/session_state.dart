enum SessionStatus { waiting, presenting, unsupported, unavailable }

/// What this phone may do. The host enforces it; the app only explains it.
enum ClientRole { presenter, viewer }

enum TimerAnchor { showBegin, attachedToExistingShow }

class Capabilities {
  const Capabilities({
    this.navigate = false,
    this.preview = false,
    this.speakerNotes = false,
    this.blackout = false,
    this.sharedTimer = false,
    this.laserPointer = false,
    this.drawing = false,
  });

  final bool navigate;
  final bool preview;
  final bool speakerNotes;
  final bool blackout;

  /// This phone may change the shared timer.
  final bool sharedTimer;
  final bool laserPointer;
  final bool drawing;
}

/// The clock all devices share, as of the state's server time.
class SharedTimer {
  const SharedTimer({
    required this.running,
    required this.elapsed,
    this.minutes,
    this.wasReset = false,
  });

  final bool running;
  final Duration elapsed;

  /// Planned length set by the presenter.
  final int? minutes;
  final bool wasReset;
}

/// State confirmed by the host. The app never edits or predicts it.
class SessionState {
  const SessionState({
    required this.revision,
    required this.status,
    required this.serverTime,
    this.sessionId,
    this.deckRevision = 0,
    this.presentationName,
    this.totalVisibleSlides = 0,
    this.currentSlideId,
    this.currentDeckIndex,
    this.currentOrder,
    this.previousSlideId,
    this.nextSlideId,
    this.startedAt,
    this.timerAnchor,
    this.capabilities = const Capabilities(),
    this.speakerNotesEnabled = false,
    this.blackedOut = false,
    this.role = ClientRole.presenter,
    this.deviceNumber,
    this.controlRequested = false,
    this.sharedTimer,
    this.drawingCount = 0,
    this.reason,
  });

  final int revision;
  final SessionStatus status;
  final DateTime serverTime;
  final String? sessionId;
  final int deckRevision;
  final String? presentationName;
  final int totalVisibleSlides;
  final String? currentSlideId;
  final int? currentDeckIndex;
  final int? currentOrder;
  final String? previousSlideId;
  final String? nextSlideId;
  final DateTime? startedAt;
  final TimerAnchor? timerAnchor;
  final Capabilities capabilities;
  final bool speakerNotesEnabled;

  /// The audience sees a black screen instead of the current slide.
  final bool blackedOut;
  final ClientRole role;

  /// Number of this phone in the companion's device list.
  final int? deviceNumber;

  /// This phone asked for control and the operator has not answered.
  final bool controlRequested;

  /// Null when no show runs or the host has no shared timer.
  final SharedTimer? sharedTimer;

  /// Strokes the audience sees on the current slide.
  final int drawingCount;
  final String? reason;

  bool get isViewer => role == ClientRole.viewer;

  bool get isPresenting => status == SessionStatus.presenting;
}

class CommandAck {
  const CommandAck({
    required this.requestId,
    required this.stateRevision,
    this.errorCode,
  });

  final String requestId;
  final int stateRevision;

  /// Null when the host confirmed the command.
  final String? errorCode;
}
