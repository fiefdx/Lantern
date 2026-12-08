"""Build the Lantern v2.0.0 pitch deck.

Run:  python presentation/build_deck.py
Out:  presentation/Lantern-v2.0.0-pitch.pptx

The deck is built in the product's own palette (src/Lantern/UI/Palette.cs), on blank slides, so that the
screenshots - which are of the real windows, taken from the running program - look like they belong there.
"""

import os

from pptx import Presentation
from pptx.dml.color import RGBColor
from pptx.enum.shapes import MSO_SHAPE
from pptx.enum.text import PP_ALIGN, MSO_ANCHOR
from pptx.util import Emu, Inches, Pt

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


def rich(s, x, y, w, h, parts, size=16, line=1.2, space_after=6, align=PP_ALIGN.LEFT):
    """One text box whose paragraphs each hold runs: [(words, colour, bold, font), ...]."""
    box = s.shapes.add_textbox(Inches(x), Inches(y), Inches(w), Inches(h))
    tf = box.text_frame
    tf.word_wrap = True
    tf.margin_left = tf.margin_right = 0
    tf.margin_top = tf.margin_bottom = 0

    for i, paragraph in enumerate(parts):
        p = tf.paragraphs[0] if i == 0 else tf.add_paragraph()
        p.alignment = align
        p.line_spacing = line
        p.space_after = Pt(space_after)

        for words, colour, bold, font in paragraph:
            run = p.add_run()
            run.text = words
            run.font.size = Pt(size)
            run.font.color.rgb = colour
            run.font.bold = bold
            run.font.name = font

    return box


def headline(s, words, kicker=None, y=0.55, size=33, width=11.9, ink=MIDNIGHT, lines=1):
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


def bullets(s, x, y, w, items, size=16, gap=10, color=GRAPHITE, tick=AMBER):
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
        run.font.bold = bool(rest)
        run.font.name = BODY

        if rest:
            tail = p.add_run()
            tail.text = "  " + rest.strip()
            tail.font.size = Pt(size)
            tail.font.color.rgb = color
            tail.font.name = BODY

    return box


def picture(s, name, x, y, w=None, h=None):
    path = os.path.join(A, name)

    if w is not None:
        return s.shapes.add_picture(path, Inches(x), Inches(y), width=Inches(w))

    return s.shapes.add_picture(path, Inches(x), Inches(y), height=Inches(h))


def footer(s, n, dark=False):
    ink = HAZE if not dark else RGBColor(0x5A, 0x66, 0x7C)

    text(s, 0.72, 6.92, 5.0, 0.3, "Lantern  v2.0.0", size=9.5, color=ink, font=BODY, space_after=0)
    text(s, 11.1, 6.92, 1.5, 0.3, "%02d" % n, size=9.5, color=ink, font=BODY, align=PP_ALIGN.RIGHT, space_after=0)


def notes(s, words):
    s.notes_slide.notes_text_frame.text = words


def table(s, x, y, w, rows, widths, size=12.5, row_h=0.42):
    shape = s.shapes.add_table(len(rows), len(rows[0]), Inches(x), Inches(y), Inches(w), Inches(row_h * len(rows)))
    grid = shape.table

    for column, share in enumerate(widths):
        grid.columns[column].width = Inches(share)

    for r, row in enumerate(rows):
        grid.rows[r].height = Inches(row_h if r else row_h + 0.06)

        for c, cell in enumerate(row):
            box = grid.cell(r, c)
            box.margin_left = Inches(0.09)
            box.margin_right = Inches(0.06)
            box.margin_top = Inches(0.03)
            box.margin_bottom = Inches(0.03)
            box.vertical_anchor = MSO_ANCHOR.MIDDLE

            words, ink, bold, fill = cell if isinstance(cell, tuple) else (cell, GRAPHITE, False, None)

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


def yes(no):
    return ("\u2713" if no else "\u2014", BLUE if no else HAZE, no, None)


# ================================================================ 1 · title
s = slide(MIDNIGHT)

bar = s.shapes.add_shape(MSO_SHAPE.RECTANGLE, 0, 0, Inches(0.16), H)
bar.fill.solid()
bar.fill.fore_color.rgb = AMBER
bar.line.fill.background()
bar.shadow.inherit = False

