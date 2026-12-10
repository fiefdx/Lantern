"""Render the deck the way it will really look: ask LibreOffice to lay it out, then rasterise the PDF.

This is the preview that matters. `render_preview.py` next door is a rough drawing of the same slides for a
machine with no office suite on it - it is good enough to catch a shape that leaves the slide, and it did, but it
paints text at its own guess of the font metrics and colour-runs a paragraph by its first run. PowerPoint and
LibreOffice lay the deck out; this script shows what they decided.

Run:  python presentation/render_from_pdf.py
Out:  presentation/render/Lantern-project-presentation.pdf   (handy to print for rehearsal)
      presentation/preview/sheet-1.png ...                   (six slides per page, what to look at)
"""

import math
import os
import shutil
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
DECK = os.path.join(HERE, "Lantern-project-presentation.pptx")
RENDER = os.path.join(HERE, "render")
PREVIEW = os.path.join(HERE, "preview")

OFFICE = [
    r"D:\Program Files\LibreOffice\program\soffice.exe",
    r"C:\Program Files\LibreOffice\program\soffice.exe",
    shutil.which("soffice"),
    shutil.which("libreoffice"),
]


def soffice():
    for candidate in OFFICE:
        if candidate and os.path.exists(candidate):
            return candidate

    if OFFICE[2]:
        return OFFICE[2]

    return None


def main():
    office = soffice()

    if office is None:
        sys.exit("no LibreOffice found - fall back to render_preview.py")

    os.makedirs(RENDER, exist_ok=True)
    os.makedirs(PREVIEW, exist_ok=True)

    # A private profile, because the office suite will happily refuse to start a second time while a
    # document is open in the first one, and say nothing about it.
    profile = "file:///" + os.environ.get("TEMP", "C:/temp").replace("\\", "/") + "/lantern_render_profile"

    subprocess.run(
        [office, "--norestore", "--nolockcheck", "--headless", f"-env:UserInstallation={profile}",
         "--convert-to", "pdf:impress_pdf_Export", "--outdir", RENDER, DECK],
        check=True,
    )

    pdf = os.path.join(RENDER, os.path.splitext(os.path.basename(DECK))[0] + ".pdf")

    import pymupdf
    from PIL import Image

    doc = pymupdf.open(pdf)
    pages = []

    for page in doc:
        pix = page.get_pixmap(dpi=100)
        pages.append(Image.frombytes("RGB", (pix.width, pix.height), pix.samples))

    width = 620
    height = int(width * pages[0].height / pages[0].width)

    for sheet in range(math.ceil(len(pages) / 6)):
        group = pages[sheet * 6:(sheet + 1) * 6]
        page = Image.new("RGB", (width * 2 + 30, height * 3 + 40), (232, 234, 238))

        for i, piece in enumerate(group):
            page.paste(piece.resize((width, height)), ((i % 2) * (width + 10) + 10, (i // 2) * (height + 10) + 10))

        out = os.path.join(PREVIEW, "sheet-%d.png" % (sheet + 1))
        page.save(out)
        print(out)

    print(pdf)


if __name__ == "__main__":
    main()
