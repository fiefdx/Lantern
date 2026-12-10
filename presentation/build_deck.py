"""Build the Lantern project presentation.

Run:  python presentation/build_deck.py
Out:  presentation/Lantern-project-presentation.pptx

Written against the course guidelines in requirements/Project presentations guidelines.txt:

  * about ten minutes;
  * what the project is, how it works, and how the team went about designing it;
  * a demonstration of the most important features;
  * the most important lesson learned - what the group would do differently, and what it would do the same;
  * every group member takes part;
  * the audience is not technical, so no code appears anywhere;
  * and "wow" them with the best features.

The deck is built in the product's own palette (src/Lantern/UI/Palette.cs) around screenshots taken from the
running program, so the pictures and the slides look like the same object.

The script that goes with it - what to say, in whose voice, against what clock - is
presentation/presentation-script.md.
"""

import os

from pptx import Presentation
from pptx.dml.color import RGBColor
from pptx.enum.shapes import MSO_SHAPE
from pptx.enum.text import PP_ALIGN, MSO_ANCHOR
from pptx.util import Inches, Pt

HERE = os.path.dirname(os.path.abspath(__file__))
A = os.path.join(HERE, "assets")

# ---------------------------------------------------------------- the palette, from the product
MIDNIGHT = RGBColor(0x0E, 0x1A, 0x2B)
HARBOR = RGBColor(0x22, 0x38, 0x5A)
AMBER = RGBColor(0xF4, 0xA6, 0x2A)
EMBER = RGBColor(0x8F, 0x52, 0x00)
WASH = RGBColor(0xFD, 0xF1, 0xDC)
BLUE = RGBColor(0x1F, 0x5E, 0xD6)
GRAPHITE = RGBColor(0x4A, 0x55, 0x68)
MIST = RGBColor(0xDD, 0xE3, 0xEA)
PAPER = RGBColor(0xF6, 0xF7, 0xF9)
WHITE = RGBColor(0xFF, 0xFF, 0xFF)
HAZE = RGBColor(0x92, 0x99, 0xA5)

HEAD = "Segoe UI Semibold"
BODY = "Segoe UI"

TEAM = "Haitao Yang   \u00b7   Okechukwu Ebogu   \u00b7   Julia Ferreira Moraes Welerson   \u00b7   Victory Oleru"

W, H = Inches(13.333), Inches(7.5)

prs = Presentation()
prs.slide_width = W
prs.slide_height = H
BLANK = prs.slide_layouts[6]


# ---------------------------------------------------------------- helpers
def slide(background=PAPER):
    s = prs.slides.add_slide(BLANK)

    sheet = s.shapes.add_shape(MSO_SHAPE.RECTANGLE, 0, 0, W, H)
    sheet.fill.solid()
    sheet.fill.fore_color.rgb = background
    sheet.line.fill.background()
    sheet.shadow.inherit = False

    return s


def text(s, x, y, w, h, body, size=16, color=GRAPHITE, bold=False, font=BODY, align=PP_ALIGN.LEFT,
         space_after=6, line=1.15, anchor=MSO_ANCHOR.TOP):
    box = s.shapes.add_textbox(Inches(x), Inches(y), Inches(w), Inches(h))
    tf = box.text_frame
    tf.word_wrap = True
    tf.vertical_anchor = anchor
    tf.margin_left = tf.margin_right = 0
    tf.margin_top = tf.margin_bottom = 0

    if isinstance(body, str):
        body = [body]

    for i, paragraph in enumerate(body):
        p = tf.paragraphs[0] if i == 0 else tf.add_paragraph()
        p.alignment = align
        p.space_after = Pt(space_after)
        p.line_spacing = line

        run = p.add_run()
        run.text = paragraph
        run.font.size = Pt(size)
        run.font.color.rgb = color
        run.font.bold = bold
        run.font.name = font

    return box


