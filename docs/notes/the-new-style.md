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


## Increment 3 — the people in the room

`lstMembers` is owner-drawn like the rail: a disc with the person's initial, their name, and something on the right
that says how they are doing. The discs are three dark blues chosen from the name, so the same person has the same
disc in every window and across a refresh; the accent is deliberately not among them, because in this window the
accent marks the room you are in and a disc is not that. The initial is not the identification — the name is written
beside it in full — so two people landing on the same colour is a repetition rather than a confusion.

Status follows the sheet's rule that a colour is never alone. Being connected gets a blue dot (a dot is an icon, and
fifteen members each spelled "connected" is noise). ~~A file still arriving from somebody gets the word **Receiving**
in the darker amber, not the bright one: the bright accent is a surface and would not be readable as a word.~~ That
last part was asserted, because it is the part a later change is most likely to quietly drop - and the change that
dropped it was a decision, made in `the-question-asked-twice.md`: a transfer is not a property of a person. It
belongs to a file, which has its own entry in the transcript with its own name, its own size and its own progress,
and it can be happening from two people at once, which one row beside one name could never have said. The column
draws the dot and nothing else now, and `APersonWithAFileComingInIsDrawnLikeEverybodyElse` requires it to be the
same picture down to the pixel either side of a file starting to arrive.

Two things the mockup draws that this program is not told, and so does not draw. There is no "Offline" row: the
member list *is* the list of people connected to the room, so somebody who is not connected has no row to grey out.
And there is no "Host" group with an amber HOST against one name — nothing on the link says which participant owns
the server, and drawing it only in the host's own window would make the two windows of one room look like two
different rooms. Both are written in the code where a reader would next reach for them.

### What the count in the header was doing

The mockup's header says `MEMBERS · 4`. Ours already built the string `Members (3)` — but only inside
`if (CurrentRoom is not null)`, and that block ran on a room *change*. A window that opens already in a room listed
three people and a header that had never counted them. The count now travels with the rows, in `ShowMembers`,
because a header that disagrees with the list underneath it is the same class of bug as an invisible button: the
data is right and the window says otherwise.

### And the trap I fell into twice

The probe that took the picture of this column saved an all-black strip. `panel.RectangleToScreen(panel.Bounds)`
adds the panel's own offset twice — `Bounds` is in the parent's coordinates — so the capture asked for a rectangle
no window occupies, and an uninitialised bitmap is black. That is the same mistake the increment-2 note describes,
made a few hours later, in a throwaway probe. It is worth recording because the tell is the output's *blankness*:
a measurement that comes back uniformly empty is more likely to be the measurement than the thing measured.

**731 tests, no warnings.**


## Increment 4 — the questions

The four dialogs are the parts of the program a person reads hardest and shortest, and the mockups give them a shape
the code did not have: a white body, a paler footer band under a hairline, an outlined **Cancel**, and one filled
button that says what it does - **Create room**, **Delete room**, **Quit server**, never *OK*. The confirmation also
asks its question twice, in two sizes: the question as a heading, the consequence underneath. Both strings have
always been passed to the dialog; the question used to be drawn only in the title bar, where nobody is looking when
they decide.

A destructive question now draws a warning triangle in a wash of the accent. The wash is not the message - the
triangle and the words beside it are - and the button wears the *darker* amber, not the bright accent, because the
bright one is 1.9 against white and cannot be written on. `destructive` is not a colour choice in this code: it is
the program saying "this cannot be undone", and the shape, the ink and the button all follow from that sentence.
Building something gets the primary blue instead, so the warning colour cannot leak onto a dialog that creates.

Small things the mockups asked for that the framework had to be talked into:

* A text box cannot have a coloured border, so the blue edge is the panel underneath it - one pixel of the primary
  colour, with the box docked into it. Docking needed `Multiline = true`: a single-line box keeps its own height and
  leaves the frame showing underneath, which is how a 1 px edge came to be a blue shelf. Enter was already taken by
  the key handler, so multiline cannot smuggle a newline into a room name.
* The example - `e.g. Lab 204` - is `PlaceholderText`, inside the field, which is where the mockup prints it.
* The quiet grey of the sheet's hint line stays Graphite: Haze is 3.1 against white, and that line is a sentence
  somebody has to read.

### A font mistake worth keeping

The first versions set `Font = SystemFonts.DefaultFont` on the dialogs. That is not the font the program uses - it is
the *system's* default client font, Microsoft Sans Serif 8.25 - so the dialogs came out typeset differently from the
window that opened them, and the form's own `AutoScaleDimensions` no longer matched. The heading face is now built
from the owner's font (`DialogChrome.HeadingFont`) so a dialog can only ever look like the rest of the program, and
the font it creates is disposed when the dialog closes, because a font is a handle.

### The flake, and what it really meant

`DialogStyleTests` passed on its own and failed in a full run: `WindowFromPoint` at the middle of the Create button
named a window that was neither the button nor its footer. It was another test's window - xUnit runs test classes
side by side, and this suite opens a lot of windows. Moving the dialog to a quieter corner of the screen moved the
failure rather than removing it, which is the tell that the instrument was wrong and not the position.

The honest reading: `WindowFromPoint` measures the whole desktop. A test that uses it cannot be run next to another
test that uses it. So the three classes that aim a pointer at the screen - `DialogStyleTests`, `RoomRailTests`,
`IncomingFileUiTests` - are now one collection with `DisableParallelization = true`, in
`OneWindowAtATime.cs`, which says why in its own note. Tests that measure a control's own drawing (`DrawToBitmap`)
stay parallel, because they do not care what is on top of the control. The two earlier full-suite passes of the
rail test were luck about where Windows happened to put its windows, and that is written down rather than hidden.

**737 tests, no warnings; three full runs in a row green.**


## Increment 5 — the card the message is written on

The mockup's bottom of the middle column is one rounded outline holding the tools, the words and Send, with a line
underneath saying what the keys do. Before this the same parts were three flush panes - which was tidy, they lined up
with the transcript exactly - and drew the window as plumbing rather than as a place to write.

The card is painted, not bordered: `PnlInput_Paint` fills the panel's rectangle with the window's paper, fills a
rounded path over it with the card's white, then strokes that path in Mist. The paper underneath is not a background;
it is what makes the corners read as round, because the panel's own rectangle is square and nothing clips it. The
contents are inset past the corner arcs, and the message box loses its own border - inside a card, a second frame
reads as a box inside a box.

Two follow-on changes that were easy to miss:

* `ComposerStyle.ToolOffColor` was `SystemColors.Control`. The tools stood on the window's grey, so "off" was the
  absence of a mark. They stand on the card now, and a grey tool on a white card looks disabled - so the off colour
  is the card's white. `StyledComposerTests` compares Bold's button against those two constants rather than against
  literals, which is why that change went through the existing tests without touching them.
* `pnlInput.Margin` went back to the transcript's `(3,3,3,0)`. v1.7 zeroed it because the *box* was meant to be flush;
  now the card is the thing that must be flush, and it was sitting 3 px to the left of the conversation - reported by
  the parity test as "the card starts -3 px in from the transcript", which is a good sentence to have in the log.

### Three v1.7 parity tests restated, and why

`WireframeParityTests` is the record of what the window is required to look like, so the changes are made there in
words and not quietly:

* the box and Send used to be flush with the transcript because they *were* the column, with nothing drawn around
  them; the card is now what lines up with the conversation, and the box, the tools and Send are measured inside it;
* the three columns still end on one line, but the middle column's last row is the line about the keys, not the
  message box - the card stops short of the bottom so that sentence has room, and the test says so and asserts that
  the card is above the hint rather than level with it.

The card's contents turned out to need the padding twice over: the panel's own `Padding(9,2,9,6)` inside the outline,
and the column's 3 px margin outside it. That is the difference between a frame and a border.

### What looking caught that no test did

Send's plane was drawn at `ComposerStyle.PicturePixels(btnSend)` - a size derived from the button - and this button
fills a row, so the mark ate the whole width and left the word to be written down the side, one letter to a line:
*S e n d*. The test asserted the image was present, the text still said "Send", and the relation was image-before-text;
all three passed while the button was unreadable. The plane is now sized from the button's *font*, and the mistake is
recorded here because "the assertion you wrote is about the property, not the picture" is the kind of error that will
be made again.

And the desktop is still an instrument that can be disturbed: with the hit-test classes now in a serial collection,
the dialog test still failed at (10, 420) - a console window owns the lower left of this screen and had been named by
`WindowFromPoint` the whole time. The box goes to the top-right corner of the working area now.

**743 tests, no warnings.**


## Increment 6 — the start window introduces the program

`Start screen@1x.png` is not a list of controls, it is a programme introducing itself: the lantern and the name and
one line about what the program does; the nickname asked for over a white field; and the two ways into a chat as two
cards, each with a heading, a sentence about what its button does, and the button inside the card - "Host a chat /
Start a server on this PC. Others nearby can scan for it and join. / **Start server**", and "Join a chat / 2 servers
found nearby" with the list of chats and **Join**. Before this the same parts were loose controls on grey: a nickname
box, a hint, three buttons in a column at the right, and a list that drew a blue bar over whatever was chosen.

Nothing about the behaviour moved. Every control keeps the name `StartupFormTests`, `StartupScanUiTests` and
`ClosingTheChatWindowTests` reach for, and the scan, the join, the packing-up of the last chat and the status line all
work the way they did. That is the point of doing this window as a restyle rather than a rewrite.

