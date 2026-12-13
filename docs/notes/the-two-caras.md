# The two Caras

A room is allowed to hold two people who called themselves the same thing. That was decided in
`T6.1-edge-case-pass.md` and it was decided rightly: a nickname is chosen once, on the way into the program, there
is no way to change it from inside a room, and refusing a second “Cara” strands a person outside a room they wanted
to be in with nothing they can do about it. The room even says so when it happens — `there are 2 people in this room
called cara` — which is the sound of the program noticing a problem.

What it did next was nothing. The report was the predictable consequence: **when multiple users use the same name,
the UI cannot show who is who.** Four places, all of them the same mistake.

## What a window actually knew

The people column marked **both** Caras with `(you)`. Not one of them, and not neither: both. The host's own window
listed the guest Cara under the word `Host`, since the column decided who was hosting by comparing nicknames with
the host's. The two rows were the same colour, because the disc was coloured by hashing the name. The transcript had
two entries from “Cara” with nothing between them. And the room's own notice, the one sentence that admits there are
two of them, named neither.

One fault under all four: **a window identifies people by name, because name is all it was ever told about a
speaker.** It was not for want of an identity. `IParticipant` has always carried one and its own documentation says
so — *two people may share a nickname, ids may not* — and every member list on the wire is a list of
`FrameMember(ConnectionId, Nickname)` pairs. The room has never once confused two people. It just never said which
one it meant about anything anybody *said*, and a client was never told what its own connection was called, so it
could not pick itself out of a list of two identical names even wanting to.

The fix is therefore mostly a matter of saying the thing that was already known, and the interesting parts are what
to say, and who is allowed to say it.

## On the wire: `sender` and `you`

Two optional JSON fields.

```json
{ "t":"TEXT", "room":"Study", "nick":"Cara", "sender":"6f9c1e0b…", "text":"this one" }
{ "t":"HELLO_ACK", "nick":"Cara", "server":"Haitao's laptop", "you":"34885dbd…" }
```

`sender` rides on TEXT, PICTURE and FILE_META, and `you` comes back on the greeting, because a side cannot work out
its own id — the room assigned it, and only the room has ever seen it.

**The host stamps `sender` and ignores whatever the frame claimed.** A client's `SendAsync` may put anything in that
field; `ChatServer.SendText` overwrites it with `sender.ConnectionId` taken from the session the bytes arrived on.
This is not new policy, it is T2.4 applied one field along: the nickname in a relayed line has always been the
server's word for the sender and not the sender's, because relaying a claim about who is speaking is how you end up
with words in somebody's mouth. A claim about an *id* is exactly as much a claim, and a distinction between two
people that rests on what one of them chose to write about herself is not a distinction. `TheHostSaysWhoSpokeAndNotWhatTheFrameClaimed`
sends a line that says `sender: somebody-else` and asserts that the room reports the id it knows that connection to
be.

Both fields are optional, which is the only way anything joins this wire. A build from last month reads a TEXT frame
with `sender` in it and gets a line, exactly as it did with the styling fields of v1.7; a client talking to a host
from last month gets a `HELLO_ACK` with no `you`, keeps `OwnConnectionId == null`, and falls back to the name — the
old behaviour, wrong in exactly the case this is about, and the only answer available when the other half is older.
`AFrameThatSaysNothingAboutWhoSaidItIsStillAWholeLine` is the compatibility test, and it is worth keeping in mind
that it is a test of *both halves*: the reader must not mind the absence, and the writer must not assume the reader
minded.

`SenderId` is `string?` on `Message` itself, with `WithSenderId()` alongside `WithStyles()`, because a message that
arrived without one is a message from a build that had none, or a line read out of yesterday's transcript — and both
of those are lines that still have to be drawn.

## The tag

`PersonTag.For(connectionId)` is four lowercase hex digits folded out of the connection id, and
`PersonTag.SharedBy(members)` answers the only question a window actually has: *which of these people cannot be told
apart by name, and what does each of them get called.* A room where every name is different gets an empty dictionary
and looks exactly as it always did.

Three arguments settled here, each against something more attractive:

**Folded, not sliced.** Taking the first four characters of a GUID would be quicker and would read nicely. But ids
in this program are not all GUIDs: `LocalParticipant.Id` is `host-local` and a test's peers are `peer1`, `peer2`,
`peer3` — whose first four characters are `host`, `peer`, `peer`. A tag that repeats is worse than no tag at all,
because it is a tag that claims to distinguish. FNV-1a over the whole id, top digits taken, so a one-character change
moves every digit.