def bullets(s, x, y, w, items, size=16, gap=10, color=GRAPHITE, tick=AMBER):
    """A list where the words before "|" carry the point and the rest explain it."""
    box = s.shapes.add_textbox(Inches(x), Inches(y), Inches(w), Inches(0.4))
    tf = box.text_frame
    tf.word_wrap = True
    tf.margin_left = tf.margin_right = 0
    tf.margin_top = tf.margin_bottom = 0

    for i, item in enumerate(items):
        p = tf.paragraphs[0] if i == 0 else tf.add_paragraph()
        p.space_after = Pt(gap)
        p.line_spacing = 1.2

        mark = p.add_run()
        mark.text = "\u2014  "
        mark.font.size = Pt(size)
        mark.font.color.rgb = tick
        mark.font.bold = True
        mark.font.name = BODY

        lead, _, rest = item.partition("|")

        run = p.add_run()
        run.text = lead.strip()
        run.font.size = Pt(size)
        run.font.color.rgb = MIDNIGHT
        run.font.bold = True
        run.font.name = BODY

        if rest:
            tail = p.add_run()
            tail.text = "  " + rest.strip()
            tail.font.size = Pt(size)
            tail.font.color.rgb = color
            tail.font.name = BODY

    return box


def headline(s, words, kicker=None, y=0.5, size=31, width=11.9, ink=MIDNIGHT, lines=1):
    if kicker:
        text(s, 0.72, y, width, 0.3, kicker.upper(), size=11.5, color=EMBER, bold=True, font=HEAD, space_after=0)
        y += 0.36

    text(s, 0.72, y, width, 1.0, words, size=size, color=ink, bold=True, font=HEAD, space_after=0, line=1.05)

    rule = s.shapes.add_shape(MSO_SHAPE.RECTANGLE, Inches(0.72), Inches(y + 0.52 * lines + 0.14), Inches(1.0), Inches(0.055))
    rule.fill.solid()
    rule.fill.fore_color.rgb = AMBER
    rule.line.fill.background()
    rule.shadow.inherit = False


def card(s, x, y, w, h, fill=WHITE, line=MIST, radius=0.06):
    shape = s.shapes.add_shape(MSO_SHAPE.ROUNDED_RECTANGLE, Inches(x), Inches(y), Inches(w), Inches(h))
    shape.adjustments[0] = radius
    shape.fill.solid()
    shape.fill.fore_color.rgb = fill
    shape.line.color.rgb = line
    shape.line.width = Pt(0.75)
    shape.shadow.inherit = False

    return shape


def chip(s, x, y, w, label, fill=WASH, ink=EMBER, size=11.5, h=0.34):
    shape = card(s, x, y, w, h, fill=fill, line=fill, radius=0.5)

    tf = shape.text_frame
    tf.word_wrap = False
    tf.margin_left = Inches(0.08)
    tf.margin_right = Inches(0.08)
    tf.margin_top = 0
    tf.margin_bottom = 0
    p = tf.paragraphs[0]
    p.alignment = PP_ALIGN.CENTER
    run = p.add_run()
    run.text = label
    run.font.size = Pt(size)
    run.font.bold = True
    run.font.color.rgb = ink
    run.font.name = HEAD

    return shape


def picture(s, name, x, y, w=None, h=None):
    path = os.path.join(A, name)

    if w is not None:
        return s.shapes.add_picture(path, Inches(x), Inches(y), width=Inches(w))

    return s.shapes.add_picture(path, Inches(x), Inches(y), height=Inches(h))


def footer(s, n):
    text(s, 0.72, 6.98, 6.0, 0.3, "Lantern  \u00b7  project presentation", size=9.5, color=HAZE, font=BODY, space_after=0)
    text(s, 11.1, 6.98, 1.5, 0.3, "%02d" % n, size=9.5, color=HAZE, font=BODY, align=PP_ALIGN.RIGHT, space_after=0)


def notes(s, words):
    s.notes_slide.notes_text_frame.text = words


