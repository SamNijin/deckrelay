# Protocol v1

[v1-examples.json](v1-examples.json) holds the representative payloads and [the specification](../docs/technical-spec.md) sections 05–07 and 10 define their meaning. Both applications test their own message types against that file, so change it only together with both test suites.

The details below fill gaps the specification leaves open. Except for the V1.1 additions, they add no fields and change no example.

## HTTP errors

Every error body is `{"error":{"code","message"}}`. Codes beyond those listed in specification section 06:

| Code | Status | Meaning |
|---|---|---|
| `device_limit` | 409 | The pairing secret is right, but eight devices are paired. The secret stays valid until it expires. Since V1.1. |
| `already_paired` | 409 | Sent only by V1.0 hosts, which pair one phone. |
| `throttled` | 429 | Five failed pairing attempts from one address within a minute. |

`stale_session`, `no_active_session` and `invalid_slide` are 404. `stale_revision` is 409. Session-scoped requests need a numeric `rev`; without one the answer is 400 `invalid_payload`.

## WebSocket close codes

| Code | Meaning | Client behavior |
|---|---|---|
| 1001 | The host is stopping | Reconnect with backoff |
| 1008, 1009 | Unreadable or oversized message | Client defect; reconnect |
| 4401 | Access revoked or expired | Delete the credential and pair again |
| 4409 | A newer connection from the same device took over | Do not reconnect automatically |

A readable command with invalid fields gets a `command_ack` with `invalid_payload` instead of a close. Requests that carry an `Origin` header are refused, because no browser client exists in V1.0.

## Command results

A repeated `requestId` in the same pairing and session returns the first result and never moves the show again. After an `ok` acknowledgement, the client waits until it holds a state whose `revision` is at least `stateRevision`.

## Blackout (since V1.1)

The commands `blackout` and `resume` hide and show the audience's slide. They take no `slideId`. `state.blackedOut` reports the real screen and `capabilities.blackout` tells whether the host supports it. Clients treat a missing field as `false`. While the screen is black, `next`, `previous` and `goto_slide` fail with `blacked_out`. See [ADR-0010](../docs/architecture/adr/ADR-0010-blackout-commands.md).

## Roles (since V1.1)

Each device receives its own state. `state.role` is `presenter` or `viewer`. `capabilities.navigate`, `capabilities.blackout` and `speakerNotesEnabled` already take the role into account, so apps that ignore `role` still switch the right controls off. Clients treat a missing role as `presenter` and an unknown one as `viewer`.

A viewer's command fails with `forbidden`, and its notes requests return `disabled` unless the operator allows them. A role change arrives as a `session_state` with an unchanged `revision`. Only the computer can change roles.

`state.deviceNumber` is the device's number in the companion window. A viewer can send `{"type":"control_request","requestId":"…"}`. It gets a `command_ack`, and `state.controlRequested` stays `true` until the operator answers. The request itself grants nothing. See [ADR-0011](../docs/architecture/adr/ADR-0011-roles-and-control.md).

## Shared timer (since V1.1)

`state.sharedTimer` is null when no show runs. `elapsedMs` is the time at `serverTime`; while `running` is true, clients add their own monotonic time since they received the state. `minutes` is the planned length or null. `wasReset` tells that the time no longer counts from `timerAnchor`.

The presenter's commands are `timer_set` with `minutes` from 1 to 600, or without `minutes` to clear it, `timer_pause`, `timer_resume` and `timer_reset`. They need `capabilities.sharedTimer`. See [ADR-0012](../docs/architecture/adr/ADR-0012-shared-timer.md).

## Laser pointer (since V1.1)

With `capabilities.laserPointer`, the presenter may send `pointer` messages with `sessionId`, `slideId` and the place `x` and `y`, each from 0 to 1 from the top left of the slide. `active: false` hides the pointer. The host never answers these messages and ignores those that do not apply. It shows at most 60 moves per second and hides the pointer after two seconds of silence, so clients repeat a resting place every 500 ms. See [ADR-0013](../docs/architecture/adr/ADR-0013-pointer-overlay.md).

## Drawing (since V1.1)

With `capabilities.drawing`, the presenter may send the commands `draw`, `undo_drawing` and `clear_drawings`. `draw` needs `color` (`red`, `blue`, `green`, `yellow`), `width` (`thin`, `thick`) and `points`, a flat list `[x, y, x, y, …]` of 1 to 200 places from 0 to 1. Up to 50 strokes fit on a slide; the next one fails with `limit_reached`. `state.drawingCount` tells how many the audience sees. See [ADR-0014](../docs/architecture/adr/ADR-0014-drawing.md).

## Synthetic content

The protocol has no mock flag. Synthetic hosts and decks carry a `[MOCK]` prefix in `hostName` and `presentationName`.
