# A frame is an answer somebody gives

Reported as three things about the chat window:

> - the amber Host pill is not level with the word Lantern beside it
> - the window cannot be dragged by its title band
> - the window cannot be resized

Two of them were one fault, and the fault was about *who is asked*.

## The answers were all correct and the window still could not be moved

The band is drawn here rather than by Windows, so the frame's behaviour was bought back message by message:
`WM_NCHITTEST` answers "caption" for the band and "left border", "bottom border" and so on for a six-dot ring at the
window's edge, and Windows gives dragging, Aero Snap, double-click-to-maximise and resize edges in return. There
were tests for those answers, and they all passed while the window sat still under a dragging pointer.

They passed because they asked the wrong window. Windows sends the question about a pixel to the window **under the
pointer**, and in this window that is never the form. Every part of the border belongs to a control, and a control
answers for its own client area unless it is told otherwise. These were found by walking the control tree for
anything with pixels in the outer six dots:

| Edge | What is standing there |
|:--|:--|
| left | `pnlRooms`, `pnlRoomHeader`, `lstRooms`, `lblRoomsHeader` |
| right | `pnlMembers`, `pnlMembersHeader`, `lstMembers`, `lblMembersHeader` |
| bottom | `statusStrip` |
| top | `menuStrip`, and the title band itself |
| between | `tableLayout`, which fills the middle and reaches all four edges |

Each of them said "this pixel is my client area" (`HTCLIENT`), and a window every one of whose edges has been spoken
for has nothing to grab. The title band, being a panel, answered the same way about its own middle — which is why
dragging did nothing: **Windows was never told the band was a caption**, even though the form would have said so if
anybody had asked it.

Measured on the band's own window, at a pixel in its middle:

| | answer |
|:--|--:|
| before | `1` (`HTCLIENT`) — the band keeps the pixel |
| after | `-2` (`HTTRANSPARENT`) — the band says the pixel is not its business |

and the form, asked the same pixel next, answers `2` (`HTCAPTION`). That is the whole of dragging.

## The rule, fitted once

`TitleChrome.EdgeRelay` is a `NativeWindow` that intercepts one message for one control: if the pixel being asked
about lies in the window's outer ring, answer `HTTRANSPARENT`, otherwise say nothing and let the control answer as it
likes. The title band gets one extra pixel-set — its own middle, because that is a caption and not content — and
keeps its three buttons, which stay buttons.

It is fitted to *every* control in the window rather than to a list of the ones at the edges:

- the rule is one rule, and it has to hold alike for a list box, a label, a menu strip and a panel;
- a control that stands nowhere near an edge simply is never asked to hand anything over;
- a list of edge controls is a list somebody has to keep current when the layout moves, and the failure when it
  goes stale is a window that cannot be resized — found by hand, explained by nobody.

Relays attach through `HandleCreated`, so a control whose window is made late is covered, and a control whose window
is remade is taken over again.

## What could not be tested, and why that is said out loud

The obvious test is a hand: put a pointer on the band, move it, and see whether the window comes. That cannot be done
in this session. A pointer injected with `mouse_event` reaches no window at all here — a band pointed at in that way
never reports a pointer-down, and a `WM_NCLBUTTONDOWN` with `HTCAPTION` moves nothing — which is the same class of
interference already recorded for `Pointer`, where a window belonging to another program owns pixels in the middle of
the screen.

So the test asks the two answers a drag is made of, of the two windows that give them, and says plainly that the hand
itself is not being rehearsed. If pointer injection ever works here, the test attempts the drag as well and fails if
the pointer reached the band but the window did not move.

## A box of words is not the ink of them

The crooked pill was not arithmetic in the wrong place; it was two different text engines each centring its own box.

- the name is set with `TextRenderer` (GDI), which is the right tool for words on a plain card;
- the word in the pill is set with `Graphics.DrawString` (GDI+) with grayscale antialiasing, because ClearType puts
  a red and blue cast on letters standing on a coloured ground (the same lesson the file card learnt, and in
  `the-new-style.md`);
- a line box carries leading above and below the letters, and GDI and GDI+ disagree about how much.

Centring each box in the 38-dot band therefore left the two words at different heights. Measured on the band as
painted, counting the rows that hold ink:

| | rows holding ink | middle |
|:--|:--|--:|
| "Lantern" | 16–26 | 21 |
| "Host" in the pill, before | 16–22 | **19** |
| "Host" in the pill, after | 18–24 | **21** |

So the band now measures the ink once per size and screen density (`MeasureInk`, on a scratch card the same colour as
the band) and places both the pill and the word in it from those rows, not from either box. Two words read as one
line only when their ink is level; a person does not see a box.

The test says both halves of that: the pill's box within two dots of the name's ink, and the pill's *word* within one
and a half.

## To check by hand

- Drag the band: the window comes. Double-click it: maximised, and no further than the taskbar allows. Drag any edge
  — including one under the room list, the members column or the status line — and the window resizes.
- Hover an edge: the pointer becomes a resize arrow before it becomes anything else.
- The Minimize / Maximize / Close buttons still take the pointer for themselves; the band's answer for their pixels is
  a client area, not a caption.
- The amber pill stands level with the program's name at 100% and at larger scales.