def table(s, x, y, w, rows, widths, size=12.5, row_h=0.42):
    shape = s.shapes.add_table(len(rows), len(rows[0]), Inches(x), Inches(y), Inches(w), Inches(row_h * len(rows)))
    grid = shape.table

    for column, share in enumerate(widths):
        grid.columns[column].width = Inches(share)

    for r, row in enumerate(rows):
        grid.rows[r].height = Inches(row_h if r else row_h + 0.06)

        for c, cell_text in enumerate(row):
            box = grid.cell(r, c)
            box.margin_left = Inches(0.09)
            box.margin_right = Inches(0.06)
            box.margin_top = Inches(0.03)
            box.margin_bottom = Inches(0.03)
            box.vertical_anchor = MSO_ANCHOR.MIDDLE

            words, ink, bold, fill = cell_text if isinstance(cell_text, tuple) else (cell_text, GRAPHITE, False, None)

            box.fill.solid()
            box.fill.fore_color.rgb = fill or (MIDNIGHT if r == 0 else (WHITE if r % 2 else PAPER))

            p = box.text_frame.paragraphs[0]
            p.alignment = PP_ALIGN.LEFT if c == 0 else PP_ALIGN.CENTER
            run = p.add_run()
            run.text = words
            run.font.size = Pt(size if r else size - 0.5)
            run.font.bold = bold or r == 0
            run.font.name = HEAD if (r == 0 or c == 0) else BODY
            run.font.color.rgb = ink if r else WHITE

    return shape


# ================================================================ 1 · title
s = slide(MIDNIGHT)

bar = s.shapes.add_shape(MSO_SHAPE.RECTANGLE, 0, 0, Inches(0.16), H)
bar.fill.solid()
bar.fill.fore_color.rgb = AMBER
bar.line.fill.background()
bar.shadow.inherit = False

chip(s, 0.85, 1.15, 4.4, "PROJECT PRESENTATION  \u00b7  TEN MINUTES  \u00b7  TWO LAPTOPS", fill=HARBOR, ink=MIST)
text(s, 0.85, 1.95, 11.4, 1.7, "Group chat for the room\nyou are actually in.", size=50, color=WHITE, bold=True, font=HEAD, line=1.02)
text(s, 0.85, 3.95, 11.0, 0.6, "Lantern  \u00b7  no Wi-Fi, no accounts, no cloud \u2014 just the laptops in the room and the radios in them.",
     size=18, color=MIST)
text(s, 0.85, 5.1, 11.4, 0.4, TEAM, size=15, color=HAZE, bold=True, font=HEAD)
text(s, 0.85, 6.3, 11.4, 0.4, "Nothing on these two machines touches the internet. That is the whole point.",
     size=13.5, color=AMBER, bold=True, font=HEAD)

footer(s, 1)
notes(s, "Forty seconds. Say the sentence on the slide, then the promise, then hand to the demo driver so the two "
         "laptops are visibly on the table and switched on before you start talking about anything else. "
         "Do not explain Bluetooth yet - the question 'wait, how does it talk?' is one you want them to ask.")

# ================================================================ 2 · what the project is
s = slide()
headline(s, "A room full of people, one conversation,\nand no network needed.", kicker="what the project is", size=30, lines=2)

bullets(s, 0.72, 2.5, 6.5, [
    "Rooms | the host opens them, renames them, closes them; everyone else picks one and talks",
    "Messages that read the way you say them | bold, sizes, colours and emoji, sent as part of the message",
    "Pictures and files | a photo sits in the conversation; a big file crosses the room with progress you can read aloud",
    "Nobody signs up | a nickname is the whole registration. No accounts, no server, no cloud",
], size=16, gap=15)

picture(s, "shot_start_card.png", 7.7, 2.45, w=4.9)
text(s, 7.7, 6.75, 4.9, 0.3, "The first window. Press Start, or Scan and join.", size=12, color=HAZE)

footer(s, 2)
notes(s, "Fifty seconds. Four things, one breath each. Point at the picture while saying the fourth bullet, because "
         "that is where a classmate's mind goes: 'who is the admin, what is the password' - there is none. Say the "
         "word Bluetooth once here and move on.")

# ================================================================ 3 · why it exists
s = slide()
headline(s, "The room is full.\nThe conversation is nowhere.", kicker="why we built it", size=30, lines=2)

scenes = [
    ("10:42", "The Wi-Fi dies mid-exercise.", "Twenty-four students, four groups, and instructions that live on a website."),
    ("07:15", "No signal at the trailhead.", "Six people, a briefing that changed overnight, and a leader repeating it to whoever is close enough."),
    ("14:05", "The network does not reach the loading bay.", "Three shifts, one form, a supervisor walking back to a desk to say what changed."),
]