Three helpers came out of it and are worth knowing about:

* `DialogChrome.Card` / `DialogChrome.Rounded` - the paper-behind, white-on-top, hairline-round painter the composer
  card already had. The chat window now calls it too, so there is one card painter in the program rather than two.
* `ToolIcons.Bluetooth` and `ToolIcons.Refresh`, drawn in code like every other mark here. The rune is one continuous
  stroke - stave and the two arms that cross it - because two triangles that happen to touch do not read as a
  crossing. The refresh arrow leaves a gap in the ring and puts the head in it: a closed ring with an arrowhead
  somewhere on it reads as a clock, and a clock on a button promises something about time.
* `Palette.SelectedWash`. `Palette.AccentWash` is the amber behind a destructive dialog's warning badge, and the
  first drawing of the new chat list painted its chosen row with it: an ordinary choice, in warning colours. The
  chosen row has its own tint of the primary blue now, and `PaletteTests` keeps the two washes apart - the test says
  so in its name, because both are pale washes and reaching for whichever one the palette already has is the easy
  mistake.

`DialogChrome.Filled` buttons now change fill and ink when they are disabled. A flat button keeps its solid colour
when it cannot be pressed, which means the mockup's solid blue **Join** sits there looking pressable before anything
has been chosen - the mockup only ever draws these buttons awake.

### The hit tests: what handle 1580768 was

`Pointer.AssertReachable` is new, and the three test classes that used to ask the desktop now use it. The reason is
worth more than a line: for several increments, hit tests on this machine failed with a message like

    a click at {X=1186,Y=256} for btnOk ... hit=1580768

and always the same handle, whatever window was moved where, whatever `BringToFront` or `TopMost` did. A probe asked
that handle what it was: `GetAncestor` returned no root, `GetClassName` and `GetWindowText` came back empty,
`GetWindowRect` answered `(0,0,0,0)`. It is a window belonging to another process at higher integrity, sitting over
the middle of the screen - a process this one is allowed to name and not allowed to describe. So the desktop's answer
was unusable, and every test that asked it was at the mercy of where the window happened to be placed.

What those tests actually need is answerable inside the process: the control is inside its own window's client area,
inside the working area, and in front of nothing that the same window owns. `Control.GetChildAtPoint` does the hit
test the window itself would do. It does not recurse - it names the child of the container asked about - so the walk
goes down one container at a time, which incidentally proves the button belongs to the panel the mockup put it in.
The rail test immediately showed the walk was one level too shallow on its own: `tableLayout`, then `pnlRooms`, then
`pnlRoomActions`.

One trap this ran into on the way, and it is the same one recorded before: `button.RectangleToScreen(button.Bounds)`
counts the button's own offset twice, because `Bounds` are in the parent. Asked that way the button landed 468 px to
the right of where it is and the test complained it was outside its own window.

### What looking caught that no test did

The **Join** button hung 10 px out of the bottom of its card - `Anchor = Bottom | Right` pins a control to a height
the card does not have - so it was drawn half on the card's outline and half on the window's paper, and its bottom
was cut off. It was reachable, it was inside the window, and every structural assertion passed.

**748 tests, no warnings.**


## Increment 7 — the conversation is typeset

`Chat window — redesign@1x.png` draws the middle column the way a book is typeset rather than the way a log file
is. Six things in it were decisions to carry over, and one of them was a change to something that already had a test
saying the opposite.

* **Who spoke comes first, in the window's own bold and ink.** The old headline was `[2026-03-07 14:05] User 2`:
  a bracket, a date, a time, and the person's name at the end of the line where a reader scanning the column looks
  for it last. The name now opens the entry and the clock sits beside it in the colour that recedes.
* **The name is not the message's colour or the message's size.** A nickname that came out large, red and bold
  because the message happened to ask for that would read as somebody shouting their own name, and the message's red
  would end up meaning two things at once - "this person" and "this bit matters".
* **The day is named once, in the middle of the card, where the day changes** - `星期一, 2 三月` on this machine,
  `Saturday, 2 March` on an English one, because the format asks for the day's name in the reader's own language.
* **A join, a leave or a removal stands on one centred line, words then time**, with no name invented to head it.
* **An entry's words hang under the name above them** rather than against the margin, and a line that wraps keeps the
  same left edge.
* **A notice is not given a name to speak**: `HeadlineName` is empty for one, and the clock is all the scaffolding it
  has.

### The date, which is the part that had a test against it

`TranscriptLayoutTests.TheHeadlineCarriesTheDateBecauseAChatStaysOpenAcrossAnAfternoon` was written for a real
problem: a chat stays open across an afternoon, and a line that says only `14:05` cannot answer "was that today?".
The answer it chose - the whole date on every entry - answered the question forty times, made the scaffolding louder
than the conversation, and buried the thing being asked. The question is still answered. It is answered once, where
the day turns.

So eleven tests that recorded the old shape were restated rather than deleted, and the restatement is the honest part
of this increment: the date test keeps its reasoning and now asserts that the headline does *not* carry a calendar;
`AssertHeadlineAbove` stopped requiring a bracket and started requiring a name at the start of the line and a clock
at the end; three tests that found an entry's headline with `line.EndsWith(sender)` now find it with
`line.StartsWith(sender)`, which is a good sign in itself - the thing a reader scans for is now at the beginning of
the line where scanning finds it.

### Two places the window disagreed with itself, both found by looking

**The gutter arrived one paragraph too late.** `SelectionIndent` was set before the line break that ends the
scaffolding's own line, and an indent belongs to the paragraph it is set on - so the *headline* was indented and the
body landed against the margin. Every structural assertion passed; the photograph showed entries that were not
hanging at all. A probe with three indent values and the RTF beside them is what said where the indent had gone.
The other half of the same trap: setting the selection - which every write does, to get to the end of the text -
throws away the formatting pending on it, so the gutter cannot be asked for once per paragraph. It is a field, put
back on every move.

**Centring leaked downwards.** A rich text box takes a paragraph's alignment from what was set when its line break
was written. The day divider is centred, and so was the entry under it: `Amira 11:12` and its body, in the middle of
the card. The photograph showed it; the tests did not, because none of them had asked where a body begins after a
centred line. Now every entry asks for the left edge by name, and
`ACentredLineDoesNotLeaveTheEntryUnderItCentred` measures three bodies - one after a notice, one after another
notice, one after a day change - and refuses any that drift further in than the gutter.

### What the mockup draws that this increment did not

The mock has a **disc with a letter beside every sender's name** in the transcript. The mechanism exists - the colour
faces are already inline pictures written into the same RTF stream - so this is not blocked, it is simply the next
increment's work, and drawing it here would have meant a second change to the entry's line before the first one had
been read by a person.

**753 tests, no warnings.**

---

## Round corners on the things you press

Asked late in the redesign: "some round edge parts are missing". The cards and the dialog panels had their
rounded outlines from the first increment. What never had corners were the buttons.

### They were cut, not drawn

Every button that looked rounded had been given a `Region`: a path with rounded corners used as a clipping
mask - `RoundCorners` did that, and `StyleComposer` did it to `btnSend`. A clip does turn a square into a
shape, and it is what most people reach for. Three things are wrong with it:

- the edge is jagged, because clipping has no anti-aliasing: at a radius of 8 the corner is a staircase of
  three pixels, and a staircase reads as a bug in a design that is otherwise all curves
- it clips the border along with the corners, so an outlined button loses its stroke exactly where the curve is
- nothing in it comes from the palette: the fill is whatever the theme decided

The mockups draw pills. A pill has to be painted.

### `DialogChrome.Round` paints a button instead of clipping one

The button is told to paint itself. Four consequences were not obvious until they were photographed or
measured:

- **the words have to be painted again.** The theme paints the text and the image *before* the button's own
  `Paint` runs, so the shape is laid over them. `Round` redraws the text - in the button's font, aligned as
  the button would have aligned it - and redraws the image, both in the right colours. That matters for
  `Send`, whose plane is a bitmap drawn once at construction
- **the system still tracks the mouse underneath.** A custom-painted button is still hot-tracked, and the
  theme's hover is a blue wash: left alone, hovering `Send` painted Windows blue over Lantern blue. So
  `BackColor` is set to the hover colour, and the ring of pixels the shape leaves outside itself matches the
  body instead of showing through to the theme. Pressing is the same story
- **nobody draws focus any more.** The theme's focus cue went away with its painting, so `Round` draws a
  dotted ring inside the shape, in a colour derived from the fill - the same grey ring is invisible on a
  dark button and barely there on a light one
- **an outline has no fill of its own.** `Quiet` paints the surface behind the button inside the stroke, not
  white; that is why the mockup's Cancel reads as part of the footer rather than as a card stuck to it. The
  surface is inherited from the parent, and where a panel sits in between - the strip the file-offer buttons
  live in - it has to be named

Disabled buttons are painted in `Mist` with `Quiet` ink, which is how the mockups draw them. `BackColor`
alone would have left the words black on pale grey.

### Proof: corners, and the arc between them

`src/Lantern.Tests/Painting.cs` measures three things for every shape: the pixel outside the corner is the
surface and not the fill; the pixel at 45 degrees into the corner is inside the shape, which only holds if
the corner is curved; and the arc rises monotonically from the corner towards the middle of the side.

The third test fails on a small radius. At 8, with a 3px sampling inset, the inset is outside the curve on
both axes; measured at 2px it rises 3, 5, 7, 8 ✓