chip(s, 0.85, 1.25, 3.5, "LANTERN  \u00b7  v2.0.0  \u00b7  WINDOWS 10 & 11", fill=HARBOR, ink=MIST)
text(s, 0.85, 2.05, 11.2, 1.6, "Group chat for the room\nyou are actually in.", size=52, color=WHITE, bold=True, font=HEAD, line=1.02)
text(s, 0.85, 4.05, 10.6, 0.9,
     "No Wi-Fi. No accounts. No cloud. Just the laptops in the room, and the radios in them.",
     size=21, color=MIST, font=BODY)
text(s, 0.85, 5.65, 11.0, 0.7,
     "Rooms, messages that read the way you say them, pictures and files \u2014 hand to hand, over Bluetooth.",
     size=14.5, color=HAZE, font=BODY)
text(s, 0.85, 6.85, 11.0, 0.35, "Demo runs on two laptops. Neither of them touches the internet.", size=12.5, color=AMBER, font=HEAD, bold=True)

notes(s, "Open by taking the network away. Ask: how many of you have lost a group's coordination to a dead "
         "network this month? Then make the promise in one breath: Lantern is group chat that works when "
         "everything else is showing a spinner - and we are about to run it on two laptops that are not "
         "connected to anything.")

# ================================================================ 2 · the moment it breaks
s = slide()
headline(s, "The room is full.\nThe conversation is nowhere.", kicker="the problem", size=32, lines=2)

scenes = [
    ("10:42", "The Wi-Fi dies mid-exercise.", "Twenty-four students, four groups, one whiteboard and a task nobody can finish because the instructions are online."),
    ("07:15", "No signal at the trailhead.", "Six people, one briefing that changed overnight, and a leader repeating it to whoever is close enough to hear."),
    ("14:05", "The network does not reach the loading bay.", "Three shifts, one form, and a supervisor walking back to a desk to tell people what changed."),
]

x = 0.72
for clock, title, body in scenes:
    card(s, x, 2.35, 3.75, 2.85)
    text(s, x + 0.3, 2.65, 3.15, 0.3, clock, size=12, color=EMBER, bold=True, font=HEAD)
    text(s, x + 0.3, 3.05, 3.15, 0.8, title, size=17.5, color=MIDNIGHT, bold=True, font=HEAD, line=1.1)
    text(s, x + 0.3, 4.0, 3.15, 1.1, body, size=13, color=GRAPHITE, line=1.25)
    x += 3.97

text(s, 0.72, 5.7, 11.9, 0.6,
     "Every one of these groups is standing within five metres of a laptop.",
     size=19, color=MIDNIGHT, bold=True, font=HEAD)
text(s, 0.72, 6.2, 11.9, 0.5,
     "They are not short of hardware. They are short of a way to talk that does not depend on something far away.",
     size=14, color=GRAPHITE)

notes(s, "Let each card sit for a moment and ask who has lived it. The point of the slide is the last line: "
         "nobody here lacks a device - they lack a path that is local. Everything else in this deck follows "
         "from taking that sentence seriously.")

# ================================================================ 3 · what people do instead
s = slide()
headline(s, "What people do instead \u2014 and what it costs", kicker="the workaround", size=32)

rows = [
    ("Pass one phone around", "one person reads the answer out loud, and the record belongs to whoever held it"),
    ("Shout it, then repeat it", "the stragglers miss it, so it gets said three times and written nowhere"),
    ("Tether a hotspot", "a phone battery is gone in forty minutes, and it still needs a carrier signal to be worth anything"),
    ("\u201cSend it to me later\u201d", "later is tomorrow. Later is never. The file is still on the camera"),
]

y = 2.45
for lead, cost in rows:
    card(s, 0.72, y, 11.9, 0.78)
    text(s, 1.02, y + 0.22, 3.6, 0.4, lead, size=15.5, color=MIDNIGHT, bold=True, font=HEAD, space_after=0)
    text(s, 4.9, y + 0.15, 7.35, 0.55, cost, size=13, color=GRAPHITE, space_after=0, line=1.2)
    y += 0.87

text(s, 0.72, 6.05, 11.9, 0.5,
     "The cost is not the message. It is the five minutes every time, and the record nobody has afterwards.",
     size=16.5, color=EMBER, bold=True, font=HEAD)

