# The new style — what the mockups became, and what did not fit

**In progress.** The mockups are in `docs/ui-design/`: a colour sheet, the chat window, the start
screen, and four dialogs. They are a different design language from the wireframes in the proposal —
dark room rail, white cards on a Paper window, one blue primary action per window, avatars in the
member list, amber used as a mark and never as text on white. This note records what each mockup
turned into in code, in what order, and every place where the code could not do what the picture
shows.

## Where the colours live

`src/Lantern/UI/Palette.cs`. The eight colours are the sheet's hexes, unchanged, and `PaletteTests`
asserts them one by one, then asserts the *rules* printed beside them: the amber is a surface and
never an ink on white (2.2:1 there), the darker amber is the one allowed to be text (6.2:1), Signal
Blue carries buttons/links/selection (5.8:1), status is blue-for-connected, Ember-for-pending,
Graphite-for-offline.

One tone is not on the sheet: `Haze` (#9299A5), for placeholders, disabled controls and secondary
lines on a dark surface. It is Graphite mixed 42% towards Paper rather than picked, and pinned
between "still legible" (2.9:1 on white) and "still clearly not the body" (Graphite is 7.5:1).

`TranscriptStyle` took the new inks with it: the card is `Palette.Card`, what somebody typed is
Midnight (the old black is gone from the app; 17.4:1 is more readable than 21:1 and the palette has
no black in it), the who-and-when line is Graphite, and a join/leave notice is Harbor over Graphite.

## Increment 1 — the window is paper, the conversation is a card

`ChatForm`: `BackColor = Paper`, `ForeColor = Graphite`, the two column headers Graphite, the status
line Graphite, `rtbChat` and `txtMessage` Midnight on white, **Send** Signal Blue with white words
(and `UseVisualStyleBackColor = false`, because a coloured button that still asks the visual style to
paint itself keeps being grey).

A photograph taken after this step: the window is Paper, and the transcript, the box, and both lists
are white cards on it. Which is the whole difference between the old layout and the new one — and the
reason the sheet has two near-whites: `Paper` is the room, `White` is a card, and a window that is one
flat white has nowhere to put a card.

### One test that went green for the wrong reason

The first version of the colour test looked up controls by walking `Controls`. A status bar's labels
are `ToolStripItem`s and sit in no `Controls` collection, so the finder answered with *the form*, and
"the status line is Graphite" passed while the status line was still black. Fixed by searching the
strip as well and by throwing when a name is not in the window at all. Worth writing down: an
assertion that cannot fail is worse than no assertion, because it is read as evidence.

## Increment 2 — the room rail

`pnlRooms` is Midnight and flush with the window: `tableLayout.Padding` went to zero and the three columns have no
margins of their own, because a column with paper all the way round it is a card, and the plumbing is not a card.
The middle column is a white card, and the member list now sits on the window's own paper rather than in a card of
its own — three surfaces with three different jobs, where before everything was the same white.

`lstRooms` is `OwnerDrawFixed` and drawn in `ChatForm.LstRooms_DrawItem`: a row's band is six pixels in from the
rail and round-cornered, the chosen room's band is Harbor with an amber "#" and its name in white bold, and every
other room is a grey "#" with a Mist name. The bold face is made once and handed back when the window closes,
because a font per row is a handle per row. A dotted focus rectangle is drawn when the list has the keyboard — the
mockup does not show one, but the keyboard is a separate fact from the room you are in and a person tabbing along
the rail has to see where they are.

`TranscriptLayoutTests` had to change, and that is worth saying plainly: it used to assert that the transcript,
the message box and both lists were one colour. That rule was right for the old window and is wrong for this one,
which is the point of the increment. It now asserts the pair that must still match (conversation and message box)
and names the two that deliberately do not.

### A bug the rail turned up, which no test could have caught

The host's **New** and **Delete** buttons, and the client's **Leave**, were invisible. They were created, added to
`pnlRoomActions`, enabled, and wired to tooltips, Ctrl+N and Ctrl+D — and the strip that holds them was *anchored*
to the right edge of a header 178 wide at x=178, so it sat outside the header, and its children with it. Four
tests asked whether those buttons existed; none asked whether a person could see one. The mockup's "+" drawn in
that corner is what made someone look.

The fix is to dock the strip to the right edge instead of anchoring it, and to give it a width rather than
`AutoSize`: a flow panel docked right and told to size itself to its contents keeps its left edge and grows
rightwards, out of the container — which is how a docked strip ended up wider than the column holding it.

The keeper test asserts the button is inside its strip's rectangle on screen and that a `WindowFromPoint` at its
middle names the button's own window. **It was written after the fix, not before it** — unlike everything else in
this note, and said here so nobody reads it as red-first discipline. What it really pins is the class of mistake:
`Find(form, "btnNew") != null` is not evidence that a control is on the screen.

### Two mistakes of mine, in the new tests

* A pixel test counted "pixels close to Harbor" to find the chosen row's band, and got 3 — then a passing count
  for the wrong reason, because the anti-aliased edge of a light letter on a Midnight rail passes within 24 of
  Harbor on every channel. Measured as the longest unbroken *run* of the colour across the row instead: a band is
  wide, an anti-aliasing edge is one pixel. Similarly "is a name drawn here" is asked as brightness, not as the
  ink's exact colour, because subpixel text rendering does not produce the colour the code asked for.
* `control.RectangleToScreen(control.Bounds)` was used to compare two controls in different parents — and
  `Bounds` is in the *parent's* coordinates, so the control's own offset is counted twice and the test reported
  the button 90 pixels away from its own container. The helper maps through the parent, which is the same trap the
  bottom-border measurement fell into in v1.7.

**727 tests, no warnings.**


## What the mockups show that the code cannot do yet, or cannot do at all

* **HOST next to a sender's name.** Knowable in the host's own window for the host's own messages,
  not knowable on the link for anybody else's: nothing on the wire says which participant is the
  server's owner. Either the wire says it (a flag on `JOIN`/`MEMBER_LIST`) or the tag stays where it
  is honest.
* **"Offline" in the member list.** The member list is who is connected; somebody who is not connected
  is not in it. So the mock's grey row describes a state this program does not have.
* **Search and export icons above the transcript.** Two buttons in the mock with no behaviour behind
  them anywhere in the work order. Not added: a button that does nothing is worse than no button.
* **Rounded corners.** The mock is full of them; WinForms draws rectangles. A `Region` is available and
  corners come out jagged (no anti-aliasing), so cards are drawn with their own borders instead where
  it matters, and this is listed rather than pretended away.
* **Type sizes.** The mock's body text is about 11pt; the app's is 9.75pt in the same 984×546 window.
  Sizes were left alone rather than making the columns overflow — the sheet's own instruction is
  "inside the Windows Forms app, use Segoe UI", which this app already does.

## Known, found on the way, not caused by any of this

`FileTransferTests.AFileFromAClientsWindowReachesTheHostAndTheOtherClient` failed once in a full run
with an `ArgumentOutOfRangeException` from `Frame.MemberList`: `ChatServer.SendMemberList` projects
`room.Members` — an `ObservableCollection<User>` another thread mutates — into an array outside the
room's gate. It passes on its own and passed the next full run; it is a real race in the snapshot, not
in the test. Fix belongs in its own commit: take the snapshot under the room's gate.
