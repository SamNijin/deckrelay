import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/network/host_failure.dart';
import '../../connection/application/connection_controller.dart';
import '../../session/application/session_controller.dart';
import '../data/notes_repository.dart';
import '../domain/notes_view.dart';

/// Disposed when no screen shows notes, so the text does not outlive its display.
final notesProvider = NotifierProvider.autoDispose<NotesController, NotesView>(
  NotesController.new,
);

/// Holds the notes of the confirmed slide, in memory only.
///
/// Any change of link, session, deck, slide or sharing rebuilds this notifier. That clears the text
/// at once and abandons the request in progress, so a late answer cannot reappear.
class NotesController extends Notifier<NotesView> {
  @override
  NotesView build() {
    final transport = ref.watch(hostTransportProvider);
    final scope = ref.watch(
      sessionProvider.select((view) {
        final state = view.state;
        return view.isLive && state != null && state.isPresenting
            ? (
                sessionId: state.sessionId!,
                deckRevision: state.deckRevision,
                slideId: state.currentSlideId!,
                supported: state.capabilities.speakerNotes,
                shared: state.speakerNotesEnabled,
              )
            : null;
      }),
    );
    if (transport == null || scope == null) {
      return const NotesView(NotesStatus.none);
    }
    if (!scope.supported) {
      return const NotesView(NotesStatus.notSupported);
    }
    if (!scope.shared) {
      return const NotesView(NotesStatus.disabled);
    }
    var current = true;
    ref.onDispose(() => current = false);
    unawaited(
      _load(
        NotesRepository(
          transport,
        ).read(scope.sessionId, scope.deckRevision, scope.slideId),
        () => current,
      ),
    );
    return const NotesView(NotesStatus.loading);
  }

  void retry() => ref.invalidateSelf();

  Future<void> _load(
    Future<NotesView> request,
    bool Function() isCurrent,
  ) async {
    NotesView result;
    try {
      result = await request;
    } on HostFailure {
      result = const NotesView(NotesStatus.unavailable);
    }
    if (isCurrent()) {
      state = result;
    }
  }
}