x = 0.72
for clock, title, body in scenes:
    card(s, x, 2.4, 3.75, 2.5)
    text(s, x + 0.3, 2.68, 3.15, 0.3, clock, size=12, color=EMBER, bold=True, font=HEAD)
    text(s, x + 0.3, 3.06, 3.15, 0.75, title, size=17, color=MIDNIGHT, bold=True, font=HEAD, line=1.1)
    text(s, x + 0.3, 3.92, 3.15, 0.95, body, size=13, color=GRAPHITE, line=1.25)
    x += 3.97

text(s, 0.72, 5.35, 11.9, 0.5,
     "Every one of these groups is standing within five metres of a laptop.",
     size=19, color=MIDNIGHT, bold=True, font=HEAD)
text(s, 0.72, 5.92, 11.9, 0.6,
     "They are not short of hardware. They are short of a way to talk that does not depend on something far away.",
     size=14.5, color=GRAPHITE)

footer(s, 3)
notes(s, "Forty seconds, and let the last line land before moving. Ask a show-of-hands question - 'who has had a "
         "class or a trip die because the network did?' - and stop talking while hands go up. This is the slide "
         "that makes the rest of the ten minutes matter.")

# ================================================================ 4 · how it works
s = slide()
headline(s, "One laptop becomes the room.\nThe others join it.", kicker="how it works", size=30, lines=2)

steps = [
    ("1", "One person presses Start.", "That laptop holds the list of rooms and passes everything on to everybody else."),
    ("2", "Everyone else presses Scan.", "The room appears on their screen. They click it. No password, no invitation, no code to read out."),
    ("3", "The radios do the rest.", "Messages, photos and files go laptop to laptop over Bluetooth - the chip that is already in every machine."),
]

y = 2.4
for n, title, body in steps:
    card(s, 0.72, y, 6.25, 1.02)
    text(s, 0.98, y + 0.28, 0.4, 0.4, n, size=17, color=AMBER, bold=True, font=HEAD, space_after=0)
    text(s, 1.5, y + 0.16, 5.3, 0.4, title, size=15.5, color=MIDNIGHT, bold=True, font=HEAD, space_after=0)
    text(s, 1.5, y + 0.55, 5.3, 0.45, body, size=12.5, color=GRAPHITE, space_after=0, line=1.2)
    y += 1.12

card(s, 7.35, 2.4, 5.25, 3.5, fill=MIDNIGHT, line=MIDNIGHT)
text(s, 7.7, 2.68, 4.6, 0.35, "ONE HOST, EVERYONE NEARBY", size=11.5, color=AMBER, bold=True, font=HEAD)
card(s, 7.7, 3.15, 4.55, 0.6, fill=HARBOR, line=HARBOR)
text(s, 7.9, 3.28, 4.2, 0.35, "Laptop A  \u2014  runs the room", size=13, color=WHITE, bold=True, font=HEAD, space_after=0)
for i, name in enumerate(["Laptop B", "Laptop C", "Laptop D"]):
    card(s, 7.7, 3.95 + i * 0.62, 4.55, 0.5, fill=WHITE, line=MIST)
    text(s, 7.9, 4.06 + i * 0.62, 4.2, 0.32, "%s  \u2014  scans, joins, talks" % name, size=12, color=GRAPHITE, space_after=0)

card(s, 7.35, 6.05, 5.25, 0.82, fill=WASH, line=WASH)
text(s, 7.65, 6.2, 4.7, 0.6,
     "There is no server anywhere else. Nothing is stored in a cloud. The only place your words go is the other laptops in the room.",
     size=12, color=EMBER, line=1.25, space_after=0)

footer(s, 4)
notes(s, "Sixty seconds, and no jargon - the audience is not technical. Say 'the chip that is already in every "
         "machine' rather than naming the radio standard. If somebody asks how it avoids two machines both "
         "shouting, the answer is on the appendix slide, not here: one laptop is in charge and the others only "
         "speak to it.")

# ================================================================ 5 · how we designed it: the plan
s = slide()
headline(s, "We planned a demo every week,\nand never planned a week without one.", kicker="how we designed it", size=29, lines=2)

weeks = [
    ("Week 1", "A window that opens", "The shell, and the rules about what a message may contain"),
    ("Week 2", "Two windows chat", "The chat itself, over a pretend radio"),
    ("Week 3", "Rooms stay", "Rooms survive closing the app; the list updates live"),
    ("Week 4", "Real Bluetooth", "The pretend radio is swapped for a real one"),
    ("Week 5", "Photos, files, sound", "A picture inline, a file with progress, a beep when something lands"),
    ("Week 6", "Walk it, then ship it", "Every use case walked through end to end, version 1.0 tagged"),
]

