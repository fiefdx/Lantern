# The file that arrived twice

One file shared with a room, and the receiving window showed two items for it. Both said the same thing in the
same words, one under the other: the name, the size, the sender, the little download button. Clicking the first
button saved the file. Clicking the second one — which is the one the eye goes to, being nearer the bottom of a
transcript — wrote nothing, and the bar said *report.txt is already saved at…*, which is true, and is not what
anybody reads.

Reported as two bugs. It is one bug and a consequence.

## Two windows wrote the same line

A file on the wire is announced by a single `FILE_META` frame, and that one frame says two different things:

* *this line belongs to the room* — a transcript entry, with the sender's name and mark, the day it happened;
* *somebody wants to hand you a file* — an offer, which is the strip at the bottom with **Save to…** and **Decline**.

`IChatService` passes both on, correctly: `MessageReceived` carries the entry, `IncomingFile` carries the job.
`FileTransferTests` had long since pinned that pair down, including that both windows agree on the entry's id and
the transfer's.

`ChatForm` answered the first by appending the entry, and answered the second by appending the entry *again*:

```csharp
private void OfferFile(FileTransferJob job)
{
    Append(new FileMessage(job.SenderNickname, job.RoomName, …));   // ← the second copy
    Track(job);
    unanswered.Add(job);
    ShowOffer();
}
```

The comment above it argued for writing the line at announce time rather than at completion time — the sender's
window wrote its line the moment it sent, and a room whose transcript reads differently in different windows is a
room where two people cannot agree about what happened. That argument is right and nothing about it is changed
here. What was wrong was drawing a conclusion from it: the line had *already* been written, by the handler for the
frame that says it. `OfferFile` owns the strip. It does not own the transcript.

The three ways in which writing the transcript's line from the offer was worse than merely duplicating it:

* **the room was ignored.** `ShowIncoming` filters on the room a message belongs to; `Append` does not, because by
  then the room has been settled. A file announced into Room 1 while you were reading Room 3 put its card into
  Room 3.
* **the order was wrong.** The entry arrived first and its card second, so the transcript's own record of what
  happened when had the two halves of one event swapped.
* **the id was a copy rather than the thing.** The entry from the frame carries the sender's connection id off the
  frame; the entry from the job carries whatever the job had been told. Two sources of one fact.

`OfferFile` now does three things: `Track`, `unanswered.Add`, `ShowOffer`. The transcript is written by
`MessageReceived` in every window, once, in its own room.

## Why not one test saw it

There is a sentence in `FakeChatService` that says *a fake with looser rules than the thing it stands in for is how
a window comes to pass a test the room fails*. It was written about something else. It is exactly this.

```csharp
public FileTransferJob SimulateIncomingFile(…)
{
    var job = new FileTransferJob(…);
    IncomingFile?.Invoke(this, job);      // and that was all of it
    return job;
}
```

The fake raised the offer and never the message. So every file test in the suite — `SharedFileCardTests`,
`IncomingFileUiTests`, the progress-bar tests, the decline tests, thirty-odd of them, all written against the fake
— saw exactly one card, and a Save button that worked, because the single card they were looking at was the copy
the offer had written. The room, which sends both events, saw two.

So the fake is now told to say what the frame says:

```csharp
if (room is not null)
{
    SimulateIncoming(new FileMessage(from, room.Name, fileName, sizeBytes, job.Id, id: job.MessageId)
    {
        SenderId = senderId,
    });
}

IncomingFile?.Invoke(this, job);
```

One announcement, which is a line and an offer together, in that order, as `ChatClient.Handle` does it. Nothing else
in the fake changed and no existing test needed adjusting — which is the reassuring half of the story: the window
was wrong, not the tests, and the tests were only too happy to keep passing once the fake stopped hiding the second
event.

The uncomfortable half is the general rule, and it is worth writing down where somebody will find it again: **when a
fake stands in for a transport, it has to be as noisy as the transport.** A fake that drops one of two events does
not make the tests easier. It makes them describe a program that does not exist.

## Three silences on one button

The duplicate explains the dead button, but while looking, two other ways the same button says nothing at all turned
up — and “says nothing” is the common shape of these.

**A card this window has none of the bytes for.** `SaveSharedAtAsync` returns null when it cannot find the transfer,
and null is silent. The context menu asks first (`CanSaveSharedAt`) so it never offers this, but the card's own
button does not ask — a picture is one character to a RichTextBox and the only way to aim at its button is to hit
test pixels, which never consults the menu's predicate. So a card out of a transcript this machine kept, or one
whose file was declined, or one whose transfer ended before anybody was asked where to put it, looked like a button
and did nothing. It says which now:

```
cannot save old-scan.pdf: this window has no copy of it
```

**A file from somebody else wearing this window's own name.** `CameIn` — the test for “these bytes came in from
somewhere, so there is something to save” — compared the job's sender nickname with this window's nickname. Two
people in a room may answer to one name; `the-two-caras.md` is about that, and this is the same fault in a place
nobody was looking. Another Cara's file looked like this window's own file, and a card that believes it was sent
from here has no button at all: the sender's copy comes off the disk it went out from, and this machine has never
held those bytes. Now the id answers it when both sides have one, and the name is only the fallback for a build
that said nothing:

```csharp
if (job.SenderId is { Length: > 0 } theirs && !string.IsNullOrEmpty(mine))
{
    return !string.Equals(theirs, mine, StringComparison.Ordinal);
}
```

**“It is already saved at…”** — the one that fired in the reported case, which is a fact rather than a refusal, and
is still worded like one to somebody who just watched a file dialog appear and a file not appear. Left alone; with
one card per file it can only happen when it is true.

## What holds it

`OneItemPerSharedFileTests`, and the first two of them are the ones the fake could not ask:

| | asks | needs |
| --- | --- | --- |
| `AFileSharedWithARoomIsOneItemInEveryOtherWindow` | one card in the other person's window and in the host's | a real server, a real `ChatClient`, two windows |
| `TheButtonOnAnIncomingFilesItemWritesThoseBytes` | the button, clicked for real, and the bytes on disk | the same |
| `AnItemWithNoBytesBehindItSaysSoRatherThanSayingNothing` | the bar says why, and no file is written | the fake |
| `AFileFromSomebodyElseOfTheSameNameIsStillSomebodyElsesFile` | another Cara's file is still savable | the fake |
| `AnItemBelongsToTheRoomItWasAnnouncedTo` | a file announced in Room 1 does not appear in Room 3 | the fake |

Each was checked by putting the fault back: the duplicate re-added fails the first two; the id comparison removed
fails the namesake one; the status line removed fails the third. The host's window is in the first test on purpose.
It is where the duplicate looked most convincing, because a host sees an announcement twice over — once from the
person who sent it, and once on its own way out to the room.
