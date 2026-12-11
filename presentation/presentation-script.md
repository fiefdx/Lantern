# Lantern — the ten minutes, spoken

The script that goes with `Lantern-project-presentation.pptx`. It is written against the course guidelines:
about ten minutes, non-technical audience, no code anywhere on screen, every group member taking part, a
demonstration of the important features, and the lesson the group actually learned.

Speaker parts are a suggestion based on who owns which module (the owners are in `CONTRIBUTING.md`).
Swap them freely - what matters is that all four take part, and that driving the laptops counts as taking part.

```
0:00  01 Title                    HAITAO        0:25
0:25  02 What the project is      HAITAO        0:40
1:05  03 Why we built it          HAITAO        0:40
1:45  04 How it works             OKECHUKWU     0:45
2:30  05 How we designed it       JULIA         0:50
3:20  06 The decision that saved  OKECHUKWU     1:00
4:20  07 THE DEMO                 VICTORY talks; three operators   3:00
7:20  08 What we are proud of     HAITAO        0:45
8:05  09 The lesson we learned    JULIA         1:10
9:15  10 Limits and what's next   VICTORY       0:50
10:05 11 Thank you                VICTORY       0:20
10:25 end
```

The demo is three laptops now, which is why the clock runs a few seconds past ten. That is the right trade: a
room with three people in it is the product, and a pair only proves a pair. If the rehearsal comes in over
eleven minutes, take it out of slides 5 and 6 - not out of the demo.

The words themselves add up to about nine and a half minutes of talking; the rest is the show-of-hands, the
hand-overs, and the pauses a demo needs when you are waiting for a file to arrive. Rehearse with a timer once -
after that the numbers are only there to tell you which slide to shorten.

Three machines, three operators, one voice:

| machine | who | what it does in the demo |
| --- | --- | --- |
| **A** | **Haitao** | the host. Starts the room, sends the loud message, is the one that announces the walk-away |
| **B** | **Julia** | sends the photo, then walks off with it |
| **C** | **Okechukwu** | sends the three-megabyte document, and is the proof the room kept talking while B was gone |
| slides | whoever is nearest the clicker | never Haitao: his hands are on the host |

**Victory narrates and touches nothing.** A narrator reaching for a keyboard is how a demo looks like it is
falling apart, even when it is not.

Two rules that matter more than the words:

* **Nobody talks while the demo is being clicked, except the narrator.** Two people explaining one click is
  how a demo looks like it is going wrong.
* **Practise the walk-away twice, on these three machines.** Carrying a laptop out of range is the moment
  people remember, it is the one place where an awkward pause is visible to the whole room, and it is also the
  step that depends on two radio links surviving at once - see the fallback below.

---

## Before you stand up

The night before, and again at the break:

- [ ] Laptop A plugs into the projector, and the projector shows **duplicate**, not extend. Confirm the slide
      window and the app window can both be seen.
- [ ] A second HDMI cable in the bag, and a copy of the deck on a USB stick.
- [ ] **All three** laptops at full charge, power cables packed, sleep disabled on all three (closing a lid
      mid-demo ends the room - the host *is* the server).
- [ ] Bluetooth on all three, and **already paired**: A with B, and A with C. **B and C do not need to be
      paired with each other** - nothing in this design talks sideways. Pairing on stage is the single most
      common way this demo dies.
- [ ] The three-machine run rehearsed twice end to end, including the walk-away, on these exact machines.
      That is the only way to find out whether A's card will hold two client links, which is the one question
      this demo asks of the hardware.
- [ ] Lantern open on all three. Nickname typed on all three. None connected yet - the joining is part of the show.
- [ ] On C: a document of about three megabytes on the desktop, named something a person would recognise.
- [ ] On B: two or three photos, one of them small.
- [ ] Sound on, volume audible from the back of the room: the notification beep is part of the demo.
- [ ] Phone on silent, notifications off on all three laptops, mail client closed.
- [ ] One run of the whole thing end to end, out loud, timed. If it comes in over eleven minutes, cut the third
      story on slide 3 and the last bullet on slide 5 - never cut the demo.