x = 0.72
for week, title, body in weeks:
    card(s, x, 2.4, 1.92, 2.3)
    text(s, x + 0.18, 2.62, 1.6, 0.3, week.upper(), size=10.5, color=EMBER, bold=True, font=HEAD, space_after=0)
    text(s, x + 0.18, 2.98, 1.6, 0.6, title, size=13.5, color=MIDNIGHT, bold=True, font=HEAD, line=1.1, space_after=0)
    text(s, x + 0.18, 3.72, 1.6, 0.9, body, size=10.5, color=GRAPHITE, line=1.2, space_after=0)
    x += 2.02

items = [
    ("One owner, one backup", "every module had a person who drove it and a second who could finish it"),
    ("Done means tested by someone else", "the person who wrote it was never the person who signed it off"),
    ("No warnings allowed", "the build refuses to be untidy, so problems stay visible"),
    ("Every task leaves a note", "a page saying how the thing is used, written by whoever built it"),
]

x = 0.72
for title, body in items:
    card(s, x, 5.0, 2.9, 1.45)
    text(s, x + 0.22, 5.2, 2.5, 0.44, title, size=13, color=MIDNIGHT, bold=True, font=HEAD, space_after=0, line=1.1)
    text(s, x + 0.22, 5.7, 2.5, 0.6, body, size=11, color=GRAPHITE, line=1.2, space_after=0)
    x += 3.02

footer(s, 5)
notes(s, "Sixty seconds. The point is not the individual weeks; it is that the plan was made of things you could "
         "see working, so the group could never be three weeks into a mystery. Name who owned what if the class "
         "has not heard it yet - the owners are in the group contract, one driver and one backup per module.")

# ================================================================ 6 · the design decision that mattered
s = slide()
headline(s, "We built the whole program twice.\nThe second time, only the wires changed.", kicker="how we designed it \u2014 the decision that mattered", size=28, lines=2)

card(s, 0.72, 2.5, 11.9, 1.5, fill=WASH, line=WASH)
text(s, 1.05, 2.72, 11.2, 1.1,
     "The risky part was the radio, so we refused to build anything on top of it. Every part of the app that "
     "needs to send something was written against a simple agreement - 'send this, receive that' - and we built a "
     "pretend radio behind it. Two weeks later the chat was finished and tested, and no Bluetooth had been touched.",
     size=15, color=GRAPHITE, line=1.35)

choices = [
    ("One laptop in charge, not everyone talking to everyone",
     "a room with an owner is a room where everybody sees the same list"),
    ("We wrote our own message format",
     "so a message could carry bold text, a picture or half a file, and be checked on arrival"),
    ("A big file goes over in small pieces",
     "and the sender waits when the receiver is full, so nothing is dropped and progress can be shown"),
    ("The look of the window was designed before it was built",
     "paper first, then the real thing, measured pixel by pixel against the drawing"),
]

y = 4.35
for title, body in choices:
    text(s, 0.72, y, 6.0, 0.35, title, size=13.5, color=MIDNIGHT, bold=True, font=HEAD, space_after=0)
    text(s, 6.95, y + 0.02, 5.65, 0.4, body, size=13, color=GRAPHITE, space_after=0)
    y += 0.55

footer(s, 6)
notes(s, "Sixty seconds. This is the slide the guidelines ask for - how the team went about designing - and the "
         "pretend radio is the answer. Say what it bought in plain words: the scary part arrived last, into a "
         "program that already worked, so the bugs that were left had nowhere to hide.")

# ================================================================ 7 · the demo
s = slide()
headline(s, "Now watch it.", kicker="the demonstration \u2014 about three minutes", size=34)

steps = [
    ("Two laptops", "Laptop A starts the room. Laptop B scans, sees it, joins. Nothing installed, nothing configured."),
    ("Say it loudly", "A message in large bold text - and the same message arrives reading exactly the same."),
    ("Hand something over", "A photo from B, then a multi-megabyte document from A, with progress in plain words."),
    ("Walk away", "Carry B out of range. The room says so in a second. Walk back and rejoin."),
]