notes(s, "This slide is for nodding along to. Say each workaround in the flat voice of somebody who has done it. "
         "The line at the bottom is the one to leave in the room: the loss is time and a missing record, not "
         "just inconvenience.")

# ================================================================ 4 · the idea
s = slide()
headline(s, "You already own the network.", kicker="the idea", size=32)

text(s, 0.72, 2.3, 6.0, 1.1,
     "Every laptop in the room has a Bluetooth radio. Lantern makes one machine the room, and everybody else "
     "joins it \u2014 no router, no SIM, no sign-up, no app store, no administrator.",
     size=16, color=GRAPHITE, line=1.3)
text(s, 0.72, 3.4, 6.0, 0.6,
     "About twenty seconds from opening the app to a message in somebody else's window.",
     size=17, color=MIDNIGHT, bold=True, font=HEAD, line=1.25)

facts = [
    ("~10 m", "one room. The range is the whole footprint, which is the point"),
    ("13 frames", "a wire protocol we wrote ourselves, built for messages and files"),
    ("0", "accounts, servers, licences, or things to plug in"),
]

y = 4.2
for big, small in facts:
    card(s, 0.72, y, 6.0, 0.74)
    text(s, 1.0, y + 0.2, 1.5, 0.4, big, size=16.5, color=EMBER, bold=True, font=HEAD, space_after=0)
    text(s, 2.5, y + 0.24, 4.1, 0.4, small, size=12.5, color=GRAPHITE, space_after=0)
    y += 0.84

# the picture of it: one host, three clients
box = card(s, 7.15, 2.3, 5.45, 4.25, fill=MIDNIGHT, line=MIDNIGHT)
text(s, 7.55, 2.6, 4.6, 0.4, "ONE HOST, EVERYONE NEARBY", size=11.5, color=AMBER, bold=True, font=HEAD)

host = card(s, 7.55, 3.1, 4.6, 0.66, fill=HARBOR, line=HARBOR)
text(s, 7.75, 3.24, 4.2, 0.4, "Laptop A  \u2014  runs the room", size=13.5, color=WHITE, bold=True, font=HEAD, space_after=0)

for i, name in enumerate(["Laptop B", "Laptop C", "Laptop D"]):
    card(s, 7.55, 4.05 + i * 0.72, 4.6, 0.56, fill=WHITE, line=MIST)
    text(s, 7.75, 4.19 + i * 0.72, 4.2, 0.32, "%s  \u2014  scans, joins, picks a room" % name, size=12, color=GRAPHITE, space_after=0)

notes(s, "The idea in one line: the laptops are the infrastructure. Say 'zero infrastructure' out loud and let "
         "the buyers translate it - nothing to buy, nothing to administer, nothing for the IT department to "
         "object to. The right-hand picture is deliberately boring: one hub, everyone else a client. That is "
         "why it works on a machine nobody configured.")

# ================================================================ 5 · the product
s = slide()
headline(s, "One window. Where you are, what is being said, who is here.", kicker="the product", size=27)

picture(s, "shot_chat_card.png", 0.72, 1.95, h=4.72)

columns = [
    ("ROOMS", "The host makes them, renames them, closes them. Everyone else picks one and talks."),
    ("CONVERSATION", "Sender's mark, the time, then what they meant - words with weight, a photo, a file."),
    ("WHO IS HERE", "Host and clients listed apart, each with a mark saying they are still with you."),
]

y = 2.05
for title, body in columns:
    chip(s, 7.75, y, 2.3, title)
    text(s, 7.75, y + 0.44, 4.75, 0.9, body, size=13.5, color=GRAPHITE, line=1.28)
    y += 1.55

text(s, 0.72, 6.75, 11.9, 0.35,
     "Every pixel above is the running program, captured off the window itself.",
     size=12.5, color=HAZE)

notes(s, "One sentence per column. Rooms on the left - the host makes them, renames them, closes them. The "
         "middle is the conversation, with each sender's mark, the time, and whatever they sent - words, a "
         "photo, a file. On the right, who is actually in the room with you, host and clients separated. "
         "Nothing here is hidden in a menu, because a room you cannot read is a room you cannot run.")

