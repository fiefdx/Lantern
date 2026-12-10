"""Rough layout sanity check for the deck: what sticks out of the slide, and what probably overflows its box."""

import math
import os

from pptx import Presentation
from pptx.util import Emu

HERE = os.path.dirname(os.path.abspath(__file__))
prs = Presentation(os.path.join(HERE, "Lantern-project-presentation.pptx"))

SW = prs.slide_width / 914400.0
SH = prs.slide_height / 914400.0

print("slide %.2f x %.2f in, %d slides" % (SW, SH, len(prs.slides._sldIdLst)))

for index, slide in enumerate(prs.slides, start=1):
    for shape in slide.shapes:
        x = shape.left / 914400.0
        y = shape.top / 914400.0
        w = shape.width / 914400.0
        h = shape.height / 914400.0

        if x < -0.01 or y < -0.01 or x + w > SW + 0.01 or y + h > SH + 0.01:
            print("  %02d OUT  %-18s x=%.2f y=%.2f w=%.2f h=%.2f" % (index, shape.shape_type, x, y, w, h))

        if shape.has_text_frame:
            words = shape.text_frame.text
            if not words.strip():
                continue

            sizes = [r.font.size.pt for p in shape.text_frame.paragraphs for r in p.runs if r.font.size]
            pt = max(sizes) if sizes else 18

            lines = 0
            for paragraph in words.split("\n"):
                per = max(1, int(w / (pt / 72.0 * 0.50)))
                lines += max(1, math.ceil(len(paragraph) / per))

            needed = lines * pt / 72.0 * 1.25 + 0.06
            room = h if h > 0.2 else 0.3

            if needed > room + 0.12:
                print("  %02d TIGHT %-16s pt=%s w=%.2f box=%.2f need=%.2f  %r" % (index, "text", pt, w, room, needed, words[:64]))
