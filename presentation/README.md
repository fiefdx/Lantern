# The Lantern pitch deck

`Lantern-v2.0.0-pitch.pptx` — 16 slides to sell the product, plus 2 appendix slides for the technical
question. Sixteen-nine, speaker notes on every slide, built in the program's own palette so the screenshots
of the real windows look like they belong to the same thing as the slides.

Everything here is generated. Nothing in the deck is hand-dragged, so it can be changed by changing words
in one file and running it again.

```
presentation/
  Lantern-v2.0.0-pitch.pptx    the deck
  build_deck.py                every slide: copy, layout, palette, notes
  make_assets.py               crops the screenshots into the details used on the slides
  render_preview.py            draws an approximate picture of each slide, since there is no PowerPoint here
  check_deck.py                geometry sense-check: what sticks out of a slide, what probably overflows
  assets/                      the screenshots, the crops, and the fake photo used inside them
  preview/                     sheet-1..3.png, six slides per sheet, for looking at the whole deck at once
```

## Rebuilding it

```
python presentation/make_assets.py      # only if the screenshots changed
python presentation/build_deck.py       # the deck itself
python presentation/render_preview.py   # preview/sheet-1.png ... to see it without PowerPoint
python presentation/check_deck.py       # bounds and overflow warnings
```

Needs `python-pptx` and `Pillow`. The renderer uses `Segoe UI` from the Windows font folder, because that is
the font the deck asks for.

## Where the screenshots come from

They are the real windows, not mock-ups. A test-only probe filled the windows with a field-team scene and
captured each window with Win32 `PrintWindow` (flag 2), which renders a window on its own — so nothing that
happened to be overlapping it on screen got into the picture, and no status-bar wording from a test transport
was left showing. The probe was thrown away afterwards; the PNGs in `assets/` are what it produced, and they
are the inputs from then on.

The photograph in the transcript is generated too (`assets/scene_ridge.png`), because a picture message needs
a picture and it should not be somebody's private one.

## The story the deck tells

| slide | one line |
| --- | --- |
| 1 | Group chat for the room you are actually in |
| 2 | The room is full, and the conversation is nowhere |
| 3 | What people do instead, and what it costs |
| 4 | You already own the network |
| 5 | The product: one window, three columns |
| 6 | Messages that carry their own urgency |
| 7 | Pictures and files in the same breath as the sentence |
| 8 | Privacy by construction — and the one thing we do not claim yet |
| 9 | Five rooms that already exist |
| 10 | Why not just use what you have |
| 11 | Quality, told as risk rather than pride |
| 12 | Three minutes, two laptops, no network |
| 13 | Limits, said plainly |
| 14 | Roadmap, and why it is in that order |
| 15 | The ask: three pilots, eight weeks |
| 16 | Close |
| 17-18 | Appendix: how it works, and the numbers we would stand behind |

The persuasion shape is: take the network away, show what people lose, show that the hardware for the fix is
already in the room, prove it with the running program, then be the honest one in the room about range,
bandwidth, the host dependency and encryption — and ask for something small.

Numbers quoted in the deck are read from the repository: 850 automated tests, no compiler warnings, 13
protocol frames, 8 KiB chunks, 512 MB files, 5 MB pictures, 500 characters. If they change, change them in
`build_deck.py` — they are written there once each.
