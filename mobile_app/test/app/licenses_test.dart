import 'package:deckrelay/app/licenses.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  TestWidgetsFlutterBinding.ensureInitialized();

  test('every listed library has its license text', () async {
    final entries = await bundledLicenses().toList();
    String textOf(String package) => entries
        .where((entry) => entry.packages.any((p) => p.startsWith(package)))
        .expand((entry) => entry.paragraphs)
        .map((paragraph) => paragraph.text)
        .join('\n');

    expect(textOf('DeckRelay'), contains('SamNijin'));
    expect(textOf('com.google.crypto.tink:'), contains('Apache License'));
    expect(
      textOf('androidx.camera:camera-core:'),
      allOf(contains('Apache License'), contains('LibYuv Project Authors')),
    );
    expect(
      textOf('androidx.datastore:datastore-preferences-external-protobuf:'),
      contains('Redistribution and use'),
    );
  });
}
