import 'dart:math';
import 'dart:typed_data';

import 'package:deckrelay/features/connection/domain/qr_decoder.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:zxing2/qrcode.dart';

void main() {
  // The size and shape of a real pairing code, with made-up values.
  final payload =
      '{"baseUrl":"https://192.168.1.20:47820","hostName":"STUDIO-PC",'
      '"fingerprint":"${'AB' * 32}","secret":"${'x' * 43}"}';

  test('reads a code from a padded camera frame', () {
    expect(decodeQr(_frame(payload)), payload);
  });

  test('reads a code when the sensor is rotated', () {
    for (var turns = 1; turns < 4; turns++) {
      expect(decodeQr(_frame(payload, turns: turns)), payload);
    }
  });

  test('reads a dim, noisy code', () {
    expect(decodeQr(_frame(payload, dark: 60, light: 130, noise: 12)), payload);
  });

  test('returns null when there is no code or the frame is malformed', () {
    LumaFrame frame(Uint8List bytes, int width, int height, int stride) =>
        LumaFrame(
          bytes: bytes,
          width: width,
          height: height,
          rowStride: stride,
        );
    final random = Random(1);
    final noise = Uint8List.fromList(
      List.generate(320 * 240, (_) => random.nextInt(256)),
    );
    expect(decodeQr(frame(Uint8List(320 * 240), 320, 240, 320)), isNull);
    expect(decodeQr(frame(noise, 320, 240, 320)), isNull);
    expect(decodeQr(frame(Uint8List(10), 320, 240, 320)), isNull);
    expect(decodeQr(frame(Uint8List(0), 0, 0, 0)), isNull);
  });
}

LumaFrame _frame(
  String text, {
  int turns = 0,
  int dark = 20,
  int light = 235,
  int noise = 0,
}) {
  const width = 1280;
  const height = 720;
  const stride = 1344;
  final matrix = Encoder.encode(text, ErrorCorrectionLevel.m).matrix!;
  final size = matrix.width;
  final scale = 560 ~/ size;
  final left = (width - size * scale) ~/ 2;
  final top = (height - size * scale) ~/ 2;
  final random = Random(7);
  final bytes = Uint8List(stride * height);
  for (var y = 0; y < height; y++) {
    for (var x = 0; x < width; x++) {
      var column = (x - left) ~/ scale;
      var row = (y - top) ~/ scale;
      final inside = x >= left && y >= top && column < size && row < size;
      for (var i = 0; i < turns; i++) {
        (column, row) = (row, size - 1 - column);
      }
      final level = inside && matrix.get(column, row) == 1 ? dark : light;
      final jitter = noise == 0 ? 0 : random.nextInt(noise * 2 + 1) - noise;
      bytes[y * stride + x] = level + jitter;
    }
  }
  return LumaFrame(
    bytes: bytes,
    width: width,
    height: height,
    rowStride: stride,
  );
}
