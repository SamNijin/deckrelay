import 'dart:async';
import 'dart:convert';
import 'dart:io';

/// Environment variable with the path of the built `DeckRelay.DevHost.dll`.
const devHostVariable = 'DECKRELAY_DEV_HOST';

String? get devHostPath => Platform.environment[devHostVariable];

/// Drives the real .NET host with synthetic slides through its console commands.
class DevHost {
  DevHost._(this._process, this._replies);

  final Process _process;
  final StreamIterator<String> _replies;
  late Map<String, Object?> _offer;

  static Future<DevHost> start() async {
    final process = await Process.start('dotnet', [
      devHostPath!,
      '--port',
      '0',
    ]);
    unawaited(stderr.addStream(process.stderr));
    final host = DevHost._(
      process,
      StreamIterator(
        process.stdout.transform(utf8.decoder).transform(const LineSplitter()),
      ),
    );
    host._offer = await host._reply();
    return host;
  }

  /// The QR text currently shown.
  String get qrText => jsonEncode(_offer['qrPayload']);

  Future<Map<String, Object?>> run(String command) async {
    _process.stdin.writeln(command);
    final reply = await _reply();
    if (reply['ok'] != true) {
      throw StateError('$command: ${reply['message']}');
    }
    if (command == 'pair') {
      _offer = reply;
    }
    return reply;
  }

  Future<void> stop() async {
    _process.stdin.writeln('quit');
    await _process.exitCode.timeout(
      const Duration(seconds: 10),
      onTimeout: () {
        _process.kill();
        return -1;
      },
    );
  }

  Future<Map<String, Object?>> _reply() async {
    if (!await _replies.moveNext().timeout(const Duration(seconds: 20))) {
      throw StateError('The development host ended.');
    }
    return jsonDecode(_replies.current) as Map<String, Object?>;
  }
}