# ================================================================ 6 · formatting
s = slide()
headline(s, "\u201cMeet at the trailhead in ten\u201d\nshould not look like \u201cok\u201d.", kicker="messages that carry their own urgency", size=28, lines=2)

bullets(s, 0.72, 2.75, 6.1, [
    "Bold, italic, underline, three sizes, eight inks | the emphasis you would use with your voice",
    "It travels with the message | not as a screenshot - styling is part of the protocol, one run per stretch of the sentence",
    "Both machines see the same thing | and an older build still reads the words, because a message with no styling carries no styling",
    "The tools are in the box | one keystroke, and the tool shows the size and ink it is about to give",
], size=15.5, gap=14)

picture(s, "crop_format_card.png", 7.0, 2.75, w=5.6)

notes(s, "This is the slide that makes people smile, because every one of them has typed something urgent in "
         "lower case and watched it read as shrug. The technical point matters commercially: the styling is on "
         "the wire, so the room sees what the sender meant - and the protocol degrades politely instead of "
         "breaking when somebody has an older build.")

# ================================================================ 7 · sharing
s = slide()
headline(s, "The photo, the form, the plan \u2014\nin the same breath as the sentence.", kicker="pictures and files", size=28, lines=2)

bullets(s, 0.72, 2.7, 6.1, [
    "Pictures up to 5 MB, inline | a thumbnail in the transcript; double-click it and it opens full size to zoom",
    "Any file up to 512 MB | 8 KiB chunks with back-pressure, so a fast sender cannot drown a slow receiver",
    "Progress you can read aloud | \u201creceiving risk-assessment.pdf 34% \u2014 1.7 MB of 5.0 MB\u201d",
    "The receiver chooses the folder | and incoming bytes go to disk as they arrive, not into memory",
    "Join or leave any time | a person who walks out of range does not stop the room; it says so, plainly",
], size=15.5, gap=13)

picture(s, "crop_share_card.png", 7.05, 3.05, w=5.55)

notes(s, "Concrete beats abstract here: name the file, read the progress line out loud. Then the trust line - a "
         "file shared in a room exists on the machines in that room and nowhere else, which is the sentence a "
         "school or a clinic actually needs to hear.")

# ================================================================ 8 · trust
s = slide()
headline(s, "The network is the room.", kicker="privacy, by construction", size=32)

items = [
    ("Nothing to sign up to", "a nickname. No phone number, no email, no password to forget or leak."),
    ("Nothing in the cloud", "no server, no workspace, no tenant, no analytics, no vendor holding the log."),
    ("Nothing kept", "chat history is never written to disk. What is stored is room names, not what people said."),
    ("Nothing to breach centrally", "there is no centre. The only traffic is between the machines in the room."),
]

y = 2.4
for title, body in items:
    card(s, 0.72, y, 7.6, 0.92)
    text(s, 1.02, y + 0.2, 3.2, 0.4, title, size=15, color=MIDNIGHT, bold=True, font=HEAD, space_after=0)
    text(s, 4.25, y + 0.14, 3.95, 0.66, body, size=12, color=GRAPHITE, space_after=0, line=1.22)
    y += 1.02

card(s, 8.55, 2.4, 4.05, 2.6)
text(s, 8.85, 2.65, 3.5, 0.5, "Said plainly", size=13, color=EMBER, bold=True, font=HEAD)
text(s, 8.85, 3.15, 3.5, 1.7,
     "The gate today is Windows pairing: a machine that is paired and knows the service can join. "
     "Authenticated sessions and an encrypted channel are the first two items of v2.1.",
     size=12.5, color=GRAPHITE, line=1.3)

text(s, 0.72, 6.45, 11.9, 0.4,
     "For a classroom, a clinic or a field team, that is not a limitation list - it is the feature list.",
     size=16.5, color=MIDNIGHT, bold=True, font=HEAD)

notes(s, "Be scrupulous here, because this is where credibility is won or lost. What we claim is locality and "
         "non-retention - both true, both architectural. What we do not claim is encryption: pairing is the "
         "gate today, and the encrypted channel is first on the roadmap. Saying it in front of them is why "
         "they believe the rest.")

# ================================================================ 9 · who it is for
s = slide()
headline(s, "Who we are selling to", kicker="five rooms that already exist", size=32)

