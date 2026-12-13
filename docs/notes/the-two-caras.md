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

The tags go where the distinction is needed and nowhere else: after the name in the people column, after the name in
a transcript headline, both in the quiet ink, since they are said *about* a name rather than being more of it. And
they go into the room's own sentence, which is the part I would have missed:

```
cara - there are 2 people in this room called cara (3f9c, 9b10)
```

Both come out of `PersonTag.SharedBy` over the room's members, so the notice and the column cannot describe the same
two people differently — and the notice is where a person learns what the four digits beside that name mean.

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
- `TwoPeopleOfOneNameAreNamedWithWhatTellsThemApart` — both carry a tag, the tags differ, the tags are in the row's
  *text* (a screen reader is handed the text, not the ink), and the tag is painted: the quiet ink a tag is written in
  is counted in the row, with a tolerance tight enough that an antialiased name edge does not count as one — which is
  what makes the second half of the assertion, that an untagged row shows none of it, mean something.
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
windows will draw.

## A thing this found in the fakes

`FakeChatService` asked whether a message was the local user's by comparing nicknames, which is the same fault one
layer down — it would have handed `(you)` to a namesake's line in every UI test that used it. It now has a `SelfId`
and stamps its own lines with it; and when a test arranges a line by nickname, `Arranged` resolves it only if
exactly one member bears that name, leaving the id null when the name is ambiguous. A fake that invents a sender id
for an ambiguous name is a fake that has decided the answer to the question the test was going to ask.
