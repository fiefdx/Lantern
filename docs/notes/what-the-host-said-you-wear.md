# What the host said you wear

v1.8, increment 8. The colour of a person's disc stopped being something each window worked out, and became
something the host decided and said.

## How it was done before

`PersonColours.For(members)` folded each connection id onto the colour wheel with FNV-1a, then moved a newcomer
along the wheel until they were `LeastSeparation` degrees from anybody in the room sharing their name. No wire
agreement at all, and the header said why in as many words: *"which is the whole reason this is folded out of the
ids rather than dealt out by the host as people join."*

That argument had a premise it never examined: that every window folding the ids is folding the same list. It is
not. Three things were true at once.

- **Windows see the room at different moments.** A person joins: the host's room has them, the member list is on
  its way to the clients, and one client has not heard yet. The two Caras the host is separating are, in that
  client, still one Cara — so the client shifts nobody, or shifts the wrong one. Same function, same ids, two
  answers, because the *room* each window was shown was a different room.
- **A window that has just arrived sees an empty room**, then a room of one, then a room of five — computing a
  fresh set of hues on every member list as it goes, and having no way to know that the four people already in
  the room had settled on theirs when the room was half the size.
- **The entries above cannot follow.** This was the one that made it a bug rather than an inefficiency. The mark
  beside a transcript entry is painted into the RTF at the moment the line is appended, and `marks` is rebuilt
  from the current member list on every change. So when a second Cara arrived and the first was shifted along the
  wheel to make room, the first Cara's *disc* moved and her thirty lines above kept the colour she had been given
  before the second of her existed. `d8123cc` fixed the three ways a window could dress an entry differently from
  its author's row *at the same instant* — and could not fix the ones where the window had been correct when it
  painted and the room moved underneath.

One window, disagreeing with itself, was reported as: the colours in the transcript do not match the people list.
Two windows doing it was reported as: my window shows Cara in blue and yours in green.

## Where the decision lives now

**The room decides, once, when a person is let in.**

`Room.AddMember` → `Settled` puts the newcomer in the room's own `hues` table, keyed by connection id, and stores
them carrying that hue. The rule is unchanged (`PersonHues.ForNewcomer`: fold from the id, step clear of the
namesakes already wearing something) except in the one respect that matters — it is evaluated **once, in one
place**, against the room as the room actually is:

- A colour given is a take back never. Whoever was there first keeps what they were given; only the newcomer
  moves. That was true before as well, but *before*, it was true separately in every window, which is what let the
  windows disagree.
- The table keeps the hues of people who leave. A person who went away is still the person who wrote the line
  above, and a window painting that line needs to be able to ask what they were wearing. Coming back puts the same
  colour on the same person.
- A room rebuilt under a new name arrives carrying its people *wearing* their hues, and `Settled` refuses to
  overrule a colour it was handed.

## How it gets to the windows

Two places on the wire, both optional, both stamped by the host out of its own view — never read from what
arrived, for exactly the reason the nickname and the sender id are not (`T2.4`): a field a peer fills in about
somebody else is a claim, not a fact.

- **`MEMBER_LIST`** carries `hue` beside each member (`FrameMember(id, nick, hue)`), because the member list is
  where a window learns who is in the room, and a window that learns *who* and *what they wear* in two separate
  goes paints the room in two colours until the second go arrives. `ClientState.ApplyMemberList` puts the hue on
  the `User`, so `Service.Members` — which is what the people column is built from, in the host's window as much
  as in a client's, since the host's own window reads a `ClientState` fed by the local participant — arrives
  already knowing.
- **`TEXT`, `PICTURE`, `FILE_META`** carry `hue` beside `sender`, stamped from `Room.HueOf(sender)`. So an entry
  is painted what its author was wearing *when they wrote it*, in every window, including one opened after they
  left, and including the ones where they are no longer in the people column at all.

`ChatForm.MarkOf(Message)` consults them in that order: the room's table for anybody present, then what the line
itself says, then — only when the entry has neither an id nor a hue, because the build that sent it predates
both — the author's name, matched only when exactly one person in the room answers to it. Nothing is guessed.

## The fallback, and why it is still there

A peer running an older build sends member lists with no `hue` and lines with no `hue`. `PersonColours.For` then
folds colours out of ids the way every build always did, and every window holding the same list still agrees with
itself. It is per-person rather than per-room, so a room half-told by a peer that has not been updated is half
told and half folded — and the folded ones are moved clear of the told ones under them rather than landing on top
of them, which would put two people in one colour. `ToldAndUntoldAreStillToldApartFromEachOther` and
`AFrameThatSaysNothingAboutColourArrivesSayingNothing` hold both halves.

## Where the arithmetic went

`PersonHues` (Domain): `HueOf` (the FNV-1a fold), `Apart` (round the short way), `Freed` (this hue, or the next
one along nobody is wearing), `ForNewcomer` (the room's rule). It moved because the host decides, and the host is
not a window; `PersonMark.HueOf`/`Apart` are now thin delegates, so a window folding one for itself folds the one
everybody else would have. `System.Drawing.Color` stays on the UI side: what crosses the wire and what the domain
holds is a number of degrees.

**A trade-off worth stating.** The people column distinguishes namesakes by colour alone — no digits since
`d8123cc`, on the argument that "Cara 1" changes who it means when a Cara leaves. That is only safe while the
colour is the same in every window and does not move under anybody, which is precisely what moving the decision to
the host buys. The transcript still says the distinction in words as well (`TagOf`), because a transcript is
quotable and a disc is not.

— *Files*: `Domain/PersonHues.cs`, `Domain/User.cs`, `Domain/Room.cs`, `Domain/Message.cs`,
`Domain/FileTransferJob.cs`, `Transport/Frame.cs`, `Transport/FrameHeader.cs`, `Core/ChatServer.cs`,
`Core/ChatServerFiles.cs`, `Core/ClientState.cs`, `Core/FileTransfer.cs`, `UI/PersonColours.cs`,
`UI/PersonMark.cs`, `UI/ChatForm.cs`
— *Tests*: `RoomColourTests`, `NamesakesOnTheWireTests`, `NamesakeMarksTests`, `SameNameInTheWindowTests`
— *See also*: `the-two-caras.md`, `the-question-asked-twice.md`
