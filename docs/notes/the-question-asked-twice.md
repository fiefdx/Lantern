# The question asked twice

Two things left the window in this pass, and they are one change rather than two, because they were one mistake
wearing two hats: **a fact said in the wrong place, in addition to being said in the right one.**

## The strip above the columns

For as long as F8 has existed, an arriving file raised an amber band across the top of the window — the sender's
name, the file's name and size, and two buttons, `Save to…` and `Decline`. It was the answer to a real problem:
the bytes are already coming whether anybody answers or not, so the window must say so without taking the room
away from the person typing, and a modal dialog would have done exactly that. In 2024 that reasoning was right
and the strip was the correct shape.

What changed was underneath it, quietly, over three versions:

- **The entry became the file's home.** `the-file-that-arrived-twice` closed a bug where one shared file produced
  two transcript items, and left the announcement frame's `MessageReceived` as the single writer of the entry.
  Once there was exactly one entry per file, that entry started carrying the card the mockup asks for: the file's
  name, its size, what kind of thing it is, and a download button on the card itself.
- **The transcript learned to save.** v1.2 added right-click → **Save file to…** (`sharing-in-and-out`), on the
  argument that a person who wanted a file in their own folder might notice hours after it arrived — and the
  strip comes down the moment it is answered, so the strip was already the *worse* of the two ways.
- **Saving grew rules.** `the-name-taken-is-the-name-wanted` settled that a save takes the name it was given over
  what is in the way, that a self-copy is refused, that "already saved at…" is only a fact while the file is
  there. Every one of those rules had to be implemented, and then found again, on both paths — because there were
  two paths. The strip had folder knowledge the entry had never been told about; the entry had the
  `savedTo` memory the strip did not consult.

So by the time anybody looked, the strip was asking a question the card underneath it was already asking, in a
place where a file has no name of its own — which is why the strip had to *retell* the name — and it could only
hold one file at a time, so the second arrival in a minute had nowhere to live except the words "1 more waiting".
Two ways of answering one question is two sets of rules about where a file may be written. That is not a
hypothetical maintenance burden; it is the reason the two paths had already drifted.

**What went**: `pnlFileNotice`, `lblFileNotice`, `pnlFileActions`, `btnFileSave`, `btnFileDecline`, `unanswered`,
`offered`, `ShowOffer()`, `FileOfferText`.

**What stayed**: the announcement's entry in the transcript, with its card and its button; right-click → **Save
file to…**; the progress bar in the status strip, with **Stop**; `AskForFolder` as the one seam; and every rule
about overwriting, which now has exactly one road to be correct on (`SaveReceivedAsync`).

### Refusing a file

`Decline` was the button nobody could do without, and it turned out to be the button nobody could tell apart from
`Stop`. Both cancelled the transfer, which is the only thing refusal means on this wire: throw the spool away and
tell the sender, so their bar stops instead of pushing bytes into a socket nobody is reading (F8 asks for this in
those terms). Which one you pressed depended on which band of the window you happened to be looking at. One act,
one button: **Stop**.

A file that arrived whole and was never answered is not refused by being ignored; it waits in Lantern's own area,
and its entry keeps its button, which is a better answer than a strip that held the oldest one and forgot the
rest.

### What it did to the window

The strip was docked to the top and appeared and disappeared with each offer. So the columns were reparented
twice per file, and getting the docking order wrong put the strip across the top forty-five pixels of the
transcript — a failure nothing in the strip's own properties showed, which is why `IncomingFileUiTests` used to
contain a test measuring where the columns started. A window that never changes shape cannot get any of that
wrong. `TheWindowKeepsItsShapeWhenAFileArrives` keeps the shape pinned, and
`AnIncomingFileIsAnnouncedOnceAndNotAlsoInTheWayOfTheWindow` asserts the strip is not merely hidden but gone, and
that nothing else in the window woke up when a file arrived.

## The word "Receiving" in the people column

The mockup gives each member row a status on the right, and the window drew amber **Receiving** across from a
person while a file was arriving from them, in place of their connected dot.

A person sending a file is not doing something. A file is arriving. The distinction is not pedantic: the row is
the answer to *who is in this room*, and it changed — twice per transfer, since it also changed back — to report
something that had its own entry in the transcript, next to the thing it was about, with its own name, size and
progress bar. The column was a second log, a worse one, of what the transcript was already keeping; and like the
strip it could not represent more than one transfer at a time, so with two files in flight two rows turned amber
and neither said which file.

`LstMembers_DrawItem` now always draws the dot, and nothing else. `APersonWithAFileComingInIsDrawnLikeEverybodyElse`
paints the column either side of a file starting to arrive and requires the two paintings to be identical
pixel-for-pixel, which is the only assertion that cannot be satisfied by a future change that "just" adds a small
word.

## The rule underneath

> **Say a thing once, where the thing is.**

Worth keeping as a test when changing the window: for anything the window reports, ask where the *thing* lives,
then ask whether the report is there. If it is somewhere else as well, one of the two is going to drift, and the
one that drifts will be the one nobody thought was load-bearing.

— *Files*: `UI/ChatForm.cs` (`OfferFile`, `SaveReceivedAsync`, `StopCurrentFile`, `LstMembers_DrawItem`),
`UI/ChatForm.Designer.cs`
— *Tests*: `IncomingFileUiTests`, `MemberColumnTests`, `OneItemPerSharedFileTests`, `SharedThingsTests`
— *See also*: `the-file-that-arrived-twice.md`, `the-name-taken-is-the-name-wanted.md`, `sharing-in-and-out.md`
