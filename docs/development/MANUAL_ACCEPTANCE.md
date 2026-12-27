# Manual acceptance plan for V1.1.0

These checks need real hardware and block the V1.1.0 release, which contains V1.0 and V1.1. **None has been run yet.** Use synthetic slides and notes only.

## Setup

- Windows 10 or 11 with desktop PowerPoint, signed in to an interactive session.
- Two Android phones on the same private Wi-Fi or hotspot.
- **Deck A:** 20 slides, 16:9. Hide slides 4 and 11. Leave the notes of slide 2 blank and give every other slide two paragraphs of notes.
- **Deck B:** 5 slides, 4:3.

Record the Windows, Office, Android and device versions, the commit, the date and the result of each check in the matching feature document.

## V1.0 checks

| Test ID | Steps | Expected |
|---|---|---|
| TC-F-001-03 | Open PowerPoint. Start and stop the connection, then close DeckRelay. | PowerPoint stays open with the deck unchanged and no save prompt. |
| TC-F-002-03 | Start Deck A from slide 7. Use the keyboard to move. End the show and start Deck B. | The companion shows each real slide and a new session for Deck B. |
| TC-F-002-03 | Start a custom show, then a slide range, then two shows at once. Move onto a hidden slide. | Each case is explained and the phone controls are disabled. |
| TC-F-003-03 | Pair by QR. Restart the connection and reuse the old credential. Pair manually with one changed fingerprint character. | The first pairing works. The old credential and the wrong fingerprint are refused. |
| TC-F-004-03 | Change slides with the PC keyboard and a USB clicker. | The phone follows within one second. |
| TC-F-005-03 | Compare previews of both decks. Turn Wi-Fi off during a load. | The aspect ratio is right, and navigation works again after the reconnect. |
| TC-F-006-03 | Tap Next through the whole deck, then Previous back to the start. | Hidden slides are skipped, and the last slide does not end the show. |
| TC-F-007-03 | Jump from slide 3 to slide 12. | PowerPoint shows original slide 12. |
| TC-F-008-03 | Share notes. Visit slides 1, 2 and 5. Turn sharing off. | The right notes, then an empty state, then nothing. The deck is not marked as changed. |
| TC-F-009-03 | Leave the phone locked for three minutes, then unlock it. Start a new show. | Elapsed time matches the computer, then restarts. |
| TC-F-010-03 | Use all three modes on a phone and a tablet with TalkBack. | Every control is announced and usable. |
| TC-F-011-03 | Turn Wi-Fi off, change slides on the PC, turn Wi-Fi on. | The phone shows the stale state, then the actual current slide. No command is replayed. |
| TC-F-012-03 | Run `DeckRelay.exe --mock` on a PC without Office. | The window and the phone both show that the content is synthetic. |
| TC-F-013-03 | Rotate the phone, set the largest font size, and use TalkBack. | No clipped controls, and state is announced without relying on color. |

## V1.1 checks

These block the release too, because it contains these features. Run them after the V1.0 checks.

| Test ID | Steps | Expected |
|---|---|---|
| TC-F-016-03 | Black out from the phone, then show the slide. Repeat with the B key on the PC. Change the slide with the PC keyboard while the screen is black. | The projector and the phone always agree. The slide is the same after resuming, and the phone's slide buttons are off while the screen is black. |
| TC-F-017-03 | Pair two phones. Give control to the second one, also while one of them has no Wi-Fi. Then revoke one phone. | Only the presenter can change slides, both phones show their role after reconnecting, and the revoked phone returns to pairing while the other stays connected. |
| TC-F-018-03 | In the companion window, pair two phones. Ask for control on the viewer, dismiss it, ask again and give control. Allow and withdraw notes. Revoke one phone, then all. Use only the keyboard once, and Narrator once. | The list always matches the phones. Transfer and revoke ask first, and No changes nothing. The activity list shows device numbers and no names. |
| TC-F-019-03 | On two phones, set a shared countdown, pause and resume it. Lock one phone for two minutes, then unlock it. Turn its Wi-Fi off and on. | Both phones show the same time within one second. |
| TC-F-014-03 | Start `DeckRelay.exe --pointer`. Point at all four corners and the center with 16:9 and 4:3 decks, on a projector with a different scaling than the PC, and with Presenter View on. Click and type on the PC meanwhile. | The dot is where the finger is, only on the audience's screen, and disappears when the finger lifts or the slide changes. Clicks and keys reach PowerPoint, and closing it does not ask to save anything new. |
| TC-F-015-03 | Note the file's checksum. Start `DeckRelay.exe --drawing`, draw in all colors and both widths, undo, clear, change the slide, black out and end the show. Close PowerPoint and compare the checksum. | Lines match the phone. They disappear on clear, slide change and show end, and are hidden during a black screen. PowerPoint does not ask to keep or save anything, and the checksum is the same. |

## Also confirm

- Opening PowerPoint while DeckRelay already runs works normally, also with a cold start and by double-clicking a deck (BUG-0001).
- Closing PowerPoint, with and without a show, ends its process in Task Manager while DeckRelay keeps running.
- Opening a modal dialog in PowerPoint shows the busy state and recovers.
- Windows asks for firewall access on the first Start. Allow private networks only.
