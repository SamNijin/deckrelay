# Troubleshooting

These are expected situations, not confirmed defects. Most have not been tried on real hardware yet. If a problem occurs, reproduce with non-confidential content, then create a GitHub issue and [bug record](bugs/README.md).

| Symptom | Check | Expected safe next step |
|---|---|---|
| Phone cannot reach companion | Same trusted Wi-Fi, private network routing, host selected correct LAN adapter; guest Wi-Fi/client isolation and firewall | Start host explicitly; use trusted hotspot or network that permits device-to-device traffic; approve private Windows firewall only. No public port forwarding. |
| QR expires or pin mismatch | Time, exact host certificate fingerprint, whether host regenerated cert | Every Start creates a new certificate, so pair again after a restart; fail closed. Never bypass TLS. |
| Pair rejected | One active controller, code already used, token expiry/rate limit | Revoke previous controller on desktop, retry with new QR. |
| PowerPoint unavailable / waiting | Installed desktop Office, interactive session, slideshow not running | Start supported linear show; check Office running/permissions, avoid launching duplicate COM process. |
| Companion does not open | Whole package folder extracted; `%LOCALAPPDATA%\DeckRelay\error.log`; Windows event log, Application, source .NET Runtime | Attach the error log to the issue. It contains no slide content or paths. |
| "PowerPoint is open but not connected" | One of the apps runs as administrator, or PowerPoint has just started | Click another window once. Start both apps normally. |
| Unsupported show | Multiple active shows, hidden current slide or custom/range/branching | Use a supported standard linear show, don’t infer missing state. |
| Navigation pending/stuck | Network or Office busy, ack/state race, stale revision | Disable commands until fresh snapshot; do not repeat blindly. Log safe request ID and actual current slide ID. |
| Outdated/missing preview | Session, deckRevision, slide ID, export busy | Refresh metadata and request affected image; show placeholder, preserve controls. |
| Notes unexpectedly unavailable | Host per-session opt-in, capability and active revision | Enable on desktop if desired; clear old data and refetch only when authorized. |
| Notes arrive after disable | Delayed response/session change | Clear and drop obsolete result; treat any disclosure as security issue and report privately. |
| Timer seems offset | Meaning of show_begin vs attached_to_existing_show; latest serverTime | Refresh authoritative snapshot and label attachment timer, compare with observed start. |

Avoid recommending global TLS trust, public listener, arbitrary remote shell, disabling security controls, terminating Office or sharing confidential files. Record the verified cause, fix and test evidence in the bug documents.