**The fallback, agreed and rehearsed, so nobody has to work it out on stage.** It is deliberately not on the
slide any more - the slide says what we plan, not what we are afraid of - which is precisely why the decision
has to exist before the room does. Two versions, picked at the rehearsal and written on this sheet:

1. **A will not hold two links at once.** This is a real limitation of some cards - our own field notes record
   adapters that refuse a third session. C stays in its bag for the first three steps and joins after the
   walk-away, which still shows a room growing. Say nothing about it; nobody knows what was planned.
2. **The radio in this room is hostile.** B and C sit down and the second half runs on **one laptop with two
   copies of the program**, talking over the same stand-in radio the automated checks use. Same windows, same
   behaviour, no signal involved. Say it in one flat sentence - "the wireless here is being difficult, so here
   they are side by side on one machine" - and carry on. The class will not know the difference, and
   pretending otherwise would be a strange thing to do in front of an assessor.

---

## 01 · Title — Haitao, 0:25

> Lantern. Group chat for the room you are actually in.
>
> There are three laptops on this table. None of them is connected to the internet, and none of them knows the
> building's Wi-Fi password. In about eight minutes they will be having a conversation, and one of them will
> have handed a document to another.
>
> *[gesture at the three machines]* Haitao, Okechukwu, Julia and Victory. And this is Lantern.

**Hand to yourself on slide two. Nothing to click yet.**

---

## 02 · What the project is — Haitao, 0:40

> Lantern is a chat room that lives in a room. Four people open it, one starts a chat, the other three join, and
> from then on they are in the same conversation.
>
> Four things we cared about. Rooms, so a class can have one conversation per group. Messages that can shout -
> bold, big, coloured, emoji. Pictures and files, straight into the conversation. And nobody signs up: a nickname
> is the whole registration.
>
> *[point at the screenshot]* That is the first window. Type a name, then start a chat or join one.

---

## 03 · Why we built it — Haitao, 0:40

> Here is what this is for.
>
> Ten forty in a classroom: the Wi-Fi dies mid-exercise and the instructions were online. Seven fifteen at a
> trailhead: no signal, and the plan changed last night. Four o five on a loading bay: the network stops where
> the wall stops.
>
> Show of hands - who has had a class or a trip die because the network did?
>
> *[stop talking. Wait for the hands.]*
>
> Every one of those groups is standing within five metres of a laptop. They are not short of hardware. They are
> short of a way to talk that does not depend on something far away.

---

## 04 · How it works — Okechukwu, 0:45

> One laptop becomes the room.
>
> One person presses **Start server**. That laptop holds the list of rooms and passes everything on. Everyone
> else presses **Scan**, their laptops find the room by themselves, and they click it. No password, no
> invitation.
>
> After that the radios do the work: messages, photos and files go laptop to laptop over Bluetooth - the chip
> already in every one of these machines.
>
> *[tap the dark box]* One laptop in charge, everyone nearby talking to it.
>
> And this is worth remembering: there is no server anywhere else. Nothing stored in a cloud. The only place
> your words go is the other laptops in this room.

---

## 05 · How we designed it — Julia, 0:55

> We planned it so every week ended with something you could see working. No week without a demo.
>
> Week one, a window that opens. Week two, two windows chatting. Week three, rooms that survive closing the app.
> Week four, real Bluetooth. Week five, pictures, files, sounds. Week six, walk every use case end to end and
> tag a release.
>
> How we worked mattered just as much. Every part had an owner and a backup, so nothing stalled when somebody
> was ill. Nothing counted as finished until somebody else had run it. No warnings allowed, so problems stay
> visible. And everything came with a page saying how you use it.
>
> That is why there are 850 automatic checks, running on any machine in seconds.

---

## 06 · The decision that mattered — Okechukwu, 1:00

> One decision shaped everything else.
>
> The radio was the risky part: pairing behaves differently on every machine, and the other laptop is usually
> switched off in the lab. So we refused to build on top of it.
>
> Everything that sends something was written against a simple agreement - *send this, receive that* - and
> behind it we built a **pretend radio**. Two weeks later the whole chat was finished and tested, and no
> Bluetooth had been touched. When the real one arrived, it slotted into a program that already worked.
>
> Four smaller decisions sit under it, all on the slide. One laptop in charge, so everybody sees the same list.
> Our own message format, so a message can carry bold text, a picture, or half a file. A big file going over in
> small pieces, with the sender waiting when the receiver is full - which is why nothing gets lost.

