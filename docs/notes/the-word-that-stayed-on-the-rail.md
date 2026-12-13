# The word that stayed on the rail

The client's room action was the last button in the window that spelled itself out: a grey chip in the corner of
the Midnight rail reading **Leave**, while the host's three next door were squares with a mark in them — a plus, a
pencil, a bin.

## What the change is

`btnLeave` is now the same 26×26 square as `btnNew`, `btnRename` and `btnDelete`, filled with
`ToolIcons.Leave`: a doorway drawn with its right-hand side missing, and an arrow that starts inside the door and
ends outside it. `DialogChrome.Round` with the same three colours the host's buttons use, so the shape and the
surface match; the mark is drawn in code at `16 * DeviceDpi / 96` dots for the same reason the host's are — a
button's image is not scaled with the form, and a mark handed over at 16 pixels stays 16 pixels on a 150 percent
screen, which is a smudge rather than a mark.

The word has not gone. It is the `AccessibleName` (“Leave room”), which a screen reader says, and the tooltip
(“Leave the current room”), which a hovering pointer reads — exactly where the host's words went when its buttons
lost theirs.

## Why a mark, and why that mark

Two reasons, both of which are the reasons the host's buttons were made marks in the first place, applied to the one
button that was left behind.

**The corner was drawn two ways.** Same rail, same corner, same height in the column, and it looked like two
different applications depending on which end of the cable somebody is sitting at. A chip 52 pixels wide beside a
square 26 pixels wide is a difference in kind, not in size, and the strip's own width — which
`ChatForm.FitRoomActions` computes from its children — changed with it.

**It was the last English in the window.** A client running on a machine set to another language had its whole
interface translated apart from one word that only the developer's language knows. The rail had already chosen marks
for this reason; the words on a button are the one place the machine's language can still get in.

As for the shape: a square with an arrow over it is a square with an arrow over it, and it takes a moment to work out
which way the arrow is going. So the door is drawn open — a lintel, a jamb and a sill, with the whole opening on the
right — and the arrow is drawn crossing the threshold, from inside to outside. Direction of travel is part of the
drawing rather than something the reader infers, and it cannot be misread as “come in”, which is the host's business
and not this button's.

## What the tests ask

`RoomRailTests.TheLeaveButtonIsAMarkAndNotAWord` is the one that would have failed before: the button's `Text` is
empty, its `AccessibleName` is not, it has an image, and it is square like the host's three. It then measures the
button rather than the field — `DrawToBitmap`, count the light pixels left of centre and right of centre — because
“an image was assigned” is true of a mark that never painted: a doorway needs its jamb on one side and its arrow head
on the other, and a button that painted nothing has neither.

`TheLeaveButtonStandsInTheRightHandCornerOfTheRail` and `TheButtonsAtTheTopOfTheRailCanBePointedAt` already covered
the geometry and reachability, and both still pass with the narrower control: `FitRoomActions` works out the strip
from what is in it, so the panel followed the button down from 52 dots to 26 without anything being told.

## What else moved

Nothing. The click handler, the confirmation it asks for, the system line the room gets when somebody goes, and the
fact that the button is enabled whether or not a room is highlighted — all untouched. This is a button's face, not
its behaviour. `ClientForm`'s own comment
referred to “a single **Leave** button”, and now says what the button is drawn as, and where the word went.
