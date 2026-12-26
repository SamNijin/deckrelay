import 'dart:io';

/// Accepts only `https://IPv4:port` with a private address, so neither a QR code nor manual entry
/// can point the app at a public server.
Uri? parsePrivateHostUrl(String value, {required bool allowLoopback}) {
  final url = Uri.tryParse(value.trim());
  if (url == null ||
      url.scheme != 'https' ||
      url.userInfo.isNotEmpty ||
      url.hasQuery ||
      url.hasFragment ||
      (url.path.isNotEmpty && url.path != '/') ||
      !url.hasPort ||
      url.port < 1024 ||
      url.port > 65535) {
    return null;
  }
  final address = InternetAddress.tryParse(url.host);
  if (address == null || address.type != InternetAddressType.IPv4) {
    return null;
  }
  final [a, b, _, _] = address.rawAddress;
  final private =
      a == 10 ||
      (a == 172 && b >= 16 && b <= 31) ||
      (a == 192 && b == 168) ||
      (a == 169 && b == 254);
  return private || (allowLoopback && address.isLoopback)
      ? Uri(scheme: 'https', host: url.host, port: url.port)
      : null;
}