rows = [
    [("Segment", MIDNIGHT, True, None), ("The moment", GRAPHITE, False, None), ("What they send", GRAPHITE, False, None)],
    ["Education", "the Wi-Fi dies mid-lesson; a class on a hillside with no signal", "instructions, a photo of the board, the permission form"],
    ["Outdoor & field programmes", "no signal at the trailhead, the survey site, the base camp", "head counts, weather calls, route photos, a risk assessment"],
    ["Events & venues", "a hall with four hundred people and a network that cannot cope", "run-of-show changes, volunteer call-outs, floor plans"],
    ["Care & clinical training", "corridors and wards where Wi-Fi is banned, absent or not trusted", "drill notes, equipment lists, safeguarding prompts"],
    ["Industrial & retail floors", "cold stores, plant rooms, loading bays: no coverage by design", "checklists, incident photos, parts lists"],
]

table(s, 0.72, 2.4, 11.9, rows, [3.2, 4.6, 4.1], size=12.5, row_h=0.66)

text(s, 0.72, 6.45, 11.9, 0.4,
     "All five buy the same thing: a room that works when the building's network does not.",
     size=15.5, color=EMBER, bold=True, font=HEAD)

notes(s, "Pick one segment and go one level deeper live - the one your audience recognises. Ask them which of "
         "the five they are, in the room, right now. Every row is the same product; what changes is the "
         "sentence they need to send and who is allowed to be in the room.")

# ================================================================ 10 · why not just...
s = slide()
headline(s, "Why not just use what you have?", kicker="the field", size=32)

rows = [
    ["", "Works with\nno internet", "No accounts", "Group chat\nin rooms", "Sends any file", "Windows\nlaptop", "Nothing to\nadminister"],
    ["WhatsApp / Messenger"] + [yes(False), yes(False), yes(True), yes(True), yes(True), yes(False)],
    ["Slack / Teams"] + [yes(False), yes(False), yes(True), yes(True), yes(True), yes(False)],
    ["AirDrop / file drop"] + [yes(True), yes(True), yes(False), yes(True), yes(True), yes(True)],
    ["Push-to-talk (Zello)"] + [yes(False), yes(False), yes(False), yes(False), yes(True), yes(False)],
    ["Mesh messengers"] + [yes(True), yes(True), yes(False), yes(False), yes(False), yes(True)],
    [("Lantern", MIDNIGHT, True, WASH)] + [("\u2713", EMBER, True, WASH), ("\u2713", EMBER, True, WASH), ("\u2713", EMBER, True, WASH), ("\u2713", EMBER, True, WASH), ("\u2713", EMBER, True, WASH), ("\u2713", EMBER, True, WASH)],
]

table(s, 0.72, 2.35, 11.9, rows, [2.9, 1.62, 1.5, 1.62, 1.6, 1.36, 1.3], size=12, row_h=0.5)

text(s, 0.72, 6.35, 11.9, 0.45,
     "Nothing else on that list is a group room, on a laptop you already have, with nothing to set up.",
     size=16.5, color=MIDNIGHT, bold=True, font=HEAD)

notes(s, "Answer the objection before it is asked. Chat apps need the internet. File drop is one-to-one and is "
         "not a conversation. Push-to-talk is audio only and internet-bound. Mesh tools are admirable but "
         "phone-first, slow and demanding of the person using them. We are not beating them at their game; we "
         "are the only thing that fits a room of laptops. If somebody challenges a cell, agree with the nuance - "
         "the shape of the row is what sells.")

# ================================================================ 11 · proof
s = slide()
headline(s, "Built to be handed over and forgotten about.", kicker="why it can be trusted in the field", size=30)

items = [
    ("850", "automated tests \u2014 and they need no radio, no second laptop and no booked lab, because a loopback transport stands in behind the same interfaces"),
    ("0", "compiler warnings, as a group rule rather than an aspiration"),
    ("13", "frames of our own protocol, on a length-prefixed codec that survives bytes arriving one at a time"),
    ("atomic", "room storage: a new list is written to a temporary file and moved into place, so a power cut leaves the last good rooms"),
    ("signed", "end-to-end checklists on paper, closed out by somebody who did not write the code"),
]