---

## 07 · The demo — Victory talks, three operators, 3:00

*The projector shows **A** and nothing else. B and C live in Julia's and Okechukwu's hands, lid open, screen
bright, held at chest height - and lifted toward the room at the three moments marked below. If the room has a
second monitor, B and C go on it side by side and nobody lifts anything. What the room must never have to do is
imagine a screen it cannot see.*

**Step one — three laptops. About 55 seconds.**

> Three laptops on this table, and not one cable between them.
>
> *[A: nickname already typed; press Start server.]*
>
> A has just become the room. That line at the bottom of the projector is A saying it out loud.
>
> *[B: press Scan. Wait for the list to come back.]*
>
> B is looking. Nobody told it a room existed, or where it was, or what it was called.
>
> *[B: pick the room, join.]*
>
> B is in. *[C: Scan, pick, join.]* And C the same way - two clicks each, nothing installed, nothing
> configured, no code read out across a table.

**Step two — say it loudly. About 30 seconds.**

> Now something that matters. *[A: type "MEET AT THE TRAILHEAD IN 10", bold, biggest size, send.]*
>
> That is a message shouting the way a person would. B, C - *[lift both]* - same words, same size, same shout.
> The emphasis is not a picture of text. It travels inside the message, so nobody in the room has to guess what
> was meant.

**Step three — hand something over. About 50 seconds.**

> Talking is half of it. B - a photo, please. *[B: pick a picture, send.]*
>
> It lands in the conversation, where a photo belongs. Double-click - *[open it]* - there it is.
>
> And C has something heavier. Three megabytes. *[C: send the file. Let the progress line appear.]*
>
> Read that line with me: how far it has got, out of how much. It goes over in small pieces, and if the laptop
> receiving it is the slightest bit behind, the one sending it waits. That is why nothing gets lost, and why
> the number can be trusted.
>
> *[Let the beep be heard.]* And you heard that - somewhere, something landed.

**Step four — walk away. About 30 seconds.**

> Last thing. Julia is going to take B for a walk.
>
> *[She walks. Slowly, and she does not hurry the pause.]*
>
> A says so - not "something went wrong", not a spinner: one person left the room. And look at C - C never
> stopped talking, because a room is not a phone call.
>
> *[Julia walks back, taps join.]* Back in, no fuss.

**Step five — one line to close it. About 15 seconds.**

> Three laptops, no network, no accounts, about a minute from switched on to being in the same room. That is
> the product.

*If anything fails:* one flat sentence, then carry on as if nothing had happened, because nothing has. "The
wireless in this room is being difficult, so here they are side by side on one machine." Whichever fallback was
chosen at the rehearsal is the one that gets used - nobody invents a plan in front of a room.
## 08 · What we are proud of — Haitao, 0:45

> Two things I would show a friend first, both on this slide.
>
> Left: the message that carries its own urgency. People do not speak in lower case. And because the emphasis is
> part of the message rather than a picture of it, every laptop shows the same thing - and two windows
> disagreeing about what was said is a room that cannot agree afterwards what was said.
>
> Right: the file. It arrives as a card with a save button and tells you how far it has got. Not a spinning dot
> - a number. That is a file you can trust in the middle of a job.

---

## 09 · The lesson we learned — Julia, 1:10

> The guidelines ask what we would do differently. Same answer as the most important thing we learned.
>
> Make the part you can test, then plug the hard part in.
>
> We did it by accident, early, with the pretend radio, and it saved us: the radio was the part we could not
> control, so we did not build on top of it.
>
> Again, without thinking: write the test before the behaviour, show something working every week, and let
> somebody else be the one who says it works.
>
> Earlier, this: two real laptops on a real table in week one, not week five. Assumptions survived far too long
> - perfectly true on one machine, quietly untrue on the second. And one written page, agreed first, about
> exactly what goes over the air. Ours came late, and for a while two windows disagreed about formatting because
> each had assumed something different.
>
> So if we started over: keep the plan, change the order. The risky thing goes last, on purpose.