y = 2.1
for n, (title, body) in enumerate(steps, start=1):
    card(s, 0.72, y, 5.75, 0.9)
    text(s, 0.96, y + 0.25, 0.4, 0.4, str(n), size=16, color=AMBER, bold=True, font=HEAD, space_after=0)
    text(s, 1.42, y + 0.13, 4.9, 0.4, title, size=14.5, color=MIDNIGHT, bold=True, font=HEAD, space_after=0)
    text(s, 1.42, y + 0.49, 4.9, 0.45, body, size=11.5, color=GRAPHITE, space_after=0, line=1.2)
    y += 0.99

picture(s, "shot_chat_card.png", 6.85, 2.1, w=5.78)
text(s, 6.85, 6.32, 5.78, 0.35, "What the room looks like on the other laptop.", size=11, color=HAZE)

text(s, 0.72, 6.12, 5.75, 0.85,
     "If the wireless fights us, both halves run on one laptop over the same stand-in radio the tests use: "
     "identical windows, no signal involved. Both machines are paired before we stand up.",
     size=11.5, color=GRAPHITE, line=1.25)

footer(s, 7)
notes(s, "Three minutes, and the demo is the middle of the presentation, not an afterthought. The driver says "
         "nothing while clicking; the speaker narrates one sentence per step and then stops to let the screen "
         "prove it. Step four is the moment people remember - do it slowly, and read the line the window says "
         "out loud. Full words and timings are in presentation-script.md.")

# ================================================================ 8 · the best features
s = slide()
headline(s, "The parts we are most proud of", kicker="what we would show a friend first", size=31)

picture(s, "crop_format_card.png", 0.72, 2.1, w=5.6)
text(s, 0.72, 5.3, 5.6, 0.4, "A message that carries its own urgency", size=15.5, color=MIDNIGHT, bold=True, font=HEAD)
text(s, 0.72, 5.78, 5.6, 0.75,
     "Bold, sizes, colours and emoji are not a picture of text. They travel inside the message, so every laptop in "
     "the room shows what the sender meant.", size=12.5, color=GRAPHITE, line=1.25)

picture(s, "crop_share_card.png", 7.02, 2.1, w=5.6)
text(s, 7.02, 5.3, 5.6, 0.4, "A file that behaves like something you hand over", size=15.5, color=MIDNIGHT, bold=True, font=HEAD)
text(s, 7.02, 5.78, 5.6, 0.75,
     "It arrives as a card with a save button, and the transfer says how far it has got: 34%, one point seven of "
     "five megabytes.", size=12.5, color=GRAPHITE, line=1.25)

footer(s, 8)
notes(s, "Fifty seconds, two things only. Both are on screen, so do not read the captions aloud - explain the "
         "decision behind each. The first: emphasis is part of the message, which is why the two windows agree. "
         "The second: a file is an event in the conversation, with a beginning, a progress line and a save button, "
         "which is why you can trust it in the middle of a job.")

# ================================================================ 9 · the lesson
s = slide()
headline(s, "Make the part you can test,\nthen plug the hard part in.", kicker="the most important thing we learned", size=29, lines=2)

text(s, 0.72, 2.45, 6.1, 2.6,
     "The radio was the part we could not control: pairing that behaves differently on every machine, a signal "
     "that changes when somebody walks off, a partner device that is switched off in the lab.\n\nSo we did not "
     "build on it. We built a stand-in we did control, and put the whole program on top of that. By the time real "
     "Bluetooth arrived, every bug that was left had to be about the radio.\n\nThat one decision is the reason we "
     "had a working demo instead of a hopeful one.",
     size=14.5, color=GRAPHITE, line=1.32, space_after=10)

card(s, 7.15, 2.45, 5.45, 1.85)
text(s, 7.45, 2.68, 4.9, 0.35, "WE WOULD DO AGAIN", size=11.5, color=EMBER, bold=True, font=HEAD)
text(s, 7.45, 3.12, 4.9, 1.1,
     "Write the test before the behaviour. Show something working every week. Keep tasks small enough to finish "
     "in a sitting. Let someone else be the one who says it works.",
     size=13, color=GRAPHITE, line=1.3)