Comparing colours is done with a tolerance of 10 per channel rather than `Assert.Equal`: `Color.FromArgb`
and `Color.FromName("white")` are equal in RGB and unequal as `Color` structs, and a corner pixel that
matches is not a finding about the drawing.

`DominantInterior` takes the *most common* interior colour rather than one sample: the letter `S` of "Send"
is about 140 dark pixels and one of them sat exactly where the sample was taken. A letter is bigger than a
corner, so a shape is identified by its majority colour ✓

For buttons, `DrawToBitmap` is enough to see all of this, because a `Paint` handler does run for it. That is
the opposite of the RichEdit finding in [the right third of a photograph](the-right-third-of-a-photograph.md)
- a control painted by a theme returns almost none of its glyphs that way - and the difference is which half
of the painting belongs to the control.

### The last square corner was hiding in a state

~~The strip that asks what to do with an arriving file was still a grey band with two system buttons on it. It
appears only while a file is coming in, so no screenshot of the ordinary window showed it, and it went
un-styled through six increments. It now wears `AccentWash` - the same amber the warning badge is painted
with, because it means the same thing: the window wants an answer - with `Save to…` filled and `Decline`
outlined, both with corners. The `FlowLayoutPanel` inside it had to be told the wash too, because a flow
panel inherits the system's grey and showed as a pale box inside the band.~~

**Superseded - see `the-question-asked-twice.md`.** Styling it was right at the time and keeping it was not: it asked the question the file's own entry in the transcript was already asking, one floor above it, in a place where a file has no name of its own, and it could hold one arrival at a time. The band is gone and the asking lives on the card. What the episode leaves is a rule worth keeping: an unstyled corner is a clue that a piece of the window nobody looks at any more is still in it.

Two tests carry the lesson:

- one existing test asserted `btnSend.BackColor == Card`, which was true when a button was a flat background
  and false now that its colour is a painted thing. Asserting a colour by reading `BackColor` asserts what
  was *requested*; the pixel tests assert what arrived
- after the Send button was painted, `TheChatWindowWearsTheNewStyle` failed with the corner showing `Mist`
  instead of `Card`. The window in that test had never been given a room, so Send was disabled, and a
  disabled button is now painted in the disabled wash - correctly. A pixel test can only see the state the
  control is in, so the test had to enter a room first, and its assertion became a description of which
  state was being photographed

**758 tests, no warnings.**


---

## The start window had to fit itself

The next report from the running program was about the start window: "the buttons are covered by other
widgets, and the edges of the round parts are missing". Both were one fault, and it was not a painting
fault - the six style increments had painted that window carefully and had never asked whether its parts
fit the card they were put in.


### What the numbers said


Three overlaps, all of them a designer's coordinates being a few pixels generous:

| | |
|---|---|
| `lstServers` x `btnJoin` | the list of chats reached y=212, the Join button started at y=202 - **10px of the button, its whole top edge and both top corners, was under the list** |
| `lblNickname` x `pnlNickname` | the label's box hung 5px into the nickname field's card, over its top outline |
| `lblTitle` x `lblSubtitle` | the 20pt title's box reached y=55, the subtitle started at y=48 |

The first one is the reported symptom exactly. The list box was nearer the front than the button, so it
painted its white over the top of the button - and a button whose top edge is hidden is a button whose
rounded corners are missing, which is how it was described.


### Why the corner tests could not see it


The chat window's rounding tests - added a few commits earlier - ask what colour the pixels around a
button are. On this window that question has no answer worth having: the list box is painted the same white
as the card it sits in, so where it covers the button, the pixel just outside the button's curve is still
card-coloured, and the test passes over a hidden corner ✓

So the question becomes *who owns this pixel*, which the window can answer. `Pointer.AssertEdges` asks for
each of the four corners, and `Pointer.AssertUncovered` walks the whole perimeter three pixels at a time;
both go down the container chain one step at a time with `GetChildAtPoint`, because that call does not
recurse - it names the child of the container asked about. The first run said it better than any
description: *"the top left corner of btnJoin belongs to lstServers, not to the button"*.