**Not a number.** “Cara 1” and “Cara 2” are friendlier to say out loud, and they are a lie two seconds later: when
one of them leaves, the other becomes “Cara 1”, and a transcript that was settled about who said what stops being
settled. A fold of the connection id cannot move while the connection lasts, and every window comes to it
independently.

**Grouped case-insensitively**, because that is how the room already counts namesakes — the notice says `called
cara`, lowercased — and a column that tags `Cara` and `cara` as one while the notice counts them as two, or the other
way round, is describing two pairs of people.

Four digits is 65,536 possibilities, which is more than a Bluetooth chat needs and is not a promise. `SharedBy`
therefore lengthens the digits until one room's namesakes are their own, from the same set of ids in every window, so
every window lengthens them at the same moment. `ACrowdOfNamesakesGrowsItsTagsRatherThanRepeatingThem` uses four
hundred Caras, which is a room nobody will ever hold — it is the only way to catch a collision-growth path that never
runs at two.

They went after the name in three places, and then one of those was taken back out, which is the next section down.
What remains is: after the name in a transcript headline, in the quiet ink, since a tag is said *about* a name rather
than being more of it; and in the room's own sentence, which is the part I would have missed:

```
cara - there are 2 people in this room called cara (3f9c, 9b10)
```

Both the notice and the transcript come out of `PersonTag.SharedBy` over the room's members, so they cannot describe
the same two people differently — and the notice is where a person learns what the four digits beside that name mean.

## The column does not wear its digits

They were in the people column to begin with — `Haitao 3f9c (you)` — and they are gone, on request. It was the right
call and it is worth knowing why, because it is not simply "less clutter".

The column is a list of people read by glancing at names. Four digits after a name is a second name, and a person
cannot quote it back to you: *sit next to the Cara with the 9b10* works in a room where everybody can see the same
screen and stops working the moment one of them has gone out of the room and the tags have been recomputed. And the
row has a part that is already there to be told apart by, at the start of every row, where the eye lands before it
reads anything — the disc. Once the marks are settled far apart from each other, the digits in the column were
explaining a distinction the row was already making.

What it costs, written down where a person can argue with it: two rows that say `Cara` are now distinguished by
colour alone, which is the one distinction a colour-blind person and a screen reader do not get. The transcript keeps
its digits, so the pair is still distinguishable in text where the entries are — but the column is not, and if that
matters more than the clutter did, the answer is not to put the digits back in the label and say nothing about the
colour; it is to say the distinction in the row's *text* in a form a person can quote.

`TwoPeopleOfOneNameAreWrittenAlikeAndToldApartByTheirMarks` holds the line: the column reads
`Host | Haitao (you) | Clients | User 2 | User 3 | Haitao`, no row contains a run of four hex digits, nothing at all
is painted after the guest's name (counted in the ink the used-to-be tag was written in), and the two discs are more
than 40 apart in RGB.

## The disc

Three fixed dark blues, chosen by hashing the name, was always going to repeat: three colours, and the name was the
hash input, so two Caras were *guaranteed* identical. The mark now comes from a colour wheel.

`PersonMark.HueOf(identity)` folds an identity to a hue, `InkOf(hue)` takes that hue down to an ink — repeatedly,
until the white letter standing on it clears `LeastLetterContrast`, 4.5:1 against the transcript's ink. That last
part is not decoration. A wheel of hues at a fixed lightness gives you yellows and cyans that are bright by any
measure, and a mark is small type on a small shape, which is not where a colour scheme gets to relax: `EveryMarkCarriesItsLetter`
folds six hundred identities and asks for the worst contrast among them. `ARoomsMarksAreInksAndNotAPaintChart` keeps
the whole wheel in one assertion so that when somebody says “that disc looks like a crayon”, the wheel has an answer.

Then: whose colours are settled together? The first answer was *the whole room*, walking every member and shifting
any hue that landed within 24° of one already handed out. It spreads the wheel more evenly and it is wrong, and the
reason is worth keeping:

> Moving people out of each other's way across a room means every disc in the window changes hue each time somebody
> comes or goes — including the marks already painted into the entries scrolled up the transcript, which are pixels
> and cannot follow.