y = 2.45
for big, body in items:
    card(s, 0.72, y, 11.9, 0.72)
    text(s, 1.0, y + 0.2, 1.5, 0.4, big, size=15.5, color=EMBER, bold=True, font=HEAD, space_after=0)
    text(s, 2.6, y + 0.19, 9.7, 0.45, body, size=13, color=GRAPHITE, space_after=0, line=1.2)
    y += 0.82

text(s, 0.72, 6.6, 11.9, 0.4,
     "A teacher should be able to open this, run it, and never think about how it works.",
     size=16, color=MIDNIGHT, bold=True, font=HEAD)

notes(s, "For the procurement-shaped people in the room, quality is not pride, it is risk. Two lines to say: "
         "the tests do not need the hardware, so the behaviour they protect is the behaviour you will see on a "
         "hillside; and the one hard thing in this class of product - a byte stream that arrives in pieces - is "
         "engineered rather than hoped at.")

# ================================================================ 12 · the demo
s = slide()
headline(s, "Three minutes. Two laptops. No network.", kicker="watch it", size=32)

steps = [
    ("1", "Laptop A", "Open Lantern. Type a nickname. Start server. The status dot comes up."),
    ("2", "Laptop B", "Scan. Laptop A appears. Join. The host's rooms appear; pick \u201cTrailhead\u201d."),
    ("3", "Together", "A sends a large bold line. B sends a photo. A sends a 2.3 MB PDF and everybody reads the progress."),
    ("4", "The walk", "Carry B out of range. B says the connection was lost \u2014 no spinner, no mystery. Walk back and rejoin."),
    ("5", "The room", "Rename a room. Close a room. The rail remembers, because the host owns the list."),
]

y = 2.35
for n, who, what in steps:
    card(s, 0.72, y, 8.3, 0.75)
    text(s, 0.95, y + 0.2, 0.4, 0.4, n, size=15.5, color=AMBER, bold=True, font=HEAD, space_after=0)
    text(s, 1.45, y + 0.21, 1.7, 0.4, who, size=13.5, color=MIDNIGHT, bold=True, font=HEAD, space_after=0)
    text(s, 3.25, y + 0.22, 5.6, 0.45, what, size=12.5, color=GRAPHITE, space_after=0, line=1.15)
    y += 0.84

card(s, 9.25, 2.35, 3.35, 3.5)
text(s, 9.55, 2.6, 2.8, 0.4, "If the room fights us", size=13.5, color=EMBER, bold=True, font=HEAD)
text(s, 9.55, 3.1, 2.8, 2.5,
     "Both halves of the same machine, over the loopback transport: the identical windows, the identical "
     "protocol, no radio at all.\n\nThe fallback has been run in the automated tests since the day it was "
     "written, which is the only reason it is worth promising.",
     size=12.5, color=GRAPHITE, line=1.3)

notes(s, "Rehearse this with the actual laptops and the actual pairing. Step four is the moment that sells - the "
         "app saying plainly that a person left, rather than going quiet. If the radio fails, run the fallback "
         "without apology; the point of the demo is the behaviour, not the spectrum.")

# ================================================================ 13 · limits
s = slide()
headline(s, "Limits, said plainly.", kicker="what it is not", size=32)

bullets(s, 0.72, 2.45, 6.1, [
    "Range is a room | about ten metres. Lantern is deliberately not a wide-area network",
    "The host is the hub | if the host laptop sleeps or walks off, the room stops. It says so and lets you restart",
    "Bluetooth is not fibre | a photo is seconds; a twenty-megabyte video is minutes, so send the message, not the movie",
    "Pairing is Windows' job | Lantern will not pair, prompt or repair a broken pairing",
    "No Lantern-side encryption yet | the gate is pairing. This is the first thing on the roadmap, not a footnote",
    "Windows today | Windows 10 and 11. Android comes later, and is on the list",
], size=14.5, gap=11)

card(s, 7.15, 2.45, 5.45, 3.6, fill=WASH, line=WASH)
text(s, 7.5, 2.8, 4.8, 0.5, "Why a pitch has a limits slide", size=15, color=EMBER, bold=True, font=HEAD)
text(s, 7.5, 3.4, 4.8, 2.4,
     "Because a limitation you find out about on a hillside costs you the room, and a limitation we tell you "
     "about costs us nothing but honesty.\n\nIt also tells you what we think this is: not a messaging app that "
     "sometimes works offline. A local room that works on purpose, and does one thing properly.",
     size=13, color=GRAPHITE, line=1.35)