card(s, 7.15, 4.45, 5.45, 1.85)
text(s, 7.45, 4.68, 4.9, 0.35, "WE WOULD DO EARLIER", size=11.5, color=EMBER, bold=True, font=HEAD)
text(s, 7.45, 5.12, 4.9, 1.1,
     "Two real laptops on a real table in week one, not week five: assumptions survived far too long. And one "
     "written page, agreed first, about exactly what goes over the air.",
     size=13, color=GRAPHITE, line=1.3)

text(s, 0.72, 6.4, 11.9, 0.4,
     "If we started over, we would keep the plan and change the order: the risky thing goes last, on purpose.",
     size=15.5, color=MIDNIGHT, bold=True, font=HEAD)

footer(s, 9)
notes(s, "Seventy seconds - this is the slide the guidelines specifically ask for, so do not rush it. Tell it as a "
         "story, not a moral. Two concrete details are worth having ready: which assumptions survived into week "
         "five, and what the two windows disagreed about before the written page existed. Finish on the last line "
         "and pause.")

# ================================================================ 10 · limits and what comes next
s = slide()
headline(s, "What it is not, and what happens next", kicker="being straight about it", size=31)

card(s, 0.72, 2.25, 5.85, 4.0)
text(s, 1.02, 2.5, 5.2, 0.35, "IT IS NOT", size=11.5, color=EMBER, bold=True, font=HEAD)
bullets(s, 1.02, 2.98, 5.2, [
    "Wide area | about ten metres. It is a room, not a network you can lean on from home",
    "Independent of the host | if that laptop sleeps or walks off, the room stops until somebody starts it again",
    "Fast | a photo is seconds, a very large film is minutes, so send the message rather than the movie",
    "For a crowd | we measured a hundred and fifty members on one laptop; the radio allows seven, and some adapters three",
    "Encrypted by us yet | the door today is the pairing Windows does. A locked channel of our own is first on the list",
], size=12, gap=8)

card(s, 6.75, 2.25, 5.85, 4.0)
text(s, 7.05, 2.5, 5.2, 0.35, "NEXT", size=11.5, color=EMBER, bold=True, font=HEAD)
bullets(s, 7.05, 2.98, 5.2, [
    "A locked channel | words travel unreadable between the laptops in the room",
    "Coming back | a laptop that wandered out of range gets what it missed",
    "Find it again | search the conversation you are standing in",
    "Other devices | a phone version, and a host that runs from a USB stick on a machine you may not install on",
], size=12, gap=8)

text(s, 0.72, 6.4, 11.9, 0.4,
     "We would rather you heard the limits from us than found them on a hillside.",
     size=15.5, color=MIDNIGHT, bold=True, font=HEAD)

footer(s, 10)
notes(s, "Fifty seconds, brisk and unapologetic. Naming the range, the host dependency and the missing encryption "
         "is not weakness in front of assessors - it is evidence that the group knows what it built. Put the "
         "encryption limit and the roadmap on the same breath: it is the first thing we are doing.\n\n"
         "The capacity line is measured, not guessed, and it is worth saying slowly: nothing in the program turns "
         "anybody away - we had a hundred and fifty members on one laptop and every message reached every one of "
         "them. Bluetooth itself allows one laptop to talk to seven, and our own field notes record adapters that "
         "would not hold three. Chat is cheap - a line to a room of twelve is under three kilobytes of air. Files "
         "are what a room actually spends: a five-megabyte document to twelve people is sixty megabytes coming out "
         "of one radio.")

# ================================================================ 11 · thank you
s = slide(MIDNIGHT)

bar = s.shapes.add_shape(MSO_SHAPE.RECTANGLE, 0, 0, Inches(0.16), H)
bar.fill.solid()
bar.fill.fore_color.rgb = AMBER
bar.line.fill.background()
bar.shadow.inherit = False

text(s, 0.85, 1.9, 11.0, 1.2, "Lantern. The room talks.", size=46, color=WHITE, bold=True, font=HEAD)
text(s, 0.85, 3.15, 11.4, 0.5, "It is on the table. Come and join a room and try to break it.", size=18, color=MIST)

rows = [
    ("Haitao Yang", "the windows: what you see, and how it behaves"),
    ("Okechukwu Ebogu", "the chat itself: messages, rooms, people and their rules"),
    ("Julia Ferreira Moraes Welerson", "what the app remembers: rooms on disk, release checks"),
    ("Victory Oleru", "the wireless: how things cross the room, files included"),
]

