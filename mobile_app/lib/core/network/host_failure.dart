enum HostFailureKind {
  /// The credential is missing, expired or revoked.
  unauthorized,

  /// The host presented a different certificate than the paired one.
  pinMismatch,
  unreachable,

  /// The session or deck changed since the request was made.
  stale,
  alreadyPaired,
  deviceLimit,
  throttled,

  /// The host answered but cannot serve this right now.
  unavailable,
  invalidResponse,
}

/// A failed exchange with the host. [message] is safe to show and never contains credentials.
class HostFailure implements Exception {
  const HostFailure(this.kind, this.message);

  final HostFailureKind kind;
  final String message;

  @override
  String toString() => 'HostFailure(${kind.name})';
}