(This is the same hit-test the window itself uses, and it is process-local, which is what makes it usable
here at all - the desktop's own `WindowFromPoint` cannot be trusted on this machine, which is the story of
[what handle 1580768 was](#the-hit-tests-what-handle-1580768-was).)


### Two things that make an overlap permanent


- **Anchors freeze the mistake.** Both the list and the button are anchored to the bottom edge of the card -
  the list to grow with it, the button to stay by the bottom edge. Distances to the bottom are what get
  preserved, so a starting overlap is kept at every window size. The claim is therefore made three times: as
  designed, stretched to 880x700, and shrunk to the smallest the window allows ✓
- **AutoSize grows a label towards the button.** A label that is as wide as its words happen to be is a label
  that grows with whatever font Windows is drawing with, and the direction it grows is into the button beside
  it. The label is also the earlier child, so it is the label that wins. The sentence is told its width
  instead (`AutoSize = false`, anchored left and right so it widens with the card), and the test measures the
  words against the room they were given with `TextRenderer.MeasureText` - so a font change that would push a
  sentence into a button fails a test rather than covering a button.

The overlap claim itself is deliberately written without reference to which control is on top: which one
wins today is decided by child order, and child order is not something anybody intends to keep.


### The same question, asked of the chat window


Probing the chat window for the same fault found one apparent case, and it turned out to be the exception
that teaches the rule: the file-offer strip is docked to the top, and while it is *hidden* it still holds a
rectangle inside the three columns' area. An invisible control covers nothing - the layout gives that area
back to the columns the moment it appears - so hidden controls are left out of the claim.

Whether the layout does give it back is decided by the docking order, which is exactly the kind of thing a
later polish pass undoes, so it is pinned: `TheOfferStripTakesItsPlaceRatherThanCoveringTheColumns` starts a
file arriving and asserts that the columns start below the strip and that no two visible things in the
window are painted on top of each other.


**764 tests, no warnings.**


### The shared file was still wearing the old window

Reported by hand: *the shared file rendered in the transcript is not the same as the new design.* It was right,
and the reason is that the entry was designed in v1.4, before this window had a palette to write in.

### What the mock says

`Chat window — redesign@1x.png` has one entry that is not a sentence, under the line *"Here's the whiteboard
from this morning."* Measured:

| The mock's attachment | Measured | This window already had |
|---|---|---|
| Card the attachment sits on | `#DDE3EA` | `Palette.Mist` (`Hairline`, `SelectedOnLight`) - same value |
| The mark drawn on it | `#4A5568` | `Palette.Body` - same value |
| The caption | `whiteboard.jpg · picture` | nothing like it |
| The card's corner | about 8 at 1× | `DialogChrome.Corner` - same value |

So the new design was already expressed in tokens the program owns. What was in the transcript was not:

```
[file] deck.pdf (4,096 bytes)          ← a log marker and a byte count
[page outlined in #1F4E79, rules #6E6E6E, on white]
```

Two colours in that mark were chosen in v1.4 and appear nowhere in `Palette`; the caption is the message's
`Preview`, which is a debugging string; and the size is counted out in bytes at the reader.

### What it says now

```
deck.pdf · PDF · 4 KB                  ← the name in the entry's ink, the rest in the window's quiet ink
```

- `TranscriptStyle.FileName` and `TranscriptStyle.FileNote` split the caption so the name carries
  `TranscriptStyle.ContentColor` (the entry's ink) and ` · PDF · 4 KB` carries the new
  `TranscriptStyle.NoteColor` (`Palette.Quiet`) - the same relationship the clock has to a name above it.
- `TranscriptStyle.SizeInWords`: `310 bytes`, `4 KB`, `45 KB`, `4.0 MB`, `2.0 GB`. Bytes are counted only when
  there are few enough to count.
- The word for what the file is stays the extension in capitals, because it is the *same* word written on the page
  beside it (`FilePlaceholder.Label`) - one rule for both is the only way they cannot disagree.
- A photograph gets the same caption shape, in the mock's own word: `sunset.png · picture · 70 bytes`. Leaving
  `[image] sunset.png (70 bytes)` beside a captioned file would have been half a fix.

`Message.Preview` keeps its raw form. It is a domain string and it cannot know about `FilePlaceholder`, which is
UI; the transcript's wording belongs to `TranscriptStyle`, which is where it now lives.

### The mark: a page standing on a card

`FilePlaceholder` draws a `Palette.Mist` card with an 8-pixel corner, and the page on top of it in `Palette.Body`
ink with `Palette.Quiet` suggested lines - one ink for the mark, as the mock has one. The bitmap went from
40 × 46 to 56 × 56 with 8 pixels of air, because the first version of this kept the old size and the page covered
all of it: the measurement asked for the card along a column and got zero card pixels, since the page was standing
where the card should have been visible. A card with no air around it is a background colour.

### Where it departs from the mock, on purpose

The mock centres the mark above its caption inside one wide card. A RichTextBox cannot do that and keep the words
as words, and the words staying words is worth more than the layout: they are selectable, they are what a right
click near them is about, and they are readable by anything that reads a screen aloud. So the caption stays text
and the card becomes the tile the mark is drawn on. The mock's card, its slate mark and its caption are all there;
the arrangement is the one a text control can hold.

### Four tests that had to be re-said, not deleted

- `[file] deck.pdf` and `[image] sunset.png` were the needles several tests used to find an entry's own picture in
  the transcript. They are now `deck.pdf · PDF` and `sunset.png · picture`.
- `ThePageIsDrawnRatherThanAssumed` used to count "not white" pixels and require white to win, which the card
  breaks by design (the card is not white). It now measures three materials in their own places - card, page, ink -
  and keeps the claim that the page is mostly paper *inside the page*.
- `EverythingDrawnOnItCanBeReadOnTheTranscript` pinned two hexes from v1.4; the contrast claim is now asked of
  `Palette.Body` against both grounds it sits on (the page and the card).
- `IncomingFileUiTests` and `ShareButtonUiTests` searched for the old captions.

Nine claims in `SharedFileCardTests` went first and all failed, including the four sizes; `310 bytes` passed
against the old wording by accident of phrasing, which is what a byte count and a spoken size have in common.

### Superseded, a few days later

The argument under *"Where it departs from the mock, on purpose"* - that the caption must stay text - did not
survive the mock. The card won, the words moved inside it, and the cost named there is now paid for real: a
shared file's name is no longer selectable, searchable text. What it bought is the button, which no sentence
can carry. See *"A shared file is a card, and the card has a button"* below.

## The pointer, the ring, and the line

Two things were reported by hand after the corners went round: **the hovered shadow is not
round**, and **the round edge's colour or thickness is not the same as other edges**.

**The hovered shadow was a square.** These buttons are `FlatStyle.System` with a Paint handler
on top, and the flat appearance carries hover and press colours - so the theme painted the whole
rectangle, a square, and then the handler painted the shape over it. The four corners of the
rectangle were left holding the theme's colour, which is the shadow the report described. The
fix is to stop the theme from washing at all: its hover and press colours are set to the surface
the button stands on, so its square is invisible, and the control's own `MouseEnter`, `MouseLeave`,
`MouseDown` and `MouseUp` set a `hot` and `pressed` pair that the handler draws with. The handler
fills the *whole* rectangle with the surface first - over whatever glow the theme managed to leave -
and then fills the rounded shape with a shifted colour.

Measuring that needed a real pointer. `DrawToBitmap` re-runs a button's Paint handler but sends it
no mouse messages, so a button that had never been hovered painted its resting state and the test
passed for the wrong reason; `Cursor.Position` alone proved unreliable. `Painting.RestAndHover`
brings the window forward, moves the real pointer, puts a `WM_MOUSEMOVE` at the button's handle,
and moves the pointer again - a pixel away - until the button admits it is hovered. Nothing is
faked: the loop only insists that a real pointer is really over a real control.

**The press lost its feedback.** The theme used to darken a button under the mouse; with the theme
turned off, pressing did nothing at all - measured as the middle of a button reading `#8F5200` at
rest and `#8F5200` while held down. So the shape moves: a filled button drops ten percent, an
outlined one four.

**An outline answers with its line.** The first attempt tinted the inside of an outlined button.
That failed in a way only a measurement could show: the outline's surfaces are the palest things in
the window - paper `#F6F7F9`, card white - which cannot be lightened (`Shift` asks `#F6F7F9` for
`#FFFFFF` and gets a wash of nothing), while darkening it enough to see took the inside to
`#E7E8EA`, darker than the hairline round it at `#DDE3EA`. The shape lost the only edge it had at
the moment the pointer arrived. So a filled button answers with its mass, and an outlined one with
its line: `Palette.Hairline` at rest, `Palette.Body` under the pointer, `Palette.Heading` while
pressed, and a two percent tint. The corner beside it stays the surface, so the heavier line is
still a round one.

**The focus ring curved the wrong way - and that was the second report.** The ring was drawn inside
the shape with a radius of half the button's height: 18 for a button 36 tall, in a shape whose
corners turn at 8. It curved out where the shape curved in. Measured along the top edge, the ring
sat 7 pixels below the edge just after the corner and 3 pixels below in the middle, so the window
had two round edges of different radii a few pixels apart. Now the ring is inset 4 and turns at
`min(Corner, height/2) - 4`: one line, two pixels inside the edge, the same distance everywhere.

The colour and the thickness were not the problem, and it is worth recording how that was shown.
The mockup's Cancel button has an outline of `#DDE2EA` a pixel across and its panel's edge is the
same colour again - one hairline for every edge in the window, which is exactly what
`Palette.Hairline` is and exactly what we draw. Drawing the path a second time, on the theory that
an anti-aliased corner carries less ink than a straight side, changed nothing measurable: the
darkest pixel on a radius-8 arc already reaches the stroke's full colour (1.00 of it, as do the
sides), and the count of tinted pixels along the turn did not move either. The heavier line was
left out, because a drawing should not keep a stroke nobody can measure.

**And one claim that was already true.** `Painting.AssertEvenOutline` - corners no fainter than the
sides - was written expecting to fail against the previous painter. It passed. The corners were
never faint; the reading that they were came from looking at a magnified photograph in which a soft
line looks thin. The claim stays as a guard, since a fifth dialog could still draw its edges a
pixel heavier than the first four, and it is recorded here because a test that passes before the
fix is information rather than a win.

## A shared file is a card, and the card has a button

The mock's attachment row was still wrong in the window. It read `deck.pdf · PDF · 4 KB` beside a page outlined
in navy - the wording from the previous increment, the mark from v1.4 - while `Chat window — redesign@1x.png`
draws the same entry as a **card**: 240 × 46, corners of 8, filled `#F6F7F9` (`Palette.Paper`) with a `#E8ECF1`
edge, a 30-pixel tile of `#E3ECFB` (`Palette.SelectedWash`) at the left carrying a document mark in `#1F5ED6`
(`Palette.Primary`), the name in `#0E1A2B` (`Palette.Heading`) with `48 KB · Excel workbook` under it in
`#4A5568` (`Palette.Body`), and a white 28-pixel square at the right with a blue arrow pointing down into a
tray. Measured off the mockup at its 1.415 scale and matched to this window's tokens, as every other increment
did.

`FileCard` draws that bitmap and nothing else - it is handed the name and the words, so a card and a sentence
about the same file cannot disagree; `TranscriptStyle` says the words (`48 KB · Excel workbook`, with
`KindWord` turning `xlsx` into "Excel workbook" and leaving `deck.psd` as a "PSD file" because a word nobody
chose is still truer than a word nobody recognises). `FilePlaceholder` is gone: 56 pixels of navy page with a
blue that appears nowhere in the palette.

**The button is why the card is worth the trouble, and a text control cannot have a button.** To a
`RichTextBox` the whole card is one character. So the span for a file entry remembers where the card was drawn -
`Cell`, `Across`, `Down`, filled in once when the card was made - and a click is answered by walking those
boxes: `DownloadAt` scales them by `DeviceDpi / 96` (RTF measures a picture in twips at 96 dots to the inch, so
on this screen the card is that many dots bigger) and asks whether the point is inside the button. A left click
there asks for a folder, exactly as the menu does; a move over it turns the pointer into a hand. The same rule
`PictureAtPixel` uses for a photograph, for the same reason: past a picture's middle the control stops reporting
the picture's character, so the pixels have to be asked directly.

**What that costs, said plainly.** A shared file's name is no longer text in the transcript. It cannot be
selected, it cannot be found by searching the window's text, and four suites that used to point at a file by
searching for its name now point at the entry by its headline (`LastEntryStart`) or by the card's own character.
A card is one character to a text control, and that is the price of the mock's row.

Six things the measurements said:

* **The arrow arrived as a smudge.** `ToolIcons.Download(16, Primary)` puts a pen of `pixels / 12` - 1.33
  pixels - onto 16 cells, and the card measured 8 pixels of `#1f5ed6` in the button with everything else reading
  `#6591e3`: a line a third of a pixel wide, all edge and no core. The glyph now strokes at `max(1.6, pixels/9)`
  (2.0 at eighteen cells) and the button reads as an arrow.
* **Near-white cannot show anti-aliasing to this suite.** The card's paper is six units from the ground it stands
  on, and its hairline is fifteen from the white outside it; the suite calls a pixel a different colour at ten
  units. So the blend along the card's arcs is invisible here, and `TheCardIsRoundAndHasAnEdge` says so in
  comment rather than asserting it: the corners are the ground's colour, and the hairline runs the whole way
  round each side - which a region clip would not leave.
* **The card is not on the line under the headline.** A `RichTextBox` keeps an embedded picture out of its plain
  text, so the line carrying the card reads as a space; and `GetPositionFromCharIndex` reports the card starting
  at x 27, not x 1, because the transcript's hanging indent applies to it like any other content. The helpers
  walk to the first line after the headline with nothing typed on it.
* **The hit test is the measurement.** `TheButtonIsWhereTheHitTestThinksItIs` walks a row of the bitmap for where
  the card stops being paper, and compares that with the rectangle `DownloadAt` points clicks at; if the drawing
  and the pointer drift apart by more than two pixels, a click on a card is answered as a click on a button.
* **A pointer shape needs a quiet screen.** `ThePointerTurnsToAHandOverTheButton` reads the control's cursor
  after a real move; it passed alone and failed in a full run, because another test's window was under the
  cursor. The suite joins the `"One window at a time"` collection, like every other suite that moves a pointer.
* **A regex in a verbatim string is spelled twice.** `@"\pict"` is not a pattern but a `RegexParseException`;
  the suite's other files write `@"\\pict"` and the new assertion had to be told to as well.

### The words on the card were ghosts, and the fix is two measurements deep

A card is a picture, and a picture is asked for in twips measured at 96 dots to the inch. The card was made 240
dots wide and asked to be drawn in a 240-dot box, so on a 125 or 150 percent screen the control stretched every
stroke of every letter. It is made at the screen's own dots now (`ChatForm` passes `rtbChat.DeviceDpi / 96`),
while `RtfPicture` is told to ask for the design's box - `Group(image, across, down)` - so the control draws one
dot for one dot wherever it runs, and the hit test is untouched because it has always known the design and scaled
it itself.

The words were also drawn with subpixel antialiasing: a red edge on one side of a stroke, a blue edge on the
other, crisp only where the glyph lands exactly. Stretched, the colours separate. They are drawn in grey now, and
the claim is that every word pixel lies on the straight line between its ink and the card's paper - a mixture of
two colours is always on that line, a subpixel pixel is off it however the pair is mixed. Two traps on the way:
the first measure compared channels and failed on the palette itself (the window's greys are faintly blue -
`#4A5568` differs by 30 units between its red and its blue), and the projection divided two integers, truncating
every fraction to zero and reporting 260 units of error for a pixel sitting on the line. 559 off-line pixels
before, 0 after, and the same measure finds the same words drawn with ClearType full of pixels off the line.

One more thing the card left behind: a blank row between the name and the card. The entry wrote a line break to
separate its caption from its picture, and the break stayed when the caption moved inside the card - so the
transcript had a name, an empty line, and a card, which reads as two entries rather than one. The break is left
out for a file now; a photograph still wants it, because its caption is a line of text that the thumbnail has to
come under. `TheCardStartsOnTheLineUnderTheName` asks which line the card is on: line 9 against line 8 before the
fix, and it is a claim worth keeping because the extra break was a leftover rather than a decision.

And one measurement that found nothing: at 96 dots the screen shows the card bitmap with **zero** pixels
different, so nothing else in the window was doubling it. The resampling only bites on screens this test machine
is not - which is worth writing down, because it is the sort of defect that is real for the person reporting it
and invisible where it is being tested.

Red first: 26 of the 27 claims in `SharedFileCardTests` failed against the caption-and-page window - the one that
passed asked `310 bytes` of a size, which the old byte count happened to say. `FilePlaceholderTests` is deleted
rather than restated: its four surviving claims (a right click at the start, the middle and the far corner of a
file's picture, and a double click that opens no viewer) are in the card suite, pointing at a card.
`ColorEmojiTests`, `ShareButtonUiTests` and `SharedThingsTests` were restated where they measured the old page
or searched for the old caption. **779 tests, none failing, no warnings.**


## Every entry opens with the sender

The mock gives each entry in the conversation a mark before the name: a filled disc in one of the window's three
blues with the first letter of the name in it. The people column had been drawing that disc since increment 3, so
the mark went into a class of its own - `PersonMark` - and the column now asks it the same questions it used to
answer for itself: one person, one mark, drawn in one place.

Inside a rich text box a shape can only be a picture, so the mark is written as one: `PersonMark.InlineFor` draws
the disc at the screen's own dots and asks for it in the design's box - the same trick the file card learned in the
previous section. The bitmap keeps air at its corners, because a picture is a rectangle and only transparency
keeps a round mark from arriving square.

### The cost of a mark, and it is a real cost

Every entry that has a sender now carries a picture. That is not free, and three things broke the moment it was
true:

- **Claims that counted pictures.** Twenty-odd tests asked how many pictures a message brought, and the answer
  went up by one for every entry. Rather than sprinkle `+ 1` through the suite, the tests gained
  `TranscriptPictures`: `Content` for the pictures an entry brought (a face, a thumbnail, a card), `Marks` for the
  marks, and `Opens(line)` for a line whose leading picture the control hands back as a space. A claim about three
  faces now says so, and the mark is measured where it belongs - `SenderMarkTests`.
- **Where a picture's size is written back.** The control writes `\pichgoal330` for the mark and `\pich582` for
  its pixels: the goal is twips, and the other is the control's own unit - not pixels, and never was.
  `PictureHeights` had been reading `\pich` as pixels since v1.7 without any test caring; setting the marks aside
  by their **box** rather than their height is what holds.
- **A regex that ate a digit.** `pichgoal(\d+)([0-9a-f]+...)` reports the height as `33` and hands the `0` to the
  hex, because `0` is a digit and a hex digit at once and nothing separates them. The pattern that works lets the
  hex run start with optional whitespace (`((?:\s*[0-9a-f]+)*)`). Found by printing what follows `\pichgoal`.

### The gutter had to be asked for again

`BodyGutter` was 26: enough for a body to hang under a name. With a 22-dot mark standing in front of the name, 26
became the name's own left edge, and the body came out exactly under the name. The fix reached for was the mock's
own step - `PersonMark.Size + 4 + 22`, names at 52 and words at 68 - and that reading was wrong for the window: a
body set a further line-length in from the name that introduced it reads as a quotation, or as a reply inside a
reply. The gutter is `PersonMark.Size + 4` - the mark and the space after it - so a name and its words begin on one
line down the page.

Two things worth keeping from the wrong turn. The measurement that found it was the right kind: two x positions, not
a screenshot. And the claim that was supposed to catch it had been made to pass by measuring the wrong letter - the
index it used already steps over the mark (a picture the control hands back as a space), and adding a lead-in of my
own on top of that landed on the middle of the sender's name, 21 px further along. A claim can be satisfied by the
very sloppiness it is meant to catch.

### And they stand in the corner of the column

The strip holding them was 112 dots wide, docked to the right edge of the header, with its buttons laid out from
its left edge - so the marks finished 51 dots short of the room list they manage (61 for the client's Leave
button), and read as furniture of the heading rather than controls of the list.

The strip is now as wide as the buttons in it: `ChatForm.FitRoomActions` adds their widths and margins up once,
after the role has put them in, and the strip's own right inset went to zero so its right edge is the header's
right edge, which is the list's right edge. `AutoSize` on the flow panel is still the wrong tool, for the reason
already written above - docked right, it keeps its left edge and grows out through the right.

Measured afterwards: a rail 190 dots wide, a strip of 58, and the list's right edge and the strip's right edge both
at 190.

## The transcript does not keep a caret

Clicking in a transcript gave a blinking line waiting for text that can never be typed there. `RichTextBox` cannot
be told not to make a caret - it is a rich text control, and a caret is what they do - so the caret is taken away
again after each of the things that bring it out: `MouseDown`, `MouseUp`, `SelectionChanged`, `Enter`, `KeyDown`.
`TabStop = false` already kept the Tab key out of it; the pointer was the way left in.

### Windows reports a caret two ways, and only one of them is the question

`GetGUIThreadInfo` says which window *owns* a caret and whether one is *being shown* (`GUICC_CARET`). The first is
not the claim: after a click the transcript still owns a caret - it made one, as instructed - and the claim is that
nothing is drawn. Asking the owner instead gave a test that failed on a working window, and a passing version of it
would have meant a window with no caret anywhere.

The second follows the blink, which is a system timer at roughly 530 ms on and 530 ms off: a single reading can be
satisfied by the off beat. So the transcript is sampled twelve times across a blink cycle after each of three
clicks - on the words, in the empty paper under the last entry, and at the left edge by the sender's mark - and no
reading may find a caret showing.

The other half of the claim is what stops the first from being cheap: the box where words are typed must still show
a caret, *after* a click in the transcript has taken one away. Clicked in sequence - box, transcript, box - the
probe read the box's caret lit, then the transcript's made but not shown, then the box's lit again, and the words
typed after it arrived. That is the regression this fix could have caused and did not.

## The colour tool opens on black

Its menu used to end with an entry called Automatic and the tool rested on the word: the "A" on the button had
never been given a colour, so it inherited the panel's graphite, and the menu needed a word that meant "whatever
the window does anyway" to explain it. A tool whose resting state is a statement about the machine makes a person
choose an entry to find out what their unchosen words look like.

`Black` is now the first ink in `ComposerStyle.Palette`, `ComposerStyle.Default` names it, and the button wears it
from the moment it is built rather than inheriting. Choosing it sends `#000000` on the wire like any other colour.
Automatic stays, last, because it is not a colour but an absence - a run with no colour field is drawn in the
reader's own ink, which is a real choice and the one the protocol was built on. The tooltip now says which entry
the tool is on instead of hedging.

One trap worth writing down: `Color.FromArgb(0, 0, 0)` does not compare equal to `Color.Black`. A `Color` carries a
name and a state as well as three numbers, and `==` compares the whole thing. The claim reads `ToArgb()`.

## The members column is divided by who is hosting

The mock writes two quiet words in that column - <c>Host</c> over one person, <c>Clients</c> over the rest - and
the window had been listing four identical rows and saying nothing about which one to ask when a file stopped
moving.

**How a client window knows.** It was never told, and nothing had to be added to the wire: the host holds a
connection to its own chat and that connection is named - <c>LocalParticipant.Id</c>, "the id reserved for the
host's own window" - and a MEMBER_LIST frame carries the connection id of every member in it. The host is the
member holding that connection, whichever window is asking. On the host's own window the same fact is known
directly; both readings are allowed, and neither is the nickname match, because two people in a room can share a
name and the domain was written knowing that.

**Why the words live in the list rather than beside it.** The column is painted by hand already, so a heading can
be a row of its own: one list, one scroll bar, one measure of a row, and a screen reader reading the column hears
"Host", "Haitao (you)", "Clients", "User 2" in order. A label is drawn in <c>Palette.Quiet</c> with no disc, no
status dot and no hairline under it - a heading wearing a disc would read as a member with no name, which is the
confusion the division exists to remove. Pointing at one chooses nothing: the list clears that selection the
moment it lands.

Three claims about the column had to be re-asked, and one about the whole window. They used to count rows and
treat every row as a person; they now ask about people, and the two words are counted separately, so a grouping
that swallowed a member would still be caught. The hairline claim moved from "under the first row" to "under the
first person": a line under the heading would make it look like another member.

## The window wears its role

The mock's title band carries the name of the program and a pill beside it: pale amber #FDF1DC, the word HOST in
#8F5200 - which is `Palette.Ember`, the amber the members column used to spell "Receiving" in until
`the-question-asked-twice.md` took the word out - 48x17 dots, measured
with a pixel probe rather than guessed.

The caption the mock draws there belongs to Windows, and Windows colours no part of a caption's lettering. That is
not a missing API: on no version of Windows can an application paint one word of a title bar another colour, and
this machine - Windows 10, build 19045 - has no caption-colour call at all (the ones that exist, `DWMWA_CAPTION_COLOR
and its friends, are Windows 11 and would tint the whole bar anyway). So `Text` says "Lantern - Host" / "Lantern -
Client", with the role word capitalised, and the amber word stands in a band the window draws for itself - see the
next section. `RoleChip`, which had put the pill at the right end of the menu strip, is gone: a word about who runs
the chat does not belong among File, Edit, View and Help.

The parity claim about the figure's four menus went back to being exactly that, and became stricter on the way. It
used to count the four dropdowns and then name the fifth thing by hand; "the figure's four are all here" was also
true of four menus plus an uninvited fifth, which is how it came to be written that way in the first place.

## Two pictures of the lantern, sized for what asks for them

`AppIcon` is a picture for window corners. An `.ico` carries a 16, 32 and 48 dot copy, which is what a title bar,
a taskbar button and an alt-tab strip want - and it is what a 46-dot mark on the start window does **not** want.
The mark was reading `Icon.ToBitmap()`, got the 32-dot copy, and `PictureBox` stretched it over a space wider
than the picture: the lantern arrived with soft edges and a staircase where its handle should have been.

So the artwork is kept beside the program at the size it was drawn (`Media/icon_trans.png`, 1254 dots square, a
file a person can replace without touching the code like the two sounds and the icon) and `Lantern.UI.Logo` is
how a window gets it. `AppIcon` stays in charge of the corners, which is what it is sized for.

`Logo` reads the file into memory and hands back a copy that owns its pixels. Holding the file open for the length
of a session - which is what `new Bitmap(path)` does - means the program cannot be rebuilt while it is running.

The test asks the mark how many dots its picture brings against how much space it has to fill on this display, and
demands at least twice as many. A stretched small picture fails that; a drawing never does.
### A borrowed picture is not the borrower's to throw away

Immediately after the above was written, the test suite went from two and a half minutes to never finishing, with
`MSBUILD : error MSB4166: child node exited prematurely` - the test process dying, not a test failing. The start
window had put the shared drawing in the field it disposes on close (`markImage`), so the first start window to
close disposed the picture every other window was holding. A disposed `Bitmap` looks entirely normal until
something asks it for a pixel, and a window painting itself dies rather than reporting anything: no assertion,
no message, just the process going away.

So the artwork is borrowed. `Logo.Current` is handed to `picMark.Image` and never put in a field the window
cleans up - the same rule `AppIcon` states for the one `Icon` every window shares. The test closes one start
window and opens another, asks whether the second mark holds the very same picture (by reference), and then asks
the picture for a pixel: the second question is the one a disposed bitmap cannot answer.
## A scan says it is still looking

A radio inquiry takes seconds and may never come back. While it runs, the start window changes one word on one
button - "Scan" becomes "Scanning…" - and goes otherwise silent, and a silent window looks exactly like a window
that has finished. The person standing in front of it cannot tell "still looking" from "nothing there", which is
how a working program gets pressed at again and again.

`ToolIcons.Sweep` is a ring with a quarter of it left open, drawn at an angle. The open quarter is the whole point:
a closed ring can be still or turning and looks identical either way, so the gap is what lets a few degrees a tick
be seen at all. The button wears it while the scan is in the air - turned by a 90 ms timer, 30 degrees a tick - and
takes back its refresh glyph when the scan is reported. The word still says what is happening; the movement is a
second way of saying it, for the person who is not reading.

A timer is a promise to touch the window later, and the window may not be there later: it is stopped and disposed
when the scan ends, when the window closes, and when the window is disposed without closing (which is how most of
the suite lets go of a form). The tick also asks whether the button still exists, because the order of those two
cleanups is not something to rely on.

The test cannot assert that pixels moved in one photograph, so it takes three during a scan that is held open for
two seconds and demands that two of them differ; then it waits for the scan to be reported and demands that two
more, a second and a half apart, are identical. A mark that keeps turning after the answer arrived would be a
window claiming to still be working when it is not.
## A field's words stand in the middle of it

The New Room field is 28 dots tall because a field has to be pointable, and its line of words is 16. A Windows
edit control fills whatever height it is given and lays its first line at the top of that height, so the words
sat on the floor of the box with a strip of empty field over their heads: the field read as too tall and the
window as carelessly built. It is not a margin anyone set wrong - it is what the control does when the box is
taller than the line.

The control's own answer is the *formatting rectangle*: `EM_GETRECT` reads the rectangle the text is laid out in,
and `EM_SETRECT` moves it. Nothing else about the field changes - not its caret, not its selection, not its
placeholder - and the words move by the amount asked for. So `DialogChrome.CentreLine` asks the control what
rectangle it chose (which carries insets at the sides that are nobody else's business), moves the top down by
half the difference between the field and the line, and hands it back.

Three things had to be discovered by probe rather than read off a page, and all three are why the mechanism is
written the way it is:

- the rectangle is **asked for before it is moved**. A rectangle the edit has not worked out yet is not one it
  will accept a replacement for: setting it from thin air does nothing at all, silently.
- it must be **taller than one line**. The edit refuses a rectangle of exactly the line's height, which is
  precisely what mirroring the inset onto the bottom edge produces in a field only a line or two taller than
  its words. The bottom therefore gets the line plus air, and the control clamps the rest.
- it only applies to a **multiline** edit, which is why the one-line room-name field is marked multiline. Enter
  is swallowed by the dialog's own key handler, so the multiline-ness is never seen.

The test measures where the words land rather than what the layout asked for: the field is photographed, the rows
holding dark ink are found, and the middle of those rows must be within two dots of the middle of the field. The
same claim is made about the start window's nickname box, which already satisfied it - a field is not exempt from
the rule because somebody happened to size it well.
## The window draws its own title — given back to Windows afterwards, see "Given back to the operating system" below

`TitleBar` is the band along the top of a chat window: the program's name in `Palette.Heading`, the mock's pill -
pale amber `AmberWash`, the word in `Palette.Ember` - beside it, and the three buttons at the right. Giving up the
frame is not free, and the price is paid in three answers rather than in code that reimplements Windows.

- **Dragging, snapping, double-click to maximise** come back from one answer to `WM_NCHITTEST`: the band says
  "caption" for its own pixels and "client" for the buttons standing in it. Windows then does all four things,
  including the ones nobody thinks about until they are missing - snapping to the side of the screen, and the
  shake that minimises everything else.
- **Resize borders** come back from the same message: the six pixels inside each edge answer as that edge, corners
  first. Answered in that order, because the top edge of the window is an edge even where the band is painted -
  otherwise a borderless window can only be resized from three sides.
- **A maximised window that leaves the taskbar alone** comes from `WM_GETMINMAXINFO`. The first attempt at this put
  the window off the bottom-right of the screen at the size of its own minimum, because the fields of `MINMAXINFO`
  were declared in the wrong order: it is reserved, *size*, *position*, minimum track, maximum track. Reordering
  them is not a compile error, not a warning, and not a crash - it is a window in the wrong place at a silly size.
- A window with no frame also gets no shadow, so the class asks for one (`CS_DROPSHADOW`): a band of white against
  a white desktop is a window whose edges nobody can find.

The role word is drawn with `Graphics.DrawString` and grayscale antialiasing rather than `TextRenderer`, which is
the file card's lesson again: ClearType puts red and blue fringes on the edges of letters, and letters standing on
a coloured ground take that cast visibly.

### What the tests learnt about pointing at a window we draw

The band is measured from its own paint (`DrawToBitmap`), not from a piece of the screen. A screen grab of the pill
passed on its own and failed in a full run, because a window from the test before - or a window belonging to
another process - was standing over that pixel. Same with a click: `WindowFromPoint` named a window that was not
the one being tested, and the click went to it. So the tests now say which pixel they expect to own before they
point at it, `Pointer.AssertReachable` keeps checking that the control stands in its own window, and where a
foreign window holds the pixel the *ask* goes to the control while the *pointer* claims are made separately. Two
claims about pointing are not negotiable and are made directly: the band answers as a caption, and the close
button inside it still answers as a button.
### Given back to the operating system

The drawn band did not stay. Asked for the operating system's title bar back, and for no coloured role word, the
whole of it went: `TitleChrome` - the band, its three buttons, the answers to `WM_NCHITTEST`, the
`WM_GETMINMAXINFO` that kept a maximised window off the taskbar, and the shadow a frameless window has to ask its
window class for - is deleted, `FormBorderStyle` is left at the default `Sizable`, and the window says what role it
plays in the caption, in words, the way it already said it for the taskbar, an Alt+Tab list and a screen reader:
"Lantern - Host" and "Lantern - Client".

Three claims stand in the band's tests' place (`WindowFrameTests`), because "the frame is Windows' again" is not
something to take on trust from a property that was set:

- the window's own style bits carry a caption, a sizing border, a system menu and both buttons. A window that paints
  its own top has none of those, and then owes dragging, resizing, snapping, minimising, maximising and the taskbar
  gap to itself - which is exactly the debt the last two sections describe paying;
- the caption's words are read back out of the window (`GetWindowText`) rather than out of the property that set
  them, so a caption that Windows overrode, or that never got made, would be noticed;
- nothing of ours is painted where the caption is: no band control anywhere in the window, and the menus begin
  exactly at the top of the client area. A leftover band would sit under the caption and take room from the
  transcript.

What the mockup wanted and is no longer shown is the amber: pale #FDF1DC with the word HOST in #8F5200. It is in the
figure, and `Palette.AmberWash` and `Palette.Ember` are still used by the members column and by the offer strip, so
the colours are not dead - only the caption's share of them.

## A name is cut by one rule

A card 240 dots wide leaves about 140 dots for words - roughly twenty-five characters at the size the card writes
them. Longer than that a name stops carrying information: its front says what the file is, its tail says which
draft. So `TranscriptStyle.ShortenName` keeps the first twenty-five text elements and puts three dots after them,
and it is used in both places a name is written - the photograph's caption and the card's first line - rather than
letting the card use the ellipsis its own text layout already knows how to draw. Two measures of *how much of a
name fits* is how one name ends up cut three different ways.

Counted in text elements, as everywhere else in the transcript: a face is two UTF-16 units, and half a face left
at the end of a name is not a thing. A test cuts a name made of twenty-nine faces and counts what survives.

The card's own ellipsis flag was left in as a last resort for a font this code has not met; the claim that the two
rules have not drifted apart is a pixel comparison - the card drawn from a 36-character name and the card drawn
from its shortened form are required to be identical, pixel for pixel.

## The window speaks one language

Reported as a defect in the conversation: an English transcript, opened on a Chinese Windows, opened its day as
星期六, 28 十一月. No string in this program is Chinese - every literal is English, and the mockups it is built from
are English. The Chinese came from the machine: `TranscriptStyle.Day` and `HeadlineClock` formatted with
`CurrentCulture`, so the calendar words came from wherever Windows had been set up.

The window has a culture of its own now (`Ui.Culture`, the invariant one, whose day and month names are the
English the mockups show and whose digits are ASCII everywhere), applied to the thread the window starts on in
`Program.Main` and asked for by name at the two places that turn a date into words. It is set on the thread rather
than the process because words are made on the thread that shows them, and a process-wide default is something
other code cannot undo - which a test discovered the hard way when one call leaked into its neighbours.

### This supersedes an earlier decision, and it is worth saying which

`TranscriptLayoutTests.TheTranscriptSaysWhatDayItWasAndWhatTimeItWas` used to assert the opposite, in these words:
the day is "named in the reader's own words for a day - which is why the format is asserted rather than the
English". That was a reasonable position while the rest of the window was the only thing in the card. It stopped
being reasonable the moment the card had two languages on it, chosen by nobody. The claim is restated: the format
is still asserted (naming a day in words is the point), and the language is pinned in `OneLanguageTests`.

### The half that is not the window's

What people typed arrives in the language they typed it. `WhatPeopleTypeArrivesInTheLanguageItWasTypedIn` keeps
"Xin chào 已连接" intact in the transcript, and it exists to stop anyone fixing the chrome with a filter: the
window belongs to one language, the people talking in it do not, and a window that rewrote other people's messages
to match its own buttons would be editing what they said.

Two claims went red before the change, and the second is the reported symptom verbatim: `the divider the window
wrote reads "星期六, 28 十一月" on a Chinese (China) machine`.

## The rail's room buttons are marks

The mock puts a "+" in a rounded square at the right of the ROOMS heading - filled #22385A
(`Palette.SelectedOnDark`) on the Midnight rail, the mark in `Palette.OnDark` - while the window had buttons that
said "New" and "Delete". Three reasons the mock is right:

- The rail is 112 dots across its action strip. "Delete" is 52 of them, and the room names one row below are
  competing for the same few pixels.
- A mark and its neighbour are told apart at a glance; two words of different lengths in a column that narrow are
  not. The plus and the bin share nothing at their centres - ink for one, air for the other - and a test now
  insists on exactly that, because it is the property that makes the pair readable.
- A word in a button is a place the machine's language can still get into a window that has chosen its own. A
  mark cannot.

The words did not go: `btnNew.AccessibleName` is "New room" and `btnDelete`'s is "Delete room", and the tooltips
they already had still say what the shortcut does. That is where a person who cannot see the screen gets them.

### Three things that had to be done to put a picture in a button

- `DialogChrome.Round` fills the button's shape in its `Paint` handler, which runs *after* the flat button has
  drawn its own `Image` - so the mark was painted and then covered. `DrawWords` now draws the image itself when
  the button has no text, centred at its own size.
- WinForms does not scale a button's `Image` with the form, and does not grow the button for it either. A 16-pixel
  mark handed over on a 150 percent screen stays 16 pixels inside a shape that has grown. The size is therefore
  asked for at the screen: `Math.Round(16 * (DeviceDpi / 96d))`.
- `AutoSize` went. A button that sizes itself to its text and has no text collapses to nothing, and the mock wants
  a 26-dot square.

Measuring the fill behind the mark turned out to need a weight rather than a pixel: the sample point first chosen,
five dots in from the corner, sits on the focus ring - the button has focus, as the first control in the window
does. The claim is now "the mock's fill is the most common colour in the square", which lets the mark, the ring and
the four rounded corners be in the way.

## Four things a person pointed at

Four reports came in together, and each of them was a place where the window had stopped agreeing with the
rule it already states elsewhere. All four were measured before being changed, and each measurement is in the
test that now keeps it.

### The words that divide the members column stand over the discs

`Host` and `Clients` began eight dots to the right of the discs under them - measured, the word at x=14 and
the disc at x=6. Enough to read as a third column rather than as a label over this one.

Two causes, and the second is the easy one to miss. The disc's inset and the heading's inset were two
different numbers written down twice (8 and 10); and the heading was drawn by a text layout, which adds
padding around a word that nothing asked for. So there is now one number, `MemberInset`, used by both, and
the heading is drawn with `NoPadding`. Afterwards: 6 and 8, the remaining difference being the antialiasing
of a circle's edge, which no word can be expected to copy.

### A warning waits for an answer

The confirmation used to carry an `AcceptButton`, which is what makes Enter answer a question about deleting
a room, stopping everybody's chat, or walking out of one. Asked plainly what an Enter did, the dialog
reported `OK`.

Removing the default button was not enough by itself: the first control in the tab order takes the keyboard
on its own, and a focused destructive button is one Enter from the same accident. So `OnShown` hands the
keyboard to the dialog's own window (`ActiveControl = null`), and the probe shows focus sitting on the
dialog's HWND with no button wearing a ring.

Three things are deliberately kept, and each is measured: the first Tab lands on a button (nothing being
chosen is not nothing being reachable); Esc still says no; and the room-name dialog keeps its Enter, because
there Enter means 'this name, go' and the field, not a button, holds the keyboard. One existing claim had to
be restated - the one about the shape of a focus ring, which had been borrowing the focus that the dialog
used to arrange; the test now focuses a button on purpose.

### The status dot is a mark, not a bullet

A seven-dot dot arrived fourteen dots across. A status item left to its own devices *enlarges* the image it
is given to the strip's `ImageScalingSize`, and the start window's strip never set one, so it carried the
default of sixteen. `ImageScaling.None` draws the picture at the size it was drawn at; the dot is redrawn for
the window's resolution (`ScaleStatusMark`), for the same reason the lantern is - WinForms does not scale an
image when it scales a form; and the strip's contents stand eight dots in from its edge, as the rest of that
window's contents do.

A second lesson came out of measuring it: the words beside the dot are drawn in the same blue, so a
measurement of "how wide is the mark" has to be taken in the band to the left of the words, or it measures a
sentence.

### The mark beside 'Host a chat' is light, blue, and edged

An amber rune on a square of midnight made it the only dark thing on a light window, and it read as a
different kind of control rather than as the program beside its own offer. It is now the card colour, a rune
in the signal blue at half the card's width, and an edge in the same blue drawn inside the shape. The dark of
the palette is kept for the room rail, where a whole column is dark on purpose; a mark next to one heading
keeps the window's ground. The edge is load-bearing: white on the window's near-white paper has no outline
without one.

### Three more, asked the next round

**The dot went too small.** Cutting it from fourteen dots to five had overshot: measured on the strip, five
arrived as three dots of ink in a twenty-two dot line, which is a speck rather than a mark. Eight now, six
dots of ink, nine dots in from the edge. The claim carries both bounds for the same reason - the upper one
stops it being a disc again, the lower one would have failed the version just replaced.

**The Scan button's word is its state.** It was built saying 'Scan again' before anything had been clicked
and put back to 'Scan' afterwards, which is the pair the wrong way round. Now 'Scan' until a scan has run -
including one stopped part way, which was still a scan - and 'Scan again' after. The circle beside the word
went: at rest it was a refresh mark, and while looking it was a ring turning on a timer, and both made the
button look like a control of another kind when the word already says what is happening. Taking it away
removed a timer, an angle, a picture-swapping method and one drawn icon that had no other user.

**What a form editor writes back is not all layout.** A session in the editor rewrote the start window's
designer file: new sizes and positions, which are what the editor is for and were left alone; five cards
whose colour came out as `Color.FromArgb(255, 255, 255)` instead of a palette token; a leading space on a
sentence; an empty click handler wired to a label because something was double-clicked. None of those three
can be caught by a test - the numbers are the colour, the handler does nothing - so they are caught by
reading the file, and the reading is worth doing whenever the editor has been open on one of these windows.

## Three things asked of the chat window

The previous rounds were about the start window and the dialogs. This one came back to the middle window, and
all three asks were small enough to be pointed at and large enough to change what the window says.

### The chat window's status line wears the same dot as the start window's

The bar at the bottom of the chat window had words and no mark. The start window's bar begins with a blue dot,
and the two bars had drifted: one could be read from the corner of the eye, the other could only be read.

The dot is the same drawn dot at the same eight dots, with `ImageScaling = None` on the item because a status
item left to itself enlarges the image it is given, the strip inset eight dots from its edge, and
`ChatForm.WearStatusMark` redrawing it at the window's resolution because WinForms does not scale an image when
it scales a form.

It also follows the state, which the start window's dot has no reason to do: the connected colour while the chat
is up, the palette's offline colour once the link is gone. A blue dot beside "connection lost" is a bar saying
two things at once.

Two things were learned while measuring it, and both are in the test rather than in this file:

* The dot is looked for at a colour distance of **sixty**, not the hundred and fifty used elsewhere. The status
  line's words are dark ink on a pale strip, and their antialiased edges pass, on the way from ink to paper,
  through several colours that are not far from a saturated blue. Measured, a loose tolerance counted letters as
  a mark.
* Losing a link **closes the window**, and a closed window's status bar has no picture to photograph - the
  toolstrip drops its image when the form goes. So the claim photographs the bar from inside the telling, the
  last moment it exists.

### The sentence under the card is gone

`Enter sends the message. Shift+Enter starts a new line.` came from the v1.8 sheet and arrived with increment 5.
It was true, and it has been asked to go: the card, and the box inside it, are the bottom of the column.

Removing a row is a layout decision, so the layout claims were turned around rather than deleted. The middle
column is two rows again; the card, as in v1.7, is what finishes level with the two rails; and a new claim
stands where the old ones were - that no band of empty card is left between the conversation and the box it is
written in, which is what a removed row would otherwise leave behind.

The keys are no longer described anywhere, and that is not a loss: a test presses Enter and Shift+Enter and
counts what arrives in the transcript. A sentence beside a box has never been evidence about the box.

### The rail has a pencil between the plus and the bin

Renaming a room existed in the Edit menu and nowhere else, which is how a room called "New Room" stayed called
that. It now has a mark in the rail: a pencil, between the plus that makes a room and the bin that removes one -
the three things a host does to a room, in the order somebody reaches for them, and in the order Tab walks them.

The bin stays at the end of the row. A pencil slipped in at the right hand end would stand a harmless mark one
pixel from the destructive one.

`ToolIcons.Edit` draws it as the plus and the bin are drawn - in code, at the dots this screen uses, because a
button's image is not scaled with the form. The mark is a stroke from the lower left to the upper right running
the width of the button, with a tick across it near each end: without the ticks it is a slash, and a slash in a
toolbar means nothing or means "no". The test that checks it does not compare pictures; it measures that the
middle of the button holds ink (so it is not the bin, which is hollow there), that neither arm across the middle
is long (so it is not the plus, whose arms run eleven dots), and that ink is found along the diagonal.

Renaming follows the row the rail is on, and it does not move anybody: the person stays in the room they are
standing in, which now has different words under it. The rail cannot demonstrate this with the highlighted row,
because in this program selecting a row *is* entering the room - so the claim goes to the service and asks which
room the person is a member of afterwards.

## A round of three: what the About box says, and how much room two tools take

### The About box is a window of this program now

Help ▸ About used to hand five lines of text to a message box, and one of those lines said this was a development
build whose messages travel over a local loopback transport rather than over Bluetooth. That was true when it was
written, stopped being true when the radio started being used, and nothing noticed - because the sentence was
typed out beside the code that showed it, and the code is not where the truth about the transport lives.

It is an `AboutDialog` now: the lantern, the name, the build, and two short paragraphs about what the program is
for, over a footer band with one outlined Close and nothing pre-lit. The number is written once, in the project
file, and read back out of the built assembly - a box that states a version by reading the build cannot state the
wrong one. It takes the informational version rather than the four-part assembly version, because that is the
number a person would say out loud, and cuts it at a plus: a build that knows its own source commit hangs the
hash there, and a hash is not comparable against anything.

Two measurements were wrong when first written, both worth keeping in mind. The claim that the box agrees with
the build compared it against *the executing assembly*, which in a test is the test assembly, and it answered
1.0.0.0; a drift guard has to name the assembly whose build it is asking about. And the claim that the Close
button stands in the footer compared two `Top` values from different parents - a control's Top is counted from
its parent, and the footer is that parent - so the honest version asks whether the button's parent *is* the
footer, and whether it lies below the hairline on the screen.

Adding the window also made a test fail, which is that test working: the list of windows the design surface is
asked to open is checked against the assembly, so a window nobody added to the list is a window nobody ever
asked whether it opens.

### The size tool opens on the size the next words will be

Asked as: the font size select shows Large when the window first appears, and only becomes Normal after you
type.

A RichTextBox keeps its own insertion ink, and RichEdit scales it by the screen. For the moment between the
control's handle existing and the window's own font being pushed into its document, an empty box on a 144-dpi
display reports its caret sitting in thirteen points while its own font is nine. The tools are stated during
`Show`, they read that, and they hold it - a tool restates itself when the caret moves, and nothing has moved
the caret. So they are stated again in `OnShown`, once the window is on the screen and the box agrees with
itself.

The claim is not new; the *moment* was. There was already a test that the size tool is drawn at the size it is
about to give - it entered a room, typed nothing, and passed, because the moment it measured was not the moment
a person sees.

Chasing this, the tools were clicked on an empty box and none of the three reached it: bold False, colour none,
size Normal, and the first word typed came out plain. Two changes to `InputFormatting` were written under that
diagnosis and have been reverted. The box was **disabled**, because nobody had joined a room, and every handler
turns around at the door. What survives is a test that joins a room, sets the three tools before a word is
written, and puts the word in with `SelectedText` - the insertion a keystroke performs, where `AppendText` would
have moved the caret first and re-chosen the ink.

### Two tools take the room their marks need

Asked as: the font size select and the font colour select are too wide.

Measured: the colour tool was 58 dots around a 16-dot letter, thirteen dots of blank card a side. The size tool
had an honest excuse - it sets its own word to the size on offer, and at thirteen points "Aa" plus a typed arrow
measures 56, so the arrow cost more than the word, and the colour tool was matching a width it had no use for.

The arrows are out of the words, and the size tool's word moves by half the step the words move: 21 dots small,
23 normal, 28 large, which still reads as smaller and larger. The pair is 34 and 30 where both were 58, and the
left group of tools ends 44 dots earlier. The size **menu** keeps the real sizes (7, 9, 13 points) - a dropdown
has room for the truth, and it is the menu that says what the next words will be wearing; the tool is a hint.

The test photographs the face of each button, skips the outline (the outline is the button's edge, not what the
button is showing), and asks how much blank card lies between that outline and the ink: at most nine, at the
normal size, at the large size, and for the colour tool. Nine rather than eight because the ink of a letter is
narrower than the measure of it, and which side of a centred "A" the first dark pixel lands on moves about a dot
between runs. The test that the arrow was a glyph the font really has went with the arrow; it mattered only while
a code point was being typed into a word, where a family without the glyph draws .notdef - a box on a toolbar,
about the width of the arrow it replaced.

## What the mockups show that the code cannot do yet, or cannot do at all

* **HOST next to a sender's name.** Knowable in the host's own window for the host's own messages,
  not knowable on the link for anybody else's: nothing on the wire says which participant is the
  server's owner. Either the wire says it (a flag on `JOIN`/`MEMBER_LIST`) or the tag stays where it
  is honest.
* **"Offline" in the member list.** The member list is who is connected; somebody who is not connected
  is not in it. So the mock's grey row describes a state this program does not have.
* **Search and export icons above the transcript.** Two buttons in the mock with no behaviour behind
  them anywhere in the work order. Not added: a button that does nothing is worse than no button.
* **Rounded corners.** Settled since: buttons and cards are painted as anti-aliased shapes rather than
  cut with a `Region`, so the mock's corners are there. What is left of the old note is only this - the
  mock's corner radii vary from shape to shape, and ours are one radius (8) with the rail's band at 6.
* **Type sizes.** The mock's body text is about 11pt; the app's is 9.75pt in the same 984×546 window.
  Sizes were left alone rather than making the columns overflow — the sheet's own instruction is
  "inside the Windows Forms app, use Segoe UI", which this app already does.

## Known, found on the way, not caused by any of this

`FileTransferTests.AFileFromAClientsWindowReachesTheHostAndTheOtherClient` failed once in a full run
with an `ArgumentOutOfRangeException` from `Frame.MemberList`: `ChatServer.SendMemberList` projects
`room.Members` — an `ObservableCollection<User>` another thread mutates — into an array outside the
room's gate. It passes on its own and passed the next full run; it is a real race in the snapshot, not
in the test. Fix belongs in its own commit: take the snapshot under the room's gate.
