# The row that said half a word, and the click that went nowhere

Four reports about the list of chats in the “Join a chat” card of the start window, all about the same three rows.
Pointing at a row did not seem to do what pointing at a row is for; the word that was supposed to say which row had
been chosen arrived with part of it missing; the choice that was being made could not be seen being made; and the
rows turned out to be wearing the previous click. The first two are the story, the third and fourth are what it took
to finish it.

## The word went; the ground stays

A chosen row is known by the ground it is painted on, and by nothing else: `Palette.ChosenRow` behind it, and its
name gone from body grey to heading near-black. It used to draw the word “Selected” at the end of itself as well, in
the signal blue, and the ground it wore was a different, paler colour.

The word is gone, on request — the background is the thing that says a row is chosen. Once it was on its own, it
turned out to be saying it too quietly to count as saying it at all, which is the second half of this note.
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
the row again, and again, and the list obliges by staying exactly as it was. So `MouseDoubleClick` was wired to the
same place the Join button goes, resolving the row from the pointer rather than trusting the current selection.

That was then taken back out, on request, and it is worth writing down why: joining puts the start window away and
opens a chat on the end of somebody else's radio, which is not reversible by clicking again. A gesture that fires on
the second click of any two clicks that happen to land on a row is the wrong size of door for that. The row still
takes the choice from a single click; what is gone is the second click's door, and
`PointingAtAChatTwiceChoosesItAndJoinsNothing` keeps the door gone - it counts the dials, and requires that none
happened, because a test that only asserts “nothing opened” would still pass if the window quietly started a chat of
its own instead.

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

## Then: the choice was being made where nobody could see it

With the word gone, the follow-up report was that the list still did not do what pointing at it is for — “click one
to select this one, and click another one then select another one”. It did exactly that, and continued to: the
selection moved, the Join button woke, the wash moved with it. What nobody could see was the wash.

`Palette.SelectedWash` is #E7EEFB. Against the white card it sits on that is **1.17:1** — a difference of twenty-four
levels of red in a channel. It is the colour the mock uses for the little square a file card's blue rune stands on,
and there it is exactly right, because the rune is what the eye reads and the square is only somewhere for it to
stand. Painted across a whole row as the *only* sign of a choice, it is not a sign of anything: clicking from one
chat to the next changed a band of colour that the person who had just clicked could not see change, which is
indistinguishable from a control that does not work.

So the palette gained one token and the row gained a ground that can be seen:

```csharp
/// Signal Blue at thirty percent over Card, measured 1.65:1 against the white it sits on.
public static Color ChosenRow { get; } = Color.FromArgb(0xB2, 0xCB, 0xF1);
```

Thirty percent is the point where a band stops being a tint and becomes a choice without turning into the shouting
blue bar a ListBox draws for itself — measured against the alternatives at twenty percent (still faint) and forty-two
(already a highlight you look *at* rather than read through). The chosen row's name stays Midnight, which on this
ground is 10.6:1, so the row got louder without its name getting quieter.

`SelectedWash` did not move, because it is pinned to a measurement off the mock and the file cards are wearing it.
Two tokens with nearly the same name and one difference between them — *is anything standing on it?* — is written
down in both their comments and asserted in the palette test, so the next person does not “consolidate” them back
into one.

## Then: the rows were wearing the click before this one

The next report was the strangest of the lot, and the window did it exactly as described: “click the first one, the
second one shows selected; click the second, the first one shows selected.” Not quite — what was happening was that
every row was painted with the choice as it had been *before* the click that was being painted. One click behind the
pointer, permanently, and `SelectedIndex` correct the whole time, which is what made it worth writing up.

The row worked out whether it was chosen by asking the list:

```csharp
var chosen = ReferenceEquals(lstServers.Items[e.Index], lstServers.SelectedItem);   // asked the wrong thing
var chosen = (e.State & DrawItemState.Selected) != 0;                               // asked of this paint
```

