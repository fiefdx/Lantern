# The face stood too low

**"emoji and text bottom line not align"** — reported from the chat window, on a laptop running Windows at 125 percent.
The face in a message hung below the feet of the words it was written between. It had always hung there on that
machine, and on every machine like it, and the whole test suite had never once seen it.

## Why nobody had seen it

A face in the transcript is a picture, not a glyph (the why is in `the-face-that-came-out-in-colour.md`), and a
picture in a transcript is placed by two numbers: how tall the box it is written into is, and where inside that box
the artwork stands. Both numbers had been measured, tabulated and pinned by tests - and every one of those
measurements was taken at 96 dots to the inch.

The test process is DPI-unaware. `chat.DeviceDpi` in a test is 96 whatever the display is, so
`StyledTranscriptTests` has always exercised the one scale at which the arithmetic is right, on a screen where it is
right, and reported a pass. The app is DPI-aware: on this display `rtbChat.DeviceDpi` is 120. Everything below is
invisible to a test run, which is the lesson of this note and the reason the numbers are written down rather than
only asserted.

## How it was measured, since a RichEdit will not be photographed

`DrawToBitmap` gives back almost none of a RichEdit's glyphs (31 dark pixels for a line of text, measured over in
`the-glyph-is-the-advance.md`), and `CopyFromScreen` measures whatever window happens to be where the probe put
itself - which it did, cheerfully, and produced a picture of an editor's tab strip.

What works is `PrintWindow` with `PW_RENDERFULLCONTENT` (2) into a bitmap: the control's own drawing, its pictures
included, with nothing else in it. That is how every number below was read.

And where is "the top of the line"? Not something the control will say. It was *bought*: a picture whose ink is its
own first row goes to the top of its line - that is the one property of RichEdit pictures that has never lied - so a
bar one pixel tall and sixty wide tells both things at once. Where the bar's ink starts is the top of the line. Where
the words' ink stops is their feet. How wide the bar came out says what the screen charges for a box.

## What the screen charges

A bar sixty dots wide, written the way `RtfPicture` has always written a box - fifteen twips to the pixel - came out
**seventy-five** dots wide, at every size tried. 1.25, which is the display's scale and nothing to do with the sixty.

RTF's twips are 1/1440 of an inch and RichEdit lays a picture out in inches, paying whatever the screen charges. A box
counted in dots is therefore the right size on an unscaled screen and bigger by the scale on every other one. Since
the transcript counts its faces and its lines in dots - `run.Height`, `Font.Height`, all device pixels - a face's box
was being scaled twice over: 22 dots of line became 27.5 dots of box, and the chin, which is placed two rows up from
the bottom of the box, landed wherever the multiplication put it.

| the line | where its letters stop | where the face's chin was | and now |
| --- | --- | --- | --- |
| ordinary words, ordinary face | 19 | **25** | 20 |
| Large words, ordinary face | 29 | **37** | 29 |
| small words, ordinary face | 16 | **25** | 18 |
| ordinary words, Large face | 23 | **25** | 26 |
| ordinary words, small face | 19 | **24** | 20 |

Measured at 120 dots to the inch, on a 9.75 pt Segoe UI transcript - which is the window's own font. The right-hand
column is the same screen after the change, with the row of the face's ink (antialiasing counted, as everywhere else
here) against the feet of the words beside it.

## Where the letters' feet are, by the way

Asked and answered, because the old rule says "two pixels above the bottom of `Font.Height`" and a rule like that
wants to know how true it is when the screen is scaled. Baseline below the top of the line, at 120 dots:

| size | `Font.Height` | baseline | gap |
| --- | --- | --- | --- |
| 6.75 pt | 15 | 12 | 3 |
| 7.75 pt | 18 | 16 | 2 |
| 8.75 pt | 20 | 18 | 2 |
| 9 pt | 20 | 18 | 2 |
| 9.75 pt | 22 | 19 | 3 |
| 10.75 pt | 24 | 23 | 1 |
| 11.75 pt | 27 | 26 | 1 |
| 12.75 pt | 29 | 28 | 1 |
| 13.75 pt | 31 | 29 | 2 |
| 15.75 pt | 35 | 33 | 2 |
| 17.75 pt | 40 | 38 | 2 |

Two, with a scatter of one either way, which is what arithmetic about a font is. The rule stands at every scale and
was not the problem - the box around it was. `GetTextMetrics` on the same fonts says `tmAscent` 17 at 9.75 pt where
the line says 19, and there is no use arguing with it; the old note's advice to build on the relation rather than on
the metrics still holds.

## What changed

* `RtfPicture.Twips(dots, scale)` - the box, in twips, for an edge that is to come out this many **dots** on a screen
  of this scale. `Group(image, scale)` is the same door for a picture that wants its own size.
* `ColorEmoji.InlineRtf(text, pixels, tall, scale)` takes the screen's scale and asks for the box in the unit the
  control draws in. The artwork is untouched: same pixels, standing lower, never stretched - that part of the old
  design was right and stayed.
* `ChatForm.GlyphPixels` is the run's own `Font.Height`. The old `run.Height * 18 / line` came to 18 on the screen it
  was written on and to 18 on every other screen too, because dividing the run's device height by the room's device
  height cancels the scale out and leaves the hard-coded 18 behind. On a scaled screen it was thus painting a face
  *smaller* than the line it was for, and then having RichEdit blow it up again - the right answer arrived by two
  mistakes agreeing.
* An entry's line is no longer floored at the room's own height. An entry written wholly in small words has its
  letters stopping where the small words stop; standing its face at the height the room would have used left it four
  dots under them. An entry with no words in it at all - a face sent by itself - still falls back to the room's line.

At 96 dots nothing moves: `Twips(22, 1)` is 330, which is what has been written since the faces came in.

## What is still off, by how much, and why that is the trade

A face **taller than the words around it** - one typed at Large in an ordinary sentence, or an ordinary face in a line
of Small words - still comes out two or three dots low, where at 96 dots it was one. Such a face cannot stand on that
line's baseline and keep all of itself: the box is bigger than the line, RichEdit grows the line to fit it, and the
baseline moves down by less than the growth. The alternative is to slide the artwork up until the box's top cuts it,
which is a face with its crown sawn off. Air may be cut; ink may not.

The message box was measured on the same screen and is a dot high at both 9 pt and 9.75 pt, which is within the
scatter above and is why `FaceOverlay` was left alone: it works from the control's own advance and its own line, in
dots, so it never had the unit confusion to begin with.

## If it looks wrong on another screen

The two questions are: what does this screen charge for a box (`RtfPicture.Twips(60, dpi / 96)` against a bar measured
the way above), and where do this font's letters stop on a line (`Font.Height` minus the gap in the table). The faces
and the lines are both counted in dots all the way to the RTF now, so a mismatch will show up as one of those two, not
as a third thing.

The tests that hold this are `APictureAskedForInDotsIsAskedForAtWhatThisScreenDrawsThem` and
`AFaceIsStoodOnALineCountedInTheDotsOfTheScreenItIsOn` - both of which pass at any DPI, because they say the scale out
loud rather than inheriting it from the process - and `AFaceStandsOnTheLineItsWordsAreOn`, which now also reads the
box back as twips over this control's `DeviceDpi` and therefore fails on a scaled screen if the scale is ever dropped.