A confusion only ever exists between two things that look alike. Two people with different names wearing near
blues are not a confusion; their names are one look apart. So the room is settled a **name** at a time: within each
group of namesakes the first (by id, so that every window agrees) keeps the hue its own connection folds to, and any
of them who lands near a namesake moves to the next hue clear of it. `NobodyRecoloursBecauseSomebodyElseArrived` is
the test for that, and it is the test that only exists because somebody asked the second question.

The honest limits, both of them written into the class: at 24° the wheel holds fifteen hues, and a sixteenth namesake
takes the nearest thing free; and a mark is a *repetition-breaker*, not an identification — the name and its tag do
the identifying, and anybody describing two people over the phone should be reading the digits.

## The entry wears what the row wears

The marks came out matching in the room and not matching on the screen, which is the bug this section is about: the
same person opening an entry in a different colour from the one their row in the column is wearing is a window
introducing a third person it never mentioned. Three separate holes let that happen, and each needed its own say-so.

**Your own lines wore a stranger's colour.** A window writes its own line into its own transcript itself — the
service is not what decides what this screen shows — and the message it writes from is the one it built before
sending, which carried nothing about who sent it. So *every line every window sent* was unattributed in its own
transcript. Fixed at the window (`SenderId = Service.OwnConnectionId` where the line is built), and again at the
services that keep the copy, because what is drawn when you come back to a room is replayed out of what the *service*
stored, and next week's transcript is made of the stored copy, not the one you saw. Both halves are asserted, in a
host window and in a client window: the second is the one that survives to be read.

**A line from an older build is matched on the name it does say** — but only when exactly one person in the room
answers to it. `marksOfAName` is settled with the rest of the room for exactly this: yesterday's transcript and last
month's build both arrive with nothing but a nickname, and a nickname that matches one member is that member.
Where two answer to it, the entry takes a colour of its own rather than wearing one of theirs: putting a person's
colour on a line that cannot be attributed to them is a claim about who spoke, and being wrong about it is worse than
being plain.

**The fake was guessing, and had to stop.** `FakeChatService.SimulateIncoming` used to fill in a sender id from the
nickname when one member bore it. That is the host's answer to make, not the double's — and while it was doing it,
the window's careful "match by name when exactly one fits, claim nothing when two do" was never the thing the tests
were exercising, because the line handed over the fake's shoulder already had an id on it. A double that settles a
question has settled the tests that were going to ask it. `SimulateIncoming` now passes the message through saying
exactly what the test said.

And `PersonColours.Of(id, nickname)` — a person not in this room at all — is still the last resort, so a line whose
author has left, or came from a room you are not in, is dressed from their own id and no promise is made beyond that.

## What is deliberately not distinguished

- A person **not in this room** gets `PersonColours.Of(id, nickname)`: their own hue, and no other promise. There is
  no room to settle them against, and pretending otherwise would be a colour with a claim on it.
- An entry whose author has **left** carries no tag. The room no longer holds the other one of them, and a tag with
  nothing to be told apart from is a mystery rather than a distinction.
- A line with **no sender id** — from an older build, or read out of yesterday's log — is written with a mark folded
  from whatever it does have, and is otherwise untouched. `ALineThatSaysNobodyInParticularIsStillALine`.
- Nothing was done about two people of one name in *different* rooms, which remains nobody's business
  (`TheSameNameInTwoDifferentRoomsIsNobodysBusiness` still passes and says so).

## What the windows are asked

`SameNameInTheWindowTests` (a `HostForm` with namesakes walked into it, then looked at):

- `TwoPeopleOfOneNameAreTwoRowsAndOnlyOneSaysYou` — one row claims to be the reader, and it is the row filed under
  this window's own connection; and the guest namesake sits *below* the word `Clients`, because the column listing
  her above it is the column saying two people run this chat.
- `TwoPeopleOfOneNameAreWrittenAlikeAndToldApartByTheirMarks` — the column reads exactly the names it was given,
  with no digits after any of them, nothing painted after a guest's name, and two discs far apart: the name is one
  thing a room can quote and the mark is what tells the two of them apart.
- `ALineYouSentOpensWithYourOwnMark` — a room with two Haitaos, a line typed and sent by the host of it, and the
  mark opening that line compared with the disc of the sender's own row; then away to another room and back, and
  compared again, because the replayed transcript is built out of what the service kept rather than what was shown.
  Take the sender's id off the line a window builds and this fails in both halves, in a host window and a client one.