y = 4.2
for name, what in rows:
    text(s, 0.85, y, 4.2, 0.35, name, size=14.5, color=WHITE, bold=True, font=HEAD, space_after=0)
    text(s, 5.15, y + 0.02, 7.2, 0.35, what, size=13.5, color=HAZE, space_after=0)
    y += 0.5

text(s, 0.85, 6.5, 11.0, 0.4, "Thank you. Questions?", size=16, color=AMBER, bold=True, font=HEAD)

footer(s, 11)
notes(s, "Twenty seconds. Say thank you, then go and stand by the laptops - the best ending for this project is a "
         "classmate joining a room and sending something. If a question needs detail you cannot answer on your feet, "
         "say who owns that part rather than guessing: the four lines on this slide are also the answer to 'who "
         "did what'.")

# ================================================================ 12 · appendix: under the hood, in plain words
s = slide()
headline(s, "Appendix \u2014 under the hood, in plain words", kicker="for questions, not for presenting", size=28)

rows = [
    [("", MIDNIGHT, True, None), ("What we decided", GRAPHITE, False, None), ("What it buys", GRAPHITE, False, None)],
    ["Who is in charge", "one laptop runs the room; the others only talk to it", "everybody sees the same rooms and the same list of people, all the time"],
    ["What goes over the air", "a short message format we wrote ourselves, checked on arrival", "a message can carry bold text, a picture, or a piece of a large file"],
    ["Big files", "small pieces, and the sender waits when the receiver is full", "nothing is quietly lost, and progress can be shown as a percentage"],
    ["What is kept", "room names only; the conversation itself is never written to disk", "a lost laptop does not hand over what people said in it"],
    ["How it is tested", "everything runs against a stand-in radio, so the tests need no hardware", "850 checks run on any machine in seconds, with no lab setup"],
]

table(s, 0.72, 2.3, 11.9, rows, [2.3, 4.8, 4.8], size=12, row_h=0.66)

text(s, 0.72, 6.4, 11.9, 0.4,
     "No code on any slide: the audience is the class, not the marker.",
     size=13, color=HAZE)

footer(s, 12)
notes(s, "Only open this if somebody asks how it works. Every row answers a question in ordinary language; none of "
         "it needs a term of art. If the question is technical enough to want terminology, answer verbally - the "
         "slides stay for the class.")

# ================================================================ 13 · appendix: numbers
s = slide()
headline(s, "Appendix \u2014 the numbers we would stand behind", kicker="for questions, not for presenting", size=28)

figures = [
    ("850", "automatic checks, none of which need a radio"),
    ("0", "compiler warnings, enforced by the build"),
    ("149", "commits over nine weeks, in small pieces"),
    ("4", "people, each owning one part with a backup on another"),
    ("512 MB", "largest file the room will carry"),
    ("5 MB", "largest picture in a message"),
    ("500", "characters in a message - a face counts as one"),
    ("~20 s", "from opening the app to a message in another laptop"),
]

x, y = 0.72, 2.35
for i, (big, small) in enumerate(figures):
    card(s, x, y, 2.86, 1.6)
    text(s, x + 0.25, y + 0.25, 2.4, 0.5, big, size=23, color=EMBER, bold=True, font=HEAD, space_after=0)
    text(s, x + 0.25, y + 0.88, 2.4, 0.6, small, size=11.5, color=GRAPHITE, line=1.2, space_after=0)

    x += 3.02
    if i % 4 == 3:
        x = 0.72
        y += 1.78

text(s, 0.72, 6.35, 11.9, 0.45,
     "And the checks that only hardware can close are on paper: two-laptop field tests, walked through and signed "
     "by somebody who did not write the code.",
     size=13.5, color=GRAPHITE)

footer(s, 13)
notes(s, "Numbers for the questions at the back: how big, how many, how long. Be exact about which numbers come "
         "from the automated checks and which come from standing in a corridor with two laptops; if you do not "
         "know, say who owns that part.")

out = os.path.join(HERE, "Lantern-project-presentation.pptx")
prs.save(out)
print("wrote", out, "%d slides" % len(prs.slides._sldIdLst))