notes(s, "Do not rush this and do not apologise in it. Naming the range, the host dependency and the bandwidth "
         "shows we know the product; naming the encryption gap shows we know the difference between local and "
         "secure. Then hand straight to the roadmap slide, which is the same list with dates on it.")

# ================================================================ 14 · roadmap
s = slide()
headline(s, "What happens next", kicker="roadmap", size=32)

lanes = [
    ("NOW  \u00b7  v2.1", ["Authenticated pairing", "Encrypted channel between host and client", "Reconnect: what happens when a client drops, said properly"]),
    ("NEXT  \u00b7  v2.2", ["Offline queue \u2014 the messages you missed out of range", "Search inside a room's session", "Larger transfers with resume"]),
    ("LATER  \u00b7  v2.3+", ["Room templates and roles for organisations", "Portable host on a USB stick for machines you may not install on", "Android client"]),
]

x = 0.72
for title, items in lanes:
    card(s, x, 2.4, 3.83, 3.15, fill=WHITE)
    text(s, x + 0.3, 2.7, 3.2, 0.35, title, size=12.5, color=EMBER, bold=True, font=HEAD)
    rule = s.shapes.add_shape(MSO_SHAPE.RECTANGLE, Inches(x + 0.3), Inches(3.12), Inches(0.7), Inches(0.05))
    rule.fill.solid()
    rule.fill.fore_color.rgb = AMBER
    rule.line.fill.background()
    rule.shadow.inherit = False

    y = 3.35
    for item in items:
        text(s, x + 0.3, y, 3.25, 0.8, item, size=13, color=GRAPHITE, line=1.25, space_after=0)
        y += 0.78

    x += 4.03

text(s, 0.72, 6.35, 11.9, 0.45,
     "In that order because security comes before convenience, and convenience comes before platforms.",
     size=15.5, color=MIDNIGHT, bold=True, font=HEAD)

notes(s, "The sequence is the argument: fix trust first, then make it forgiving, then widen the reach. If a "
         "customer's blocker is encryption, say plainly that v2.1 is where it lands and offer them a say in "
         "what 'done' means for their procurement.")

# ================================================================ 15 · the ask
s = slide()
headline(s, "What we are asking for", kicker="the pilot", size=32)

card(s, 0.72, 2.45, 6.1, 3.2)
text(s, 1.05, 2.75, 5.4, 0.4, "Three pilots, eight weeks", size=17, color=MIDNIGHT, bold=True, font=HEAD)
bullets(s, 1.05, 3.4, 5.4, [
    "Two classrooms, one field or events programme",
    "We install, we stand in the corner, we stay out of the way",
    "We want the two things that break, and the sentence you wish you could send",
    "You get a build tuned to your room, fixes inside the week, and a training call",
], size=14.5, gap=11)

card(s, 7.15, 2.45, 5.45, 3.2)
text(s, 7.48, 2.75, 4.8, 0.4, "How it is paid for", size=17, color=MIDNIGHT, bold=True, font=HEAD)
bullets(s, 7.48, 3.4, 4.8, [
    "Free | personal use and classrooms, permanently",
    "Lantern for Sites | one-time licence per site, with updates and support",
    "Education pricing | by design, not by exception",
    "No subscription for something that has no server | we cannot meter what we never see",
], size=14.5, gap=11)

text(s, 0.72, 6.1, 11.9, 0.45,
     "Numbers are agreed per institution. What we would rather agree first is which room.",
     size=15.5, color=EMBER, bold=True, font=HEAD)

notes(s, "Ask for something small and specific: a room, eight weeks, and the two things that break. Pricing is "
         "on the slide because buyers need to know it exists, but do not negotiate in the room - the ask is the "
         "pilot. Close by asking which room they want first, and be quiet until somebody answers.")

# ================================================================ 16 · close
s = slide(MIDNIGHT)

