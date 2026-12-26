import '../../../core/network/host_failure.dart';
import '../../../core/network/host_transport.dart';
import '../domain/notes_view.dart';

class NotesRepository {
  const NotesRepository(this._transport);

  final HostTransport _transport;

  Future<NotesView> read(
    String sessionId,
    int deckRevision,
    String slideId,
  ) async {
    final json = await _transport.getJson(
      '/api/v1/sessions/${Uri.encodeComponent(sessionId)}'
      '/slides/${Uri.encodeComponent(slideId)}/notes?rev=$deckRevision',
    );
    return switch (json) {
      // An answer about another slide must never be shown for this one.
      {'slideId': final String answered} when answered != slideId =>
        throw const HostFailure(HostFailureKind.stale, 'The slide changed.'),
      {'notesStatus': 'available', 'notesText': final String text} =>
        NotesView.available(text),
      {'notesStatus': 'disabled'} => const NotesView(NotesStatus.disabled),
      {'notesStatus': 'not_supported'} => const NotesView(
        NotesStatus.notSupported,
      ),
      _ => const NotesView(NotesStatus.unavailable),
    };
  }
}
