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
2:30  05 How we designed it       JULIA         0:55
3:25  06 The decision that saved  OKECHUKWU     0:55
4:20  07 THE DEMO                 VICTORY talks, HAITAO drives   2:45
7:05  08 What we are proud of     HAITAO        0:45
7:50  09 The lesson we learned    JULIA         1:10
9:00  10 Limits and what's next   VICTORY       0:50
9:50  11 Thank you                VICTORY       0:20
10:10 end
```

The words themselves add up to about nine and a half minutes of talking; the rest is the show-of-hands, the
hand-overs, and the pauses a demo needs when you are waiting for a file to arrive. Rehearse with a timer once -
after that the numbers are only there to tell you which slide to shorten.

Two rules that matter more than the words:

* **Nobody talks while the demo is being clicked, except the narrator.** Two people explaining one click is
  how a demo looks like it is going wrong.
* **Practise the walk-away twice.** Carrying a laptop out of range is the moment people remember, and it is
  the one place where an awkward pause is visible to the whole room.

---

## Before you stand up

The night before, and again at the break:

- [ ] Laptop A plugs into the projector, and the projector shows **duplicate**, not extend. Confirm the slide
      window and the app window can both be seen.
- [ ] A second HDMI cable in the bag, and a copy of the deck on a USB stick.
- [ ] Both laptops at full charge, power cables packed, sleep disabled on both (closing a lid mid-demo ends the
      room - the host *is* the server).
- [ ] Bluetooth on both, and **already paired**. Pairing on stage is the single most common way this demo dies.
- [ ] Lantern open on both. Nickname typed on both. Neither connected yet - the joining is part of the show.
- [ ] On A: a document of about three megabytes on the desktop, named something a person would recognise.
- [ ] On B: two or three photos, one of them small.
- [ ] Sound on, volume audible from the back of the room: the notification beep is part of the demo.
- [ ] Phone on silent, notifications off on both laptops, mail client closed.
- [ ] One run of the whole thing end to end, out loud, timed. If it comes in over eleven minutes, cut the third
      story on slide 3 and the last bullet on slide 5 - never cut the demo.

The fallback, agreed and rehearsed, so nobody has to decide it on stage: if the wireless is being difficult,
Laptop B closes and the second half runs on **one laptop with two copies of the program**. Those two copies
talk to each other over the same stand-in radio the automated tests use. Same windows, same behaviour, no
signal involved. Say it plainly and carry on - the class will not know the difference, and pretending otherwise
would be a strange thing to do in front of an assessor.

---

## 01 · Title — Haitao, 0:25

> Lantern. Group chat for the room you are actually in.
>
> There are two laptops on this table. Neither one is connected to the internet, and neither one knows the
> building's Wi-Fi password. In about eight minutes they will be having a conversation, and one of them will
> have handed a document to the other.
>
> *[gesture at the two machines]* Haitao, Okechukwu, Julia and Victory. And this is Lantern.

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

## 06 · The decision that mattered — Okechukwu, 0:55

> One decision shaped everything else.
>
> The radio was the risky part. Pairing behaves differently on every machine, and the other laptop is usually
> switched off in the lab. So we refused to build anything on top of it.
>
> Everything that sends something was written against a simple agreement - *send this, receive that* - and
> behind it we built a **pretend radio**. Two weeks later the whole chat was finished and tested, and no
> Bluetooth had been touched. When the real one arrived, it slotted into a program that already worked.
>
> Two smaller choices behind it: one laptop in charge, so everybody sees the same list; and our own message
> format, so a message can carry bold text, a picture, or half a file.

---

## 07 · The demo — Victory talks, Haitao drives, 2:45

*Haitao drives from the slides' side. Both screens are visible on the projector: Laptop A full screen, Laptop
B either on the projector in a second view or held up. If only one screen can be shown, show A and hold B up
for steps two and four.*

**Step one — join up. About 40 seconds.**

> Laptop A starts the room.
>
> *[A: type a nickname, press Start server. Wait for the status to change.]*
>
> Watch the status line at the bottom - that is A saying it is now hosting.
>
> *[B: press Scan. Wait.]*
>
> B is looking now. It found the room without being told it existed.
>
> *[B: pick the room, join.]*
>
> And B is in. Nothing installed, nothing configured, no code typed by hand.

**Step two — say it loudly. About 35 seconds.**

> Now a message that means something. On A: bold, the biggest size, and I will type it out.
>
> *[A: type "MEET AT THE TRAILHEAD IN 10", apply bold and large, send.]*
>
> That is what a message looks like when it matters. And on B - *[turn B toward the room]* - the same message,
> reading exactly the same. The emphasis is not a screenshot. It travels inside the message.

**Step three — hand something over. About 50 seconds.**

> Talking is only half of it. B, send a photo.
>
> *[B: pick a picture, send.]*
>
> A picture sits in the conversation, and you can open it. Double-click - *[open it]* - there it is.
>
> Now the other way, something bigger. On A, this document - about three megabytes.
>
> *[A: send the file. Let the progress line appear.]*
>
> Read that line out with me: how far it has got, out of how much. It is going over in small pieces, and if B
> is the slightest bit behind, A waits. That is why nothing gets lost, and why you can tell what is happening.
>
> *[Let the notification sound be heard.]* And you heard that - B is telling the room something landed.

**Step four — walk away. About 35 seconds.**

> Last thing. I am going to take B for a walk.
>
> *[Walk out of range. Slowly. Wait for A to notice - about a second or two.]*
>
> A says so. Not "something is wrong", not a spinner: one person left the room.
>
> *[Walk back, rejoin.]* And back in, no fuss. That is what a room should do when a person leaves it.

**Step five — one line to close it. About 15 seconds.**

> Two laptops, no network, no accounts, about a minute from switched on to talking. That is the product.

*If anything fails:* say what failed in one flat sentence, sit Laptop B down, and run the same two steps on one
laptop. "The radio in this room is being difficult, so here they are side by side on one machine." Then carry
on as if nothing had happened, because nothing had.

---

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
3. Slide 6's three smaller choices - keep the pretend radio, it is the answer to the question being asked.
4. The limits list down to two items.

Never cut: the demo, the lesson, and the last line of either.

## If you are running short

Do not fill it with talk. Ask the room: "what would you send in a room like that?" - the answers usually take a
minute, cost nothing, and make the demo land better when you get back to it.
