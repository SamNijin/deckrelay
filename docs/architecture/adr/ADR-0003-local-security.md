# ADR-0003 — Local secure pairing and private notes

- Status: accepted design (handoff, not runtime evidence).
- Context: presentation slide and note content is sensitive; phone controls physical presentation.
- Options: unauthenticated local HTTP, shared password, one-time QR with pinned host certificate and bounded token.
- Decision: explicit private LAN start, pin HTTPS and WSS, QR single-use expiring secret; opaque hashed token, revoke, one V1 controller. Notes off per show, authenticated no-store endpoint and memory-only client notes, purge on disable/revoke.
- Tradeoffs: TLS platform testing and pairing setup complexity, no arbitrary public Wi-Fi access. Mock plaintext only isolated synthetic opt-in. Public browser support deferred until safe auth model proven.
- Validation: unauthorized/expired/revoked/wrong-pin tests, path/revision validation, real Android and Windows tests, notes privacy and delayed response regression. See [security policy](../../../SECURITY.md).