- `ALineThatGaveNoIdWearsTheColourOfTheOnePersonItsNameMatches` — a line from a build that said nothing about who
  sent it, from a name the room holds once, opening in that person's colour.
- `ALineThatCouldBeEitherOfTwoIsNotMadeEitherOfThem` — the same line where the room holds the name twice, opening in
  neither of their colours.
- `TwoPeopleOfOneNameDoNotWearTheSameDisc` — the two rows' discs, sampled off a painted list, are more than 40 apart
  in RGB.
- `EachNamesakeEntrySaysWhichOneSpoke` — two entries from two Caras: each says which one in words, *and* the last two
  marks lifted out of the rich text are two colours, *and* each of them is the colour the same person is wearing in
  the column at the side. An entry that dresses its author differently from the row listing them is a third person
  nobody introduced.
- `ARoomWhereEverybodyHasADifferentNameSaysNothingExtra` — the column reads exactly what it read before this work
  started, digits and all.
- `TwoNamesakesInAWindowOnTheEndOfSomebodyElsesRadio` — the same two people in a **client** window, which is the
  half where the window knows nothing directly: it joins through its own room list, and the id that makes its row
  `yours` has come over a socket from a program that invented it a moment ago. Take the `you` out of
  `HELLO_ACK` and this is the test that says so, by claiming two rows are yours.
- `TheServiceDrivingTheWindowsKnowsWhichOfTwoNamesakesItIs` — no window: the test double the windows above are
  driven by used to find its own row by name too, which is the same fault one layer down and the more damaging one,
  since a double that cannot tell who it is teaches every UI test built on it to agree with the confusion. Join a
  room that already holds somebody of your own name and, before the fix, the fake handed `Me(room)` back as *them*,
  declined to add anybody, and reported a room containing a person who never joined.

Lifting the marks out of the rich text is fiddly enough to mention once: the control does not remember what colour a
picture was, so the bytes come back out of `RichTextBox.Rtf`, where the control has rewritten them as plain hex after
the size words, wrapped over lines, inside a group that has a `{\*\picprop}` in it. The box (`pichgoal330`) is what
says *this one is a mark*, which works because a mark is 22 dots whatever screen it is on — the same trick
`TranscriptPictures` uses to count them.

`NamesakeMarksTests` (no window in the way): tags differ and are four hex digits; `peer1`/`peer2`/`peer3` do not fold
alike; a tag does not move; a room of different names is tagged nowhere; four hundred Caras grow their tags; six
hundred identities all carry their letter; namesakes in a room are 40 apart; nobody recolours because somebody else
arrived.

`NamesakesOnTheWireTests`: a frame says who said it and keeps saying it through becoming a message again; a picture
and a file say the same; a frame that says nothing is still a whole line; the greeting tells a side what its own
connection is called *in the same words the member list uses* — an id a window is handed once and never sees again is
a fact about nothing; the host overrules a frame's claim about itself; two Caras' lines reach a witness with two
different ids, and those ids are the ones the room lists them under; and the room's notice contains the tags the
transcript beside it will be showing.

## A thing this found in the fakes

`FakeChatService` asked whether a message was the local user's by comparing nicknames, which is the same fault one
layer down — it would have handed `(you)` to a namesake's line in every UI test that used it. It now has a `SelfId`
and stamps its own lines with it; and when a test arranges a line by nickname, `Arranged` resolves it only if
exactly one member bears that name, leaving the id null when the name is ambiguous. A fake that invents a sender id
for an ambiguous name is a fake that has decided the answer to the question the test was going to ask.

## Two more quiet ones

The fault turned up again after that in `ChatForm`, and a second one alongside it that is not about names at all —
both quiet enough that a person filed them as unrelated bugs. See `the-file-that-arrived-twice.md`:

* `CameIn` decided whether a file's bytes were incoming by comparing its sender's nickname with this window's. Two
  Caras and the other one's file is taken for this window's own, which means its card has no Save button: a file
  sent from here comes off the disk it went out from, and this machine has never held those bytes. Asked of the
  connection id now, with the name kept as the fallback for a build that said nothing.
* A second one, not about names at all: the same button says nothing when this window has none of a file's bytes
  anywhere — an entry replayed from a transcript this machine kept. The menu asks first; the card's button cannot,
  because a picture is one character to a RichTextBox. It says why now.