bar = s.shapes.add_shape(MSO_SHAPE.RECTANGLE, 0, 0, Inches(0.16), H)
bar.fill.solid()
bar.fill.fore_color.rgb = AMBER
bar.line.fill.background()
bar.shadow.inherit = False

text(s, 0.85, 2.5, 11.0, 1.3, "Lantern. The room talks.", size=48, color=WHITE, bold=True, font=HEAD)
text(s, 0.85, 3.9, 11.0, 0.6, "v2.0.0 is tagged, installed, and running on the two laptops behind me.", size=19, color=MIST)
text(s, 0.85, 4.95, 11.0, 0.9,
     "Which room do we pilot first?",
     size=22, color=AMBER, bold=True, font=HEAD)
text(s, 0.85, 6.7, 11.0, 0.4, "Lantern  \u00b7  C# / Windows Forms / .NET 10  \u00b7  Bluetooth RFCOMM  \u00b7  no accounts, no cloud", size=12, color=HAZE)

notes(s, "Four words, then the question. Let the silence do the work - the first person to name a room is the "
         "pilot.")

# ================================================================ 17 · appendix: how it works
s = slide()
headline(s, "Appendix \u2014 how it works, in one slide", kicker="for the technical question", size=28)

rows = [
    ["Layer", "What it is", "Why it matters to you"],
    ["UI", "Three windows over one shared chat body. Talks only to an interface, never to a socket.", "The behaviour you see is testable without any hardware at all"],
    ["Core", "The engine: who is in which room, what gets relayed, what is refused and why.", "Rules live in one place, so the answer is the same on every machine"],
    ["Domain", "Messages, rooms, people, and the rules in them: 16-character nicknames, 500-character messages, 5 MB pictures.", "Nothing has to agree twice about what is allowed"],
    ["Storage", "Rooms and known hosts as JSON under the user's local app data, written atomically.", "A power cut cannot lose the room list"],
    ["Transport", "A 13-frame protocol over Bluetooth RFCOMM, and a loopback twin behind the same two interfaces.", "The tests and the field run the same code path"],
]

table(s, 0.72, 2.35, 11.9, rows, [1.6, 5.6, 4.7], size=12, row_h=0.62)

text(s, 0.72, 6.5, 11.9, 0.4,
     "Everything above runs in one folder: Lantern.exe, no installer, no service, nothing registered.",
     size=14, color=GRAPHITE)

notes(s, "Keep this slide for the person at the back who wants to know how it is built. The line that matters: "
         "the same code path runs under test and over the radio, which is why 850 tests tell you something "
         "about a hillside.")

# ================================================================ 18 · appendix: numbers
s = slide()
headline(s, "Appendix \u2014 the numbers we would stand behind", kicker="evidence", size=28)

figures = [
    ("850", "automated tests, no radio required"),
    ("0", "compiler warnings, enforced by the build"),
    ("13", "protocol frame types, ours"),
    ("8 KiB", "file chunks, with back-pressure"),
    ("512 MB", "largest file a room will carry"),
    ("5 MB", "largest picture in a message"),
    ("500", "characters in a message \u2014 a face emoji counts as one"),
    ("~20 s", "from opening the app to a message in another laptop's window"),
]

x, y = 0.72, 2.4
for i, (big, small) in enumerate(figures):
    card(s, x, y, 2.86, 1.6)
    text(s, x + 0.25, y + 0.25, 2.4, 0.5, big, size=24, color=EMBER, bold=True, font=HEAD, space_after=0)
    text(s, x + 0.25, y + 0.9, 2.4, 0.6, small, size=12, color=GRAPHITE, line=1.2, space_after=0)

    x += 3.02
    if i % 4 == 3:
        x = 0.72
        y += 1.78

text(s, 0.72, 6.35, 11.9, 0.45,
     "And the checks only hardware can close are on paper: two-laptop field tests, walked through and signed.",
     size=14, color=GRAPHITE)

notes(s, "Numbers to hand for questions: how big a file, how many characters, how long a transfer. If asked about "
         "concurrent clients, answer with what has actually been tested and what has been field-checked, and say "
         "which is which.")

out = os.path.join(HERE, "Lantern-v2.0.0-pitch.pptx")
prs.save(out)
print("wrote", out, len(prs.slides.__iter__.__self__._sldIdLst), "slides")
