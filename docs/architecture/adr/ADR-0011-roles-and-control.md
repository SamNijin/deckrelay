# ADR-0011 — Device roles and transfer of control

- Status: accepted; not yet run on physical phones
- Date: 2026-12-26
- Links: F-017, F-018, F-003, F-008; refines [ADR-0003](ADR-0003-local-security.md), extends [protocol v1](../../../protocol/README.md)

## Context
Several devices may follow one slideshow, but only one may control it. The operator can move control at any time, also while a command is running. V1.0 apps know nothing about roles.

## Options
1. Send the role to the app and let it hide the controls. A modified app could still send commands.
2. Give each token a fixed role. A transfer then needs new tokens or a new pairing.
3. Keep the role on the host, per client, and check it on every use.

For commands that arrive around a transfer: compare a controller epoch in each command, or run transfers in the same queue as commands.

## Decision
- The host keeps the roles in one register in the Core. Tokens only identify the client. Every command and notes request checks the current role, and revoking a device removes it from the register.
- At most one client is the presenter. A new device becomes the presenter only when there is none; otherwise it is a viewer. When the presenter is revoked or expires, no viewer inherits control.
- Only the computer can transfer control. A viewer may ask for it, which only shows the request to the operator.
- Devices get a number that is never reused while the companion runs, because phones often have the same name. The operator's activity list uses numbers and no names.
- A transfer waits its turn behind the running command. Commands check the role when their turn comes. After a transfer, no command of the former presenter can reach the presentation, so the protocol needs no epoch.
- Notes follow control: the presenter can read them while they are shared for the session. A viewer also needs its own permission, which is off by default. The former presenter loses them with the transfer.
- Each client receives its own state, with `role` and with only the capabilities it may use. V1.0 apps ignore `role` but turn their controls off because of the capabilities.
- A refused command returns `forbidden`. Up to eight devices can pair; the next one gets `device_limit`.

## Consequences
- A phone that disconnects and pairs again becomes a viewer while its old pairing is still the presenter. The operator then gives it control or revokes the old pairing.
- If PowerPoint is slow, a transfer takes effect only after the running command ends or times out.
- `already_paired` is no longer sent. Apps still understand it from V1.0 hosts.

## Validation
`AuthorizationTests`, `RoleTests`, `DevicesViewModelTests`, the shared fixtures, the app tests and an end-to-end test with two app instances cover it with synthetic slides. Two physical phones are open (TC-F-017-03).
