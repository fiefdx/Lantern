# The name taken is the name wanted

A file is saved into a folder that already holds something called `report.docx`. Until now the window had two
answers to that, and neither was "yes":

* a **received file** — the core threw `"<name>" is already there. Choose another name.`, which the person met in
  the status bar *after* having just chosen a folder;
* a **picture**, and a copy of a file this window had sent — no refusal at all, just `sunset (2).png`, `deck (3).pdf`,
  a number quietly invented to dodge the collision.

Asked, the answer was: overwrite it. So that is what happens now.

## What the old rule was for

`sharing-in-and-out.md` recorded the reasoning, and it was not silly:

> **A name that is taken gets a number, not a replacement.** `sunset.png` already in Documents means the second save
> writes `sunset (2).png`. A chat window that quietly overwrote a file the person never mentioned would be believed
> when it said "saved", and the file it destroyed would not come back.

That is true as far as it goes. What it missed is what the dodging costs, which is only visible after a month of
using the program:

* **the folder fills up with the same document.** A room shares `spec.docx` on Tuesday and again on Friday — which
  is what sharing a working document in a room *is* — and Documents ends up holding `spec.docx` and
  `spec (2).docx` with nothing in either of them, or anywhere, saying which one came out of the room and which one
  is stale.
* **the numbered name is a name the program made up.** A person who later looks for `spec.docx` finds the old one.
  The thing they were told was saved exists under a name they were never told about, and the status bar said
  `saved spec.docx to D:\Documents` — which was true at the moment it was written and is not the shape of what is
  on disk.
* **the refusal was in the wrong place.** For a received file the collision was discovered by the code doing the
  writing, so the person chose a folder, the window went quiet, and then said *choose another name* — a question
  asked at the end of an operation that could only be answered by doing the operation again from the start.
* **and it disagreed with every other Save in the machine.** Windows' own *Save as* asks "already exists, do you
  want to replace it?". A person arriving at a chat window already knows that rule. Making up a second, different
  rule about where files go is the kind of cleverness that has to be learned.

There is a real risk in overwriting — somebody's `report.docx` is replaced by the room's `report.docx` — and it was
raised and weighed rather than ignored. The judgement is that the person chose the folder and the name in it comes
from the file that was shared, so the alternative is not "safe", it is "a file they will not find and a file they
will".

## The rule, stated once

**The name a thing was shared under, in the folder you chose, over whatever wears it there.**

That now holds in all three places a transcript saves something:

| path | before | now |
| --- | --- | --- |
| a received file (offer strip's **Save to…**, card button, menu) | refused: *"already there. Choose another name"* | replaced (`File.Move(…, overwrite: true)`) |
| a picture (**Save picture to…**) | `sunset (2).png` | the plain name (`File.WriteAllBytes`, which always replaced) |
| a copy of a file this window sent (**Save a copy to…**) | `deck (2).pdf` | the plain name, `File.Copy(…, overwrite: true)` |

`FreePath` — the little helper that walked `name`, `name (2)`, `name (3)`… — is gone, and with it the last place in
the program that could invent a file name.

Two paths deliberately did **not** change:

* **The picture viewer's Save** uses a `SaveFileDialog`, where the person types the name themselves. Windows asks
  about a collision there in its own words, and that prompt is the rule everybody already knows. It would take a
  second, worse prompt to work around it.
* **Lantern's own received area** (`ReceivedPayloads`) still refuses to rewrite a payload it already has. That is
  not a person's folder and the name there is minted from a message id, so the collision means *the same file
  twice*, and truncating a file somebody has open in a viewer for no reason is a bad day with no upside.

## What is still refused, in words

Overwriting is a decision about a name. It is not permission to fail quietly, and every write that cannot happen
still says which it was — the file sitting there in Lantern's own area so it can be asked about again:

```
report.docx could not be saved there: Access to the path 'D:\readonly\report.docx' is denied.
```

Read-only folder, disk full, the file open in the program that made it, a name or a drive Windows will not accept:
all of them still arrive in the bar with the reason. Note that a collision is now off that list — a file that merely
*exists* is no longer a failure — but a file that is *held* still is, and that is the case where refusing is the
only honest option.

## The one overwrite that is not an overwrite

**Save a copy to…** on a file this window sent, choosing the folder that file is standing in. Then the source and
the destination are the same file, and reading a file and writing it back over itself is a way to lose it, not a way
to keep it. `File.Copy(from, to, overwrite: true)` is not the answer there. The window says where it already is:

```
deck.pdf is already in that folder
```

and writes nothing, and hands back the path it was asked for.

## And: "already saved at…"

There is a third branch that looks like a collision and is not. This window remembers where it wrote each received
file (`savedTo`, by transfer id), and asking for the same file into the same folder again answers with the path
rather than writing the same bytes a second time:

```
notes.txt is already saved at D:\Documents\notes.txt
```

That is a fact about something this window did, so it stays — but it is only a fact while the file is there. It is
now asked of `File.Exists` first. Save a file, delete it, ask again, and the old window answered `already saved at
D:\…` about a folder that was empty; v1.2's own checklist (`docs/testing/v1.2-sharing-checklist.md`, step 10) asks
for exactly that case and wants the opposite, and nothing in the automated suite had ever tried it. Now the request
goes through: on a machine that still holds the bytes they are written, and on one that handed them over long ago
the bar says `… is not arriving any more`. Neither of those is a claim that something was saved when nothing was.

## And while files were being written into folders

Writing this brought a second thing to the same two lines, which was fixed rather than walked past. A picture's file
name is whatever the other machine put in the frame, and `..\..\lantern-escaped.png` is a perfectly good JSON string.
The transcript's **Save picture to…** used that name in `Path.Combine(folder, name)` — and `Path.Combine` does not
normalise, so a name from the room could write outside the folder a person chose. The name is stripped to its last
part now (`ANameThatArrivesAsAPathIsWrittenAsAName`), which is what `ReceivedPayloads` has always done to what it
files into Lantern's own area, and what `FileTransferJob` does to a file name at the receiving edge — the picture's
name was simply the one that reached a folder unguarded.

## What holds it

| test | asks |
| --- | --- |
| `FileTransferTests.AFileArrivingWhereThatNameAlreadySitsTakesItsPlace` | the spool lands on an existing file and the arrived bytes win (this replaces `AFileIsNotQuietlyWrittenOverTheTopOfAnotherOne`, which pinned the refusal) |
| `SharedThingsTests.ASharedFileTakesThePlaceOfTheOneAlreadyInTheFolder` | the transcript's Save writes over what was in the way, one file in the folder, and its contents are the ones that came round the room |
| `SharedThingsTests.SavingAPictureAgainTakesThePlaceOfTheFirstCopy` | the same picture saved twice is one file at its own name (this replaces `SavingAPictureTwiceDoesNotDestroyTheFirstCopy`) |
| `SharedThingsTests.ACopyOfAFileThisWindowSentReplacesTheOneAlreadyThere` | **Save a copy to…** over an existing file |
| `SharedThingsTests.ACopyIntoTheFolderTheFileIsAlreadyInSaysSoAndWritesNothing` | the self-copy, refused out loud, the original's bytes untouched |
| `SharedThingsTests.ASavedCopyThatWasThrownAwayAfterwardsIsWrittenAgain` | checklist step 10 |
| `SharedThingsTests.ANameThatArrivesAsAPathIsWrittenAsAName` | a peer's name cannot walk out of the chosen folder |
| `FileTransferTests.AFolderThatWillNotTakeTheFileIsReportedRatherThanCrashing` | unchanged: a folder that will not have it is still said, with the reason |
