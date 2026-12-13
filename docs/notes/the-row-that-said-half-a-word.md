# The row that said half a word, and the click that went nowhere

Two reports about the list of chats in the “Join a chat” card of the start window: pointing at a row did not seem to
do what pointing at a row is for, and the word that was supposed to say which row had been chosen arrived with part
of it missing.

## The word went; the ground stays

A chosen row is painted with a wash across it (`Palette.SelectedWash`) and its name goes from body grey to heading
near-black. It also used to draw the word “Selected” at the end of itself, in the signal blue.

That word is gone, on request — the background is the thing that says a row is chosen, and it says it on its own.
It was also going wrong on its own. The room kept for it at the end of the row was a constant:

```csharp
private const int wordSide = 74;                       // dots, at 96 dpi
var word = new Rectangle(row.Right - wordSide, row.Top, wordSide - 8, row.Height);
```

while the word itself was drawn in `lstServers.Font`, and `StyleStartWindow` sets that to one and a fifth of the
window's face — 10.8 points. Sixty-six dots is enough for “Selected” at 96 dots to the inch. It is not enough at
120, where the same word is set in a fourteen-pixel em and comes out nearer seventy-five. So on a high-resolution
screen the row ended reading “Selecte”, or “Selec” depending on the font the machine actually had.

That is the same fault this project keeps meeting from different directions — *a length fixed in dots and a length set
in points, meeting in one rectangle*: the status dot in this same window's status line, which arrived twice the size
it was meant to be; the colour face in a transcript on a scaled screen, which stood too low for the same reason
(`the-face-that-stood-too-low.md`); the words in a room row too narrow for them. The rule it keeps teaching is that a piece of text reserves room by being measured in the face it
will be drawn in, or it reserves nothing. Here there was no reason to measure anything, because the word had no
reason to be there.

The name now has the whole row: `row.Width - textLeft - 8`, with `EndEllipsis` still on it, since a chat named after
somebody's machine (`DESKTOP-7HG4K9P`) can be longer than the card.

## What “clicking does not work” turned out to be

A pointer click on a row does select it. That was checked first, with mouse messages rather than by setting
`SelectedIndex` in the test — the difference matters, because the message pump asks Windows who owns a pixel and
addresses the message to that window, so a click that never arrives looks exactly like a handler that never runs.
Every test in the suite until now had set `SelectedIndex` itself, which is the program agreeing to select something
rather than a person asking it to. So there is a test for the pointer now,
`PointingAtARowChoosesThatChatAndMovesTheChoiceWhenItMoves`, and it passes: the row under the click is chosen, the
Join button wakes, the wash moves with the choice.

What did not work was everything a person does *after* choosing, which is to say the two gestures that mean “this
one, go”:

**A second click did nothing.** Pointing at something twice is how it gets opened. Here it selected the row it had
already selected, left the second row of the card exactly as it was, and said nothing at all: the thing you were
supposed to do next was notice a button in the bottom corner of the card and press that as well. A person who did not
notice it - and it is a small grey-edged button under a list that has just asked for their whole attention - clicks
the row again, and again, and the list obliges by staying exactly as it was. `lstServers.MouseDoubleClick` now goes
to the same place the Join button goes. It resolves the row from the pointer rather than trusting the current
selection, so a double-click in the empty space under the last chat joins nothing.

**Enter meant the other button.** `AcceptButton` has always been *Start server* — sensible while somebody is
deciding, and wrong the moment they have chosen a chat in the list and pressed Enter. That person meant Join; the
window answered by starting a chat of their own on their own machine, straight through and without asking - a chat
this machine is now hosting, which has to be left before the one that was meant can be joined. The default now
follows the keyboard: while the list has
it, the default is Join; the moment the list loses it, the default is Start server again, so Enter in the nickname
box still means what it always meant.

It is done as the default button rather than as a key handler, because a ListBox never sees Enter at all — the form
takes it during dialog pre-processing, before the control is asked. That is the same mechanism that lets a TextBox
put in a newline where a ListBox cannot, and it is why the fix belongs to the form.

The three routes to joining — the button, the double-click, Enter — are one method, `JoinSelected`. They are three
ways of asking for one thing and there is no reason to have three answers to it.

## What the tests ask now

- `PointingAtARowChoosesThatChatAndMovesTheChoiceWhenItMoves` — real mouse messages at the middle of a row, with
  `WindowFromPoint` asked first about who owns that pixel; the choice and the wash both move.
- `PointingAtAChatTwiceIsChoosingItAndJoining` — a double-click on a chat builds the client window, and the window
  is *not* left hosting a chat of its own.
- `EnterWhileTheListHoldsTheKeyboardJoinsTheChatItHolds` — the default is the Join button while the list has focus
  and the Start button while the name box has it, and acting on the default joins without ever calling
  `transport.NewServer`.
- `AChosenRowIsKnownByItsGroundAndWearsNoWord` (was `AChatInTheListIsARowWithAMarkANameAndAWord`) — the chosen row is
  washed and the row beside it is not; the row still carries its blue mark at its start; and there is no signal blue
  at the end of either row, which is the word being gone. It paints the real control and counts real pixels, since
  the fault was in the painting and not in a field.
