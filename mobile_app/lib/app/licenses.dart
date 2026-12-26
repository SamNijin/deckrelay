import 'package:flutter/foundation.dart';
import 'package:flutter/services.dart';

const _folder = 'assets/licenses';

/// Licenses that Flutter does not collect: DeckRelay's own and those of the Android libraries.
///
/// Each line of the list names a library and its license texts. `scripts/android-licenses.py`
/// writes the list and checks it against the build.
Stream<LicenseEntry> bundledLicenses() async* {
  yield await _entry(['DeckRelay'], 'DeckRelay');
  final list = await rootBundle.loadString('$_folder/android_libraries.txt');
  final librariesByText = <String, List<String>>{};
  for (final line in list.split('\n').where((line) => line.isNotEmpty)) {
    final [library, ...texts] = line.split(' ');
    for (final text in texts) {
      librariesByText.putIfAbsent(text, () => []).add(library);
    }
  }
  for (final MapEntry(key: text, value: libraries) in librariesByText.entries) {
    yield await _entry(libraries, text);
  }
}

Future<LicenseEntry> _entry(List<String> packages, String text) async =>
    LicenseEntryWithLineBreaks(
      packages,
      await rootBundle.loadString('$_folder/$text.txt'),
    );
