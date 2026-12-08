from PIL import Image, ImageDraw, ImageOps

import os

A = os.path.join(os.path.dirname(os.path.abspath(__file__)), "assets") + os.sep

shot = Image.open(A + "shot_chat.png").convert("RGB")
print("hero", shot.size)

crops = {
    "crop_rail": (0, 55, 200, 178),
    "crop_members": (812, 55, 1000, 300),
    "crop_format": (200, 128, 700, 372),
    "crop_share": (208, 186, 700, 445),
    "crop_composer": (200, 560, 820, 678),
}

for name, box in crops.items():
    piece = shot.crop(box)
    piece.save(A + name + ".png")
    print(name, piece.size)


def frame(name, radius=14, pad=6):
    """A soft card behind a screenshot so it does not sit raw on the slide."""
    src = Image.open(A + name + ".png").convert("RGB")
    w, h = src.size

    sheet = Image.new("RGB", (w + pad * 2, h + pad * 2), (246, 247, 249))
    mask = Image.new("L", sheet.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, sheet.size[0] - 1, sheet.size[1] - 1], radius=radius, fill=255)

    inner = Image.new("RGB", sheet.size, (255, 255, 255))
    inner.paste(src, (pad, pad))
    sheet.paste(inner, (0, 0), mask)

    edge = ImageDraw.Draw(sheet)
    edge.rounded_rectangle([0, 0, sheet.size[0] - 1, sheet.size[1] - 1], radius=radius, outline=(221, 227, 234))

    sheet.save(A + name + "_card.png")
    print(name, "->", sheet.size)


for n in ["shot_chat", "shot_start", "shot_dialog", "shot_about", "crop_format", "crop_share", "crop_members", "crop_rail", "crop_composer"]:
    frame(n)