---

## 10 · Limits and what's next — Victory, 0:50

> What it is not, because you should hear this from us.
>
> Not wide area: about ten metres, one room. Not independent of the host: if that laptop sleeps or walks off,
> the room stops. Not fast: a photo is seconds, a twenty-megabyte film is minutes, so send the message rather
> than the movie. And not encrypted by us yet - today the door is the pairing Windows does.
>
> That last one is first on the list. Then a locked channel, a laptop that wandered out of range getting back
> what it missed, and a phone version - plus a host on a USB stick, for machines you may not install anything on.
>
> We would rather you heard the limits from us than found them on a hillside.

---

## 11 · Thank you — Victory, 0:20

> Lantern. The room talks.
>
> It is on the table here - come and join a room and try to break it. Thank you, and questions.

*Go and stand by the laptops. A classmate joining a room is a better ending than any slide.*

---

## Questions you will get, and who answers

| Question | Who | The short answer |
| --- | --- | --- |
| Is it secure? Can people read our messages? | Victory | Nothing leaves the room, and nothing is stored anywhere. Today the door is Windows pairing; a locked channel of our own is the first thing on the list. We would rather say that than be asked twice. |
| How many people can be in a room? | Okechukwu | Nothing in the program turns anybody away: we put a hundred and fifty members on one laptop and every message reached every one of them. The ceiling is the radio, not the code - Bluetooth lets one laptop talk to seven, and our own field notes record adapters that would not hold three. Then say what a room actually spends: a chat line to twelve people is under three kilobytes of air, while a five-megabyte document to those twelve is sixty megabytes out of one radio. So: a dozen people talking is easy, one big file is where you feel it. |
| What happens if the host leaves? | Okechukwu | The room stops, and everybody is told. Handing the room to another laptop is on the list, not in it yet. |
| Why not just use WhatsApp? | Haitao | All of them need the internet, and most of them need accounts. Everything on this table is within five metres of a laptop. That is the gap. |
| Does it work on phones? | Victory | Not yet. Windows today, Android later. |
| Did you write the networking yourself? | Victory | The message format is ours. The radio underneath is the ordinary Bluetooth that ships with the machine. |
| How did you test something that needs two laptops? | Julia | We made a stand-in radio, so 850 automatic checks test everything except the radio itself. The radio gets two laptops and a printed checklist, signed by someone who did not write the code. |
| Why three laptops? Two would be simpler. | Julia | Because a room with several people in it is the thing we built; two laptops only prove a pair. Three also lets you watch somebody leave while the rest keep talking, which is the hardest part to believe. |
| Will one laptop's radio really carry three machines? | Victory | Two links into the host, which is inside Bluetooth's own limit of seven - though not inside every adapter's limit, and ours is not seven. That is exactly why the run is rehearsed twice on these three machines, and why what we do if a card refuses is written down beforehand. |
| What was hardest? | Julia | That the risky part was not the code, it was the assumptions. Two machines disagree politely until you put them in the same room. |
| What does it store? | Julia | Room names. The conversation itself is never written to disk. |
| How long did it take, and who did what? | Haitao | Nine weeks, four of us, one part each with a backup on someone else's part. It is on the last slide. |

If a question lands on somebody who does not own that part, say so and hand it over - "that was Victory's, ask
her" is a better answer than a guess, and it shows the group actually divided the work rather than pretending
to afterwards.

---

## If you are running long

Cut in this order, and nobody will notice:

1. Slide 3's third story (the loading bay) - two examples make the point as well as three.
2. The last bullet on slide 5's four rules.
3. Slide 6's smaller decisions - name one and let the slide carry the rest. Keep the pretend radio either way: it is the answer to the question being asked.
4. The limits list down to two items.

Never cut: the demo, the lesson, and the last line of either.

## If you are running short

Do not fill it with talk. Ask the room: "what would you send in a room like that?" - the answers usually take a
minute, cost nothing, and make the demo land better when you get back to it.