A row is painted in the middle of the click, while the list is part-way through changing its answer. Asking the
control at that moment returns the previous choice, so the row that had just been clicked painted itself the plain
white of an unchosen row and the row that had *been* chosen painted itself chosen — which is exactly “the other one
lights up”, and exactly why clicking back brought the highlight back to the row just left. `ChatForm`'s two owner-
drawn lists already ask the event; this one had been written asking the control. It is the difference between *am I
selected?* and *is this paint telling me I am selected?*, and only the second one is answerable while the answer is
still being changed. (`e.Selected` would have been clearer to read and is deprecated for `DrawItemState.None`, so the
flag it is spelled out.)

**Why nothing saw it.** Three tests about clicking rows had been written for this very list in the two sections
above, and every one of them passed the whole time. Each asked about `SelectedIndex`, which was never wrong. And a
painting cannot be checked that way either: `Painting.Painted` calls `DrawToBitmap`, which asks the control to paint
itself again *now*, with the selection long settled — precisely the repaint the faulty code never got. Reading the
display instead (`Graphics.CopyFromScreen`) does see it, and cannot be used here: the test process is DPI-unaware, so
Windows hands it virtualised coordinates *and* a scaled-down grab, and the sample lands somewhere near the window
rather than on it. A probe run from a System-Aware process at 120 dpi was what finally showed the rows out of step.

So the test asks the only question that separates the two implementations, and asks it of the handler directly, with
the arguments a list box hands it: paint row two with `DrawItemState.Selected` while the list still holds row one
chosen, and look at the ground that comes out. Reverting the line brings that one test down and nothing else, which
is the sign a test is asking the right question.

- `PointingAtARowChoosesThatChatAndMovesTheChoiceWhenItMoves` — real mouse messages at the middle of a row, with
  `WindowFromPoint` asked first about who owns that pixel; the choice and the wash both move.
- `PointingAtAChatTwiceChoosesItAndJoinsNothing` — the second click chose the row and opened nothing: no dial was
  made, no client window built, no chat started, and this window is still the one in front of them.
- `EnterWhileTheListHoldsTheKeyboardJoinsTheChatItHolds` — the default is the Join button while the list has focus
  and the Start button while the name box has it, and acting on the default joins without ever calling
  `transport.NewServer`.
- `PointingAtAnotherChatMovesTheChoiceAndOnlyEverOneRowWearsIt` — three chats, pointed at in the order 1, 3, 2, and
  after every click the painted rows are counted and named: exactly one, and it is the one under the pointer. Asked
  of the pixels rather than of `SelectedIndex`, because the window had been holding a correct, invisible choice the
  whole time; and with three rows rather than two, because “only ever one” is the half a two-row test cannot tell
  apart from “both”.
- `ARealClickChoosesTheRowUnderIt` — the pointer is moved and the button pressed for real, through the window
  manager, at rows 1, 2, 1. The message-clicks above are messages *about* a click; this is a click.
- `ARowTakesItsChosennessFromThePaintAndNotFromTheList` — the one that fails when the row goes back to asking the
  control: row two is painted as selected while the list holds row one selected, and the ground must be
  `ChosenRow`; the same row painted unselected must be `Card`.
- `AChosenRowIsKnownByItsGroundAndWearsNoWord` (was `AChatInTheListIsARowWithAMarkANameAndAWord`) — the chosen row
  wears its ground and the row beside it does not; the row still carries its blue mark at its start; there is no
  signal blue at the end of either row, which is the word being gone; and the ground is at least 1.5:1 against the
  card, which is the number that would have failed on the tint this used to be satisfied with.
- `TheGroundOfAChosenRowHasToBeSeenOrItMightNotHaveHappened`, in the palette tests — `ChosenRow` against `Card`,
  `ChosenRow` not being `SelectedWash`, and a chosen chat's name still reading at 7:1 on its own ground.
