# The bottom the scroll bar had

Reported as: the transcript's auto scroll and a scroll by hand disagree about the y offset. A message, a photo or
a file arrives, the window jumps to what it calls the bottom, and then the first turn of the wheel moves the whole
column of words again — so the line you were reading is not where you left it, and never quite lands where the
auto scroll had put it.

## What the window was asking for

```csharp
rtbChat.ScrollToCaret();
```

at the end of every append, which sounds exactly right: the caret has just been left after the newest entry, so
scrolling to it scrolls to the newest entry.

It does not. Two facts about this window meet badly there.

**Every entry ends with a line break.** The transcript is a paragraph per entry, and a paragraph in RichEdit ends
with `\par` — so once a message has been written the caret is not standing on the last word. It is standing on the
empty line *below* the last word.

**`ScrollToCaret` scrolls the caret's line into view.** RichEdit obliges, and brings that empty line to the bottom
of the box. Which is one line further down than the scroll bar is willing to go.

Measured, twenty-five entries deep in a room, at 96 dots to the inch:

| | distance of the newest line from the bottom of the box |
|:--|--:|
| after the append (`ScrollToCaret`) | **66 px** |
| after a hand scrolls to the bottom | **46 px** |

Twenty pixels, which is exactly one line of the transcript's text. The scrollbar's own range put the bottom at
position 901 and RichEdit's internal scroll at 900; the box can be told to sit at 901, and nothing a hand does can
leave it there. So the first wheel notch after a message re-quantises the view onto the scroll bar's bottom and the
words jump a line.

Two more things fall out of asking the caret instead of the scroll bar, both visible in the same table if you look
for them. `ScrollToCaret` scrolls to the **selection** — so with a paragraph highlighted part-way up a room, the
next message arriving scrolled the window to the highlight rather than to itself. And how far wrong it is scales
with the text: the jump is a line, and a line is bigger the further the screen is from 96 dots to the inch, so the
same window on a laptop at 150 % jumps thirty pixels.

## What it asks now

```csharp
SendMessage(rtbChat.Handle, WM_VSCROLL, (IntPtr)SB_BOTTOM, IntPtr.Zero);
```

`SB_BOTTOM` is the message a thumb dragged down sends, and the message a wheel sends when the view is already
there. Asking for the bottom that way cannot disagree with a hand, because it *is* what a hand gets — the same
code path deciding the same clamp. It also cannot be distracted by the selection, since it is not about the caret
at all, and it does not care whether the newest entry is a line of text, a two-hundred-pixel photograph or a file's
card: it is asked after the entry is written, whatever height the entry turned out to have.

`RichTextBox` has no "scroll to the bottom" of its own — `ScrollToCaret` is the only scroll it offers, which is why
the window ended up asking the wrong question. So it is one P/Invoke, sitting beside the one that hides the caret.

## What it does not fix, and was not asked to

The window still comes down for every incoming message, including when you have scrolled up to read something
older. That is a decision rather than a bug — a chat that stops following can leave you staring at last week
while a conversation happens — and it belongs to whether the transcript should notice that you scrolled away. It
is asked about on the checklist and answered in the code comment, not settled here.

## Held by

`TranscriptScrollTests`, on a window with twenty-five wrapped entries so the box actually scrolls (a fixture that
fits is a fixture where every assertion here is true of an empty window for the wrong reason):

- `ANewMessageLeavesTheViewWhereScrollingDownByHandLeavesIt`, and the same for a tall picture and for a file — the
  append's scroll and `SB_BOTTOM` must land within a pixel of each other. Fails on the old code by twenty.
- `TheNewestWordsAreInTheViewWhenTheyArrive` — the other half, without which the three above are satisfiable by a
  window that never scrolls at all.
- `WordsSomebodyHighlightedDoNotDecideWhereTheNextMessagePutsTheView` — the selection case, which is what
  `ScrollToCaret` is actually for.

Measured through `GetPositionFromCharIndex`, which reports where a character is in the box, rather than through
`GetScrollInfo`: the scroll bar's reported range and RichEdit's internal scroll disagree by a pixel on their own
account, and that pixel is not the fault being chased. The tolerance in the tests is two pixels for the same
reason — RichEdit re-measures a line after an inline picture settles into it, which is what a photo and a file's
card both are.

— *Files*: `UI/ChatForm.cs` (`ScrollToTheBottom`, the end of `Append`)
— *Tests*: `TranscriptScrollTests`
