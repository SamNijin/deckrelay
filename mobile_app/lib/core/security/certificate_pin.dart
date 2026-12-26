import 'package:crypto/crypto.dart';

/// SHA-256 fingerprint of the one certificate a host may present.
class CertificatePin {
  CertificatePin._(this.hex);

  /// Accepts 64 hexadecimal digits; colons and spaces from manual entry are ignored.
  static CertificatePin? tryParse(String value) {
    final hex = value.replaceAll(RegExp(r'[:\s]'), '').toLowerCase();
    return RegExp(r'^[0-9a-f]{64}$').hasMatch(hex)
        ? CertificatePin._(hex)
        : null;
  }

  final String hex;

  bool matches(List<int> der) => sha256.convert(der).toString() == hex;
}
