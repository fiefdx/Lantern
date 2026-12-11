# The Lantern project presentation

`Lantern-project-presentation.pptx` — 11 slides to stand up and give, plus 2 appendix slides that stay closed
unless somebody asks. Ten minutes, 16:9, speaker notes on every slide, built in the program's own palette so
the screenshots of the real windows look like part of the same object.

`presentation-script.md` is the other half: what is said, by whom, against a clock — with the setup checklist,
the demo click by click, the fallback if the wireless is bad, the questions the class will ask and who answers
each one, and what to cut first if the room is running long.

Everything here is generated. Nothing was hand-dragged, so a change is a word edited in one file and a run.

```
presentation/
  Lantern-project-presentation.pptx    the deck
  presentation-script.md               the ten minutes, spoken
  course-guidelines.txt                the assignment text, copied in so the rules travel with what they govern
  build_deck.py                        every slide: copy, layout, palette, notes
  make_assets.py                       crops the screenshots into the details used on the slides
  render_from_pdf.py                    asks LibreOffice to lay the deck out, then shows what it decided
  render_preview.py                    a rough drawing of the same slides, for a machine with no office suite
  check_deck.py                        geometry sense-check: what leaves a slide, what overflows its box
  assets/                              the screenshots, the crops, and the generated photo used inside them
  preview/                             sheet-1..3.png, six slides per sheet, to see the deck at a glance
  render/                              the same deck as a PDF, which is what to print for rehearsal
```

The old sales deck, `Lantern-v2.0.0-pitch.pptx`, is superseded by this one: a pitch asked for a pilot and a
price, and the room is a class instead. It is still in the folder because it was open in Impress while this was
being built and would not delete politely. Delete it when nothing has it open.

## Rebuilding it

```
python presentation/make_assets.py        # only if the screenshots changed
python presentation/build_deck.py         # the deck itself
python presentation/render_from_pdf.py    # preview/sheet-1.png ... and render/*.pdf, laid out for real
python presentation/check_deck.py         # bounds and overflow warnings
```

Needs `python-pptx`, `Pillow`, and for the real preview a LibreOffice on this machine (`PyMuPDF` turns its PDF
into pictures). `render_preview.py` is the fallback where there is none: it draws the slides itself, and it is
good enough to catch a shape that leaves the slide - three of those were real - but it guesses at font metrics
and paints a whole paragraph in the colour of its first run, so it lies about the details.

LibreOffice needs a profile of its own when another document of its is already open, which the script handles;
without it, the conversion quietly does nothing at all.

## The rules this deck is written against

The course guidelines are kept beside the deck as `course-guidelines.txt` (Michael Dorsey's posting, copied
here so the rules travel with the thing they govern), and the deck is built to them rather than to taste:

| the guidelines ask for | where it is |
| --- | --- |
| about ten minutes | eleven slides at 25–70 seconds each, and a demo of 3:00 on three laptops |
| what the project is | slides 2 and 3 |
| how it works | slide 4, in ordinary words and one picture |
| how the team went about designing it | slides 5 and 6 - the weekly demo plan, owners and backups, and the pretend radio |
| demonstrate the most important features | slide 7 and the live demo |
| the most important lesson, and what to do differently or the same | slide 9, told as a story rather than a moral |
| every member takes part | four speaking parts and a driver, in the script; the last slide says who owned what |
| no code, the audience is not technical | no code anywhere, and no jargon either: "pretend radio", not loopback transport |
| wow them with the best features | the demo's walk-away, and slide 8 |

## The deck was edited by hand once, and what that means

After the deck was first generated it was opened in the office suite and adjusted by hand: the caption pill came
off the title slide, "two laptops" became "three laptops" throughout the demonstration, the fallback sentence
came off the demo slide, and two footlines came off the appendix slides.

Two things followed, and both are rules rather than one-off chores:

* **`build_deck.py` is brought back in line in the same commit as the hand edit.** The generator and the file
  have to describe the same deck, or the next person who runs the generator quietly deletes somebody's work.
* **The deck is not regenerated after a hand edit.** Regenerating rewrites every shape, and the office suite
  leaves formatting behind that the generator does not know about - spacing, anchors, what got grouped. The
  presenter notes that had gone stale were therefore edited *inside* the .pptx with `python-pptx`, notes only,
  and the file was re-opened afterwards to prove it survived. So: change the words in the generator and
  regenerate, or change the deck and update the generator - never let the two drift, and never regenerate over
  somebody's hand without saying so.

The one thing carried over unchanged is a comma nobody asked for: slide 6 reads "so, a message could carry".
It is in the deck and in the generator, and it is wrong in both. Say the word and both get fixed.

## Where the screenshots come from

They are the real windows, not mock-ups. A test-only probe filled the windows with a field-team scene and
captured each window with Win32 `PrintWindow` (flag 2), which renders a window by itself: nothing that happened
to be overlapping it got into the picture. The probe was thrown away afterwards; the PNGs in `assets/` are what
it produced and are the input from then on.

The start window was photographed twice. The first picture said "over loopback, on this machine alone" in its
status bar, which was true of the picture and untrue of the program - exactly the kind of thing that should not
be projected at a class. It was re-taken over the real radio transport, and says "over Bluetooth" now.

The photograph inside the picture message is generated (`assets/scene_ridge.png`), because a picture message
needs a picture and it should not be somebody's private one.

## Numbers quoted in the deck

Read off this repository: 850 automated tests, 0 compiler warnings, 149 commits, 512 MB largest file, 5 MB
largest picture, 500 characters in a message (a face emoji counts as one). If they change, change them in
`build_deck.py` - each appears once.
