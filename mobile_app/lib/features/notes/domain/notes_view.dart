enum NotesStatus {
  /// No slide is confirmed right now.
  none,
  loading,
  available,

  /// The operator has not shared notes for this slideshow.
  disabled,
  notSupported,
  unavailable,
}

/// Notes of the confirmed slide. [text] exists only while they are allowed to be shown.
class NotesView {
  const NotesView(this.status) : text = '';

  const NotesView.available(this.text) : status = NotesStatus.available;

  final NotesStatus status;
  final String text;

  // Keeps note text out of logs and error reports.
  @override
  String toString() => 'NotesView(${status.name})';
}
