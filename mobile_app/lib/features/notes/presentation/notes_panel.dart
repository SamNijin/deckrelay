import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../settings/application/settings_controller.dart';
import '../../settings/domain/settings.dart';
import '../application/notes_controller.dart';
import '../domain/notes_view.dart';

/// Notes of the confirmed slide with font controls. Scrolls by hand only.
class NotesPanel extends ConsumerWidget {
  const NotesPanel({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final fontSize = ref.watch(
      settingsProvider.select((settings) => settings.notesFontSize),
    );
    final settings = ref.read(settingsProvider.notifier);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Row(
          children: [
            Expanded(
              child: Semantics(
                header: true,
                child: Text(
                  'Notes',
                  style: Theme.of(context).textTheme.titleMedium,
                ),
              ),
            ),
            IconButton(
              onPressed: fontSize > Settings.minNotesFontSize
                  ? settings.shrinkNotes
                  : null,
              tooltip: 'Smaller notes',
              icon: const Icon(Icons.text_decrease),
            ),
            IconButton(
              onPressed: fontSize < Settings.maxNotesFontSize
                  ? settings.enlargeNotes
                  : null,
              tooltip: 'Larger notes',
              icon: const Icon(Icons.text_increase),
            ),
          ],
        ),
        Expanded(child: _content(ref.watch(notesProvider), fontSize, ref)),
      ],
    );
  }

  Widget _content(NotesView notes, double fontSize, WidgetRef ref) =>
      switch (notes.status) {
        NotesStatus.available when notes.text.isNotEmpty =>
          SingleChildScrollView(
            // A new slide starts at the top of its notes.
            key: ObjectKey(notes),
            child: Text(
              notes.text,
              style: TextStyle(fontSize: fontSize, height: 1.4),
            ),
          ),
        NotesStatus.available => const _Hint('This slide has no notes.'),
        NotesStatus.disabled => const _Hint(
          'Notes are not shared with this phone. They can be turned on in '
          'DeckRelay on the computer.',
        ),
        NotesStatus.notSupported => const _Hint(
          'Notes are not available for this slideshow.',
        ),
        NotesStatus.unavailable => _Hint(
          'The notes could not be read.',
          action: TextButton(
            onPressed: ref.read(notesProvider.notifier).retry,
            child: const Text('Try again'),
          ),
        ),
        NotesStatus.loading => const Center(
          child: CircularProgressIndicator(semanticsLabel: 'Loading notes'),
        ),
        NotesStatus.none => const _Hint('Notes appear when connected.'),
      };
}

class _Hint extends StatelessWidget {
  const _Hint(this.text, {this.action});

  final String text;
  final Widget? action;

  @override
  Widget build(BuildContext context) => SingleChildScrollView(
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [Text(text), ?action],
    ),
  );
}
