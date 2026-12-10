"""Render an approximate picture of each slide, so the deck can be looked at without PowerPoint.

Shapes are drawn where they are, real screenshots are pasted at their real aspect, and text is wrapped with
Segoe at the size it was asked for. Not pixel-perfect against PowerPoint - close enough to see a bad layout.

Run:  python presentation/render_preview.py
Out:  presentation/preview/sheet-1.png ...
"""

import io
import math
import os

from PIL import Image, ImageDraw, ImageFont
from pptx import Presentation
from pptx.enum.shapes import MSO_SHAPE_TYPE

HERE = os.path.dirname(os.path.abspath(__file__))
A = os.path.join(HERE, "assets")
OUT = os.path.join(HERE, "preview")
SCALE = 100.0

os.makedirs(OUT, exist_ok=True)

REGULAR = os.path.join(os.environ.get("WINDIR", r"C:\Windows"), "Fonts", "segoeui.ttf")
BOLD = os.path.join(os.environ.get("WINDIR", r"C:\Windows"), "Fonts", "segoeuib.ttf")

CACHE = {}


def font(pt, bold):
    key = (round(pt), bold)
    if key not in CACHE:
        CACHE[key] = ImageFont.truetype(BOLD if bold else REGULAR, max(6, int(round(pt * SCALE / 72.0))))
    return CACHE[key]


def rgb(color):
    """Accept either a colour format or a bare RGBColor, and read the hex apart by hand.

    An RGBColor is not a plain tuple, so tuple() on it yields characters rather than three numbers.
    """
    try:
        hexade = str(getattr(color, "rgb", color))
        return tuple(int(hexade[i:i + 2], 16) for i in (0, 2, 4))
    except Exception:
        return None


def wrap(draw, words, f, width):
    lines = []
    for hard in words.split("\n"):
        current = ""
        for word in hard.split(" "):
            trial = (current + " " + word).strip()
            if current and draw.textlength(trial, font=f) > width:
                lines.append(current)
                current = word
            else:
                current = trial
        lines.append(current)
    return lines


def render(prs, index, slide):
    w = int(prs.slide_width / 914400.0 * SCALE)
    h = int(prs.slide_height / 914400.0 * SCALE)
    canvas = Image.new("RGB", (w, h), (255, 255, 255))
    draw = ImageDraw.Draw(canvas)

    for shape in slide.shapes:
        x = shape.left / 914400.0 * SCALE
        y = shape.top / 914400.0 * SCALE
        sw = max(1, shape.width / 914400.0 * SCALE)
        sh = max(1, shape.height / 914400.0 * SCALE)

        if shape.shape_type == MSO_SHAPE_TYPE.PICTURE:
            img = Image.open(io.BytesIO(shape.image.blob)).convert("RGB")
            img = img.resize((int(sw), int(sh)))
            canvas.paste(img, (int(x), int(y)))
            continue

        fill = None
        line = None
        try:
            if shape.fill.type is not None and str(shape.fill.type) != "MSO_FILL_TYPE.BACKGROUND":
                fill = rgb(shape.fill.fore_color.rgb)
        except Exception:
            fill = None
        try:
            line = rgb(shape.line.color.rgb)
        except Exception:
            line = None

        radius = 8
        if fill or line:
            draw.rounded_rectangle([x, y, x + sw, y + sh], radius=radius, fill=fill, outline=line or fill, width=1)

        if getattr(shape, "has_table", False):
            cx = x
            for c, column in enumerate(shape.table.columns):
                cy = y
                for r, row in enumerate(shape.table.rows):
                    cell = shape.table.cell(r, c)
                    cw = column.width / 914400.0 * SCALE
                    ch = row.height / 914400.0 * SCALE

                    cell_fill = None
                    try:
                        cell_fill = rgb(cell.fill.fore_color.rgb)
                    except Exception:
                        cell_fill = None

                    draw.rectangle([cx, cy, cx + cw, cy + ch], fill=cell_fill, outline=(215, 220, 227))

                    for paragraph in cell.text_frame.paragraphs:
                        runs = paragraph.runs
                        if not runs:
                            continue
                        size = runs[0].font.size.pt if runs[0].font.size else 12
                        colour = rgb(runs[0].font.color.rgb) if runs[0].font.color.type is not None else (60, 60, 60)
                        f = font(size, bool(runs[0].font.bold))
                        words = "".join(rr.text for rr in runs)
                        ty2 = cy + 4
                        for ln in wrap(draw, words, f, cw - 8):
                            draw.text((cx + 5, ty2), ln, font=f, fill=colour)
                            ty2 += size * SCALE / 72.0 * 1.2

                    cy += ch
                cx += column.width / 914400.0 * SCALE
            continue

        if not getattr(shape, "has_text_frame", False):
            continue

        ty = y + 2
        for paragraph in shape.text_frame.paragraphs:
            runs = paragraph.runs
            if not runs:
                ty += 8
                continue

            size = runs[0].font.size.pt if runs[0].font.size else 18
            bold = bool(runs[0].font.bold)
            colour = rgb(runs[0].font.color.rgb) if runs[0].font and runs[0].font.color and runs[0].font.color.type is not None else (40, 40, 40)

            words = "".join(r.text for r in runs)
            f = font(size, bold)

            for ln in wrap(draw, words, f, sw - 4):
                draw.text((x + 2, ty), ln, font=f, fill=colour or (40, 40, 40))
                ty += size * SCALE / 72.0 * 1.22

    draw.rectangle([0, 0, w - 1, h - 1], outline=(200, 205, 212))
    draw.text((10, h - 26), "slide %02d" % index, font=font(10, True), fill=(150, 155, 165))

    return canvas


prs = Presentation(os.path.join(HERE, "Lantern-project-presentation.pptx"))
slides = [render(prs, i, s) for i, s in enumerate(prs.slides, start=1)]

THUMB = 620
per = 6
for sheet in range(math.ceil(len(slides) / per)):
    group = slides[sheet * per:(sheet + 1) * per]
    tw = THUMB
    th = int(tw * slides[0].height / slides[0].width)
    page = Image.new("RGB", (tw * 2 + 30, th * 3 + 40), (235, 237, 240))
    for i, im in enumerate(group):
        piece = im.resize((tw, th))
        page.paste(piece, ((i % 2) * (tw + 10) + 10, (i // 2) * (th + 10) + 10))
    path = os.path.join(OUT, "sheet-%d.png" % (sheet + 1))
    page.save(path)
    print(path)
