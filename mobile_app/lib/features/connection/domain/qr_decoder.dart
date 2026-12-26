import 'dart:typed_data';

import 'package:zxing2/qrcode.dart';

/// The brightness plane of one camera frame. Rows may be padded to [rowStride] bytes.
class LumaFrame {
  const LumaFrame({
    required this.bytes,
    required this.width,
    required this.height,
    required this.rowStride,
  });

  final Uint8List bytes;
  final int width;
  final int height;
  final int rowStride;
}

/// Returns the text of a QR code in [frame], or null when there is no readable one.
/// Runs entirely on the device and is safe to call from another isolate.
String? decodeQr(LumaFrame frame) {
  final LumaFrame(:bytes, :width, :height, :rowStride) = frame;
  if (width <= 0 ||
      height <= 0 ||
      rowStride < width ||
      bytes.length < rowStride * (height - 1) + width) {
    return null;
  }
  final pixels = Int8List(width * height);
  for (var y = 0; y < height; y++) {
    pixels.setRange(
      y * width,
      (y + 1) * width,
      Int8List.sublistView(bytes, y * rowStride, y * rowStride + width),
    );
  }
  final source = RGBLuminanceSource.crop(
    pixels,
    width,
    height,
    0,
    0,
    width,
    height,
  );
  try {
    return QRCodeReader().decode(BinaryBitmap(HybridBinarizer(source))).text;
  } on ReaderException {
    return null;
  }
}
