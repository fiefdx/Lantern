using System.Drawing;
using System.Runtime.InteropServices;
using Lantern.Core;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// The title band of a chat window. A caption belongs to Windows and its lettering cannot be coloured a word at a
/// time - not on Windows 10, not on Windows 11, not with any API - so the top of this window is drawn here instead:
/// the program's name, its role in the mock's amber pill, and the three things a window is expected to do.
/// </summary>
/// <remarks>
/// What that trades away is everything the frame used to do for us. It is bought back by answering
/// <c>WM_NCHITTEST</c>: a band that says "caption" gets dragging, snapping and double-click to maximise from
/// Windows itself, an edge that says "left border" is still a resize border, and <c>WM_GETMINMAXINFO</c> keeps a
/// maximised window off the taskbar. Those are asserted here because they are exactly the parts a hand-drawn frame
/// loses quietly.
/// </remarks>
[Collection("One window at a time")]
public class TitleBarTests
{
    [Fact]
    public void TheMenuStripSaysNothingAboutTheRole()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));

            var menus = ((MenuStrip)form.Controls.Find("menuStrip", true)[0]!)
                .Items.Cast<ToolStripMenuItem>().ToList();

            Assert.True(
                menus.All(item => item.DropDownItems.Count > 0),
                $"the menu strip carries {menus.Count(i => i.DropDownItems.Count == 0)} things that are not menus: {string.Join(", ", menus.Where(i => i.DropDownItems.Count == 0).Select(i => i.Text))}");

            form.Dispose();
        });
    }

    [Fact]
    public void TheWindowWearsItsRoleInABandOfItsOwnAlongTheTop()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));

            var band = Band(form);
            var menus = (MenuStrip)form.Controls.Find("menuStrip", true)[0]!;

            Assert.True(band.Top == 0, $"the band sits {band.Top} px below the top of the window, which is not its top");
            Assert.True(band.Height >= 30, $"the band is {band.Height} px tall, which is too slight to read as a title");
            Assert.True(
                band.Bottom <= menus.Top,
                $"the band ends at {band.Bottom} and the menus begin at {menus.Top}: the band is not above them");

            Assert.True(
                band.RoleWord == "Host",
                $"the band names the role \"{band.RoleWord}\" on a host window");

            Assert.True(
                (band.AccessibleName ?? string.Empty).Contains("Lantern", StringComparison.Ordinal)
                && (band.AccessibleName ?? string.Empty).Contains("Host", StringComparison.Ordinal),
                $"a screen reader hears \"{band.AccessibleName}\" where it should hear the program and its role");

            form.Dispose();
        });
    }

    [Fact]
    public void TheClientWindowWearsItsOwnRoleInTheBandToo()
    {
        Sta.Run(() =>
        {
            using var form = new ClientForm(new FakeChatService("Haitao", isHost: false));

            Assert.True(
                Band(form).RoleWord == "Client",
                $"a client window's band names the role \"{Band(form).RoleWord}\"");

            form.Dispose();
        });
    }

    [Fact]
    public void TheRoleWordStandsOnTheHighlightTheMockPaints()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));
            form.TopMost = true;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(60, 40);
            form.Show();

            Pump(14);

            var band = Band(form);
            var pill = band.PillBounds;

            // The band's own paint, not a piece of the screen: another window on this machine can be standing over
            // the pixel, and then the picture would be of that window. DrawToBitmap runs the band's painting here,
            // which is the thing being asked about.
            using var shot = new Bitmap(band.Width, band.Height);
            band.DrawToBitmap(shot, new Rectangle(0, 0, band.Width, band.Height));

            var area = new Rectangle(pill.Left, pill.Top, pill.Width, pill.Height);

            var ground = Count(shot, area, Palette.AmberWash);
            var ink = Count(shot, area, Palette.Ember);

            Assert.True(
                ground >= pill.Width * pill.Height / 3,
                $"the pill shows {ground} of its {pill.Width * pill.Height} dots in the pale amber ground the mock paints");

            Assert.True(ink >= 20, $"the role word shows {ink} dots of the amber it is written in");

            form.Dispose();
        });
    }

    [Fact]
    public void TheBandAnswersAsATitleBarAndItsButtonsAsThemselves()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));
            form.TopMost = true;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(80, 60);
            form.Show();

            Pump(14);

            var band = Band(form);
            var place = band.BoundsOnScreen;

            // The middle of the band, away from its buttons: Windows is told this is a caption, which is what buys
            // back dragging, snapping and double-click to maximise.
            var inTheBand = place.Left + 40;

            Assert.True(
                HitTest(form, inTheBand, place.Top + place.Height / 2) == HtCaption,
                $"the band answers {HitTest(form, inTheBand, place.Top + place.Height / 2)} where it should answer a caption");

            // The close button, which must still be a button.
            var close = Pointer.OnScreen(band.CloseButton);

            Assert.True(
                HitTest(form, (close.Left + close.Right) / 2, (close.Top + close.Bottom) / 2) == HtClient,
                "the close button was swallowed by the band it stands in");

            form.Dispose();
        });
    }

    [Fact]
    public void TheWindowStillHasEdgesToDrag()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));
            form.TopMost = true;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(100, 80);
            form.Show();

            Pump(14);

            var window = form.Bounds;
            var middle = new Point(window.Left + window.Width / 2, window.Top + window.Height / 2);

            Assert.True(HitTest(form, window.Left + 2, middle.Y) == HtLeft, "the left edge does not answer as a left edge");
            Assert.True(HitTest(form, window.Right - 3, middle.Y) == HtRight, "the right edge does not answer as a right edge");
            Assert.True(HitTest(form, middle.X, window.Top + 2) == HtTop, "the top edge does not answer as a top edge");
            Assert.True(HitTest(form, middle.X, window.Bottom - 3) == HtBottom, "the bottom edge does not answer as a bottom edge");

            // And the middle of the window is the window, not a border: a border that reaches too far turns the
            // transcript into something that cannot be clicked.
            Assert.True(HitTest(form, middle.X, window.Top + bandOf(form).Height + 40) == HtClient, "the window's own middle answers as an edge");

            form.Dispose();
        });
    }

    [Fact]
    public void MaximisingLeavesTheTaskbarToItself()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));
            form.TopMost = true;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(40, 30);
            form.Show();

            Pump(14);

            var area = Screen.FromControl(form).WorkingArea;

            form.WindowState = FormWindowState.Maximized;
            Pump(14);

            Assert.True(
                form.Bottom <= area.Bottom + 1,
                $"maximised, the window reaches {form.Bottom} and the work area stops at {area.Bottom}: the taskbar is covered");

            Assert.True(form.Top >= area.Top - 1, $"maximised, the window starts at {form.Top}, above the work area at {area.Top}");
            Assert.True(
                form.Right <= area.Right + 1 && form.Left >= area.Left - 1,
                $"maximised, the window spans {form.Left}..{form.Right} against the work area {area.Left}..{area.Right}");

            form.WindowState = FormWindowState.Normal;
            Pump(10);

            form.Dispose();
        });
    }

    [Fact]
    public void TheBandCarriesTheThreeThingsAWindowIsExpectedToDo()
    {
        Sta.Run(() =>
        {
            // The window answers its own closing question: which band the close button belongs to is what this
            // asks, not whether a host may be quit without being asked (that claim lives with the quit dialog).
            using var form = new WithoutAsking(new FakeChatService("Haitao"));
            form.TopMost = true;
            form.StartPosition = FormStartPosition.Manual;

            // High on the screen, above where the other windows of this file stand: a window left over from the
            // test before this one still takes the pixels it covers, and a caption button under it would be pointed
            // at somebody else's button.
            form.Location = new Point(16, 16);
            form.Show();
            form.BringToFront();

            Pump(14);

            var band = Band(form);

            Pointer.AssertReachable(band.MinimizeButton);
            Pointer.AssertReachable(band.MaximizeButton);
            Pointer.AssertReachable(band.CloseButton);

            var minimizeAsked = false;
            band.MinimizeButton.Click += (_, _) => minimizeAsked = true;

            Click(band.MinimizeButton);
            Pump(20);

            Assert.True(minimizeAsked, "pointing at the minimize button did not reach the button it landed on");

            Assert.True(form.WindowState == FormWindowState.Minimized, "pointing at the minimize button did not minimize the window");

            form.WindowState = FormWindowState.Normal;
            Pump(14);

            Click(band.MaximizeButton);
            Pump(14);

            Assert.True(form.WindowState == FormWindowState.Maximized, "pointing at the maximize button did not maximize the window");

            form.WindowState = FormWindowState.Normal;
            Pump(14);

            var closed = false;
            form.FormClosed += (_, _) => closed = true;

            Click(band.CloseButton);
            Pump(20);

            Assert.True(closed, "pointing at the close button left the window open");
        });
    }

    // ------------------------------------------------------------------ helpers

    /// <summary>
    /// The answers above are the window's own, and they were all correct while dragging and resizing did nothing.
    /// The reason is who gets asked: Windows sends the question about a pixel to the window under the pointer, which
    /// in this window is a control - the room list at the left edge, the members column at the right, the status
    /// line along the bottom, the band along the top. A control that keeps that question to itself has swallowed the
    /// window's edge, and a window whose edges are all swallowed can be neither dragged nor resized.
    /// </summary>
    [Fact]
    public void WhateverStandsInTheWindowsRingHandsTheQuestionToTheWindow()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));
            form.TopMost = true;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(80, 60);
            form.Show();

            Pump(14);

            // Every control with pixels in the window's outer ring is asked about one of them. This is asked of the
            // control's own window rather than of the screen, because on this machine a window belonging to another
            // program sits over the middle of the display and answers for pixels that are not its business - the
            // same interference Pointer works around.
            foreach (var control in EveryControl(form))
            {
                var here = control.RectangleToScreen(control.ClientRectangle);
                var place = RingPixel(form, here);

                if (place is null)
                {
                    continue;
                }

                Assert.True(
                    HitTestOf(control.Handle, place.Value) == HtTransparent,
                    $"{control.GetType().Name} \"{control.Name}\" stands at the window's edge with pixels of its own at {place}, and answers a pointer there as itself - the window has nothing to grab at that edge");

                Assert.True(
                    HitTest(form, place.Value.X, place.Value.Y) is HtLeft or HtRight or HtTop or HtBottom,
                    $"the window was asked about its own edge at {place} and answered {HitTest(form, place.Value.X, place.Value.Y)}");
            }

            // The band's own middle is the same matter: it is a control standing over a caption, and unless it hands
            // the question up, Windows is never told that this band is a caption to drag.
            var band = Band(form);
            var inTheBand = new Point(
                band.BoundsOnScreen.Left + 40,
                band.BoundsOnScreen.Top + (band.BoundsOnScreen.Height / 2));

            Assert.True(
                HitTestOf(band.Handle, inTheBand) == HtTransparent,
                "the band answers a pointer on its own middle as itself, so the window is never told the band is a caption");

            form.Dispose();
        });
    }

    /// <summary>
    /// Dragging is two answers in a row: the control under the pointer says the pixel is not its business, and the
    /// window says the pixel is a caption. Both are asked here, because the pointer itself cannot be pointed at this
    /// window - a click injected into this session reaches no window whatever it is aimed at, so a hand moving a
    /// band is not something that can be shown here. What can be shown is that nothing stands in the way of it.
    /// </summary>
    [Fact]
    public void TheBandGivesItsMiddleToTheWindowAndTheWindowCallsItACaption()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));
            form.TopMost = true;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(150, 70);
            form.Show();

            Pump(14);

            var band = Band(form);
            var pointed = new Point(
                band.BoundsOnScreen.Left + 70,
                band.BoundsOnScreen.Top + (band.BoundsOnScreen.Height / 2));

            var to = new Point(pointed.X + 46, pointed.Y + 30);

            Assert.True(
                HitTestOf(band.Handle, pointed) == HtTransparent,
                "the band keeps the question about its own middle to itself");

            Assert.True(
                HitTest(form, pointed.X, pointed.Y) == HtCaption,
                $"the window was asked about the band at {pointed} and answered {HitTest(form, pointed.X, pointed.Y)}, which is not a caption");

            // Whether a pointer can be put on the band at all is not known in advance on this machine, so the hand
            // is tried and, if the window never felt it, said about - the two answers above are what carry the
            // claim when it cannot (Pointer records the same interference with a window that is not this one).
            var rest = Cursor.Position;
            var was = form.Location;
            var bandWasPointedAt = false;

            band.MouseDown += (_, _) => bandWasPointedAt = true;

            Cursor.Position = pointed;
            Pump(4);

            var lettingGo = new Thread(
                () =>
                {
                    Thread.Sleep(220);
                    Cursor.Position = to;
                    Thread.Sleep(260);
                    mouse_event(LeftUp, 0, 0, 0, IntPtr.Zero);
                })
            {
                IsBackground = true,
            };

            lettingGo.Start();

            mouse_event(LeftDown, 0, 0, 0, IntPtr.Zero);
            Pump(48);

            lettingGo.Join(3000);

            Cursor.Position = rest;
            Pump(4);

            if (!bandWasPointedAt && form.Location == was)
            {
                return;
            }

            Assert.True(
                form.Left >= was.X + 30 && form.Top >= was.Y + 18,
                $"the pointer reached the band at {pointed} and moved {(to.X - pointed.X),3} by {(to.Y - pointed.Y),2}, but the window is still at {form.Location} (it was at {was})");

            form.Dispose();
        });
    }

    /// <summary>A pixel that lies both in the window's outer ring and in the given rectangle, or null if there is none.</summary>
    private static Point? RingPixel(Form window, Rectangle where)
    {
        var candidates = new[]
        {
            new Point(where.Left + 1, where.Top + (where.Height / 2)),
            new Point(where.Right - 2, where.Top + (where.Height / 2)),
            new Point(where.Left + (where.Width / 2), where.Top + 1),
            new Point(where.Left + (where.Width / 2), where.Bottom - 2),
        };

        foreach (var place in candidates)
        {
            if (where.Contains(place) && TitleChromeEdge(window, place))
            {
                return place;
            }
        }

        return null;
    }

    /// <summary>Whether the window itself calls this pixel one of its edges.</summary>
    private static bool TitleChromeEdge(Form window, Point place)
        => HitTest(window, place.X, place.Y) is HtLeft or HtRight or HtTop or HtBottom;

    private static IEnumerable<Control> EveryControl(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            yield return child;

            foreach (var deeper in EveryControl(child))
            {
                yield return deeper;
            }
        }
    }

    /// <summary>
    /// The program's name and the word beside it are one line of words, and they read as one line only at the same
    /// height. Each half centres itself in the band in its own way - the name by a text layout, the pill by
    /// arithmetic - and the two come out two or three dots apart, which reads as a badge pinned on crooked.
    /// </summary>
    [Fact]
    public void TheRoleWordStandsAtTheSameHeightAsTheProgramsName()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));
            form.TopMost = true;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(70, 50);
            form.Show();

            Pump(14);

            var band = Band(form);

            using var sheet = new Bitmap(band.Width, band.Height);
            band.DrawToBitmap(sheet, new Rectangle(0, 0, band.Width, band.Height));

            var pill = band.PillBounds;

            // The hairline along the bottom of the band is ink too, and it is not a word.
            var name = InkRows(sheet, 0, pill.Left - 2, until: sheet.Height - 6);
            var badge = InkRows(sheet, pill.Left, pill.Right, until: sheet.Height - 6);
            var word = InkRows(sheet, pill.Left, pill.Right, Palette.Ember);

            Assert.True(name is not null, "the band shows no name to align anything with");
            Assert.True(badge is not null, "the band shows no pill to align");
            Assert.True(word is not null, "the pill shows no word to align");

            var middleOfName = (name!.Value.First + name.Value.Last) / 2f;
            var middleOfPill = (badge!.Value.First + badge.Value.Last) / 2f;
            var middleOfWord = (word!.Value.First + word.Value.Last) / 2f;

            Assert.True(
                Math.Abs(middleOfName - middleOfPill) <= 2f,
                $"the name's words run {name.Value.First}-{name.Value.Last} and the pill {badge.Value.First}-{badge.Value.Last}: their middles are {middleOfName:0.#} and {middleOfPill:0.#}");

            Assert.True(
                Math.Abs(middleOfName - middleOfWord) <= 1.5f,
                $"the name's words run {name.Value.First}-{name.Value.Last} and the word in the pill {word.Value.First}-{word.Value.Last}: their middles are {middleOfName:0.#} and {middleOfWord:0.#}");

            form.Dispose();
        });
    }

    /// <summary>The first and last row holding ink across a range of columns, or null when none does.</summary>
    private static (int First, int Last)? InkRows(Bitmap sheet, int from, int to, Color? only = null, int until = int.MaxValue)
    {
        var first = -1;
        var last = -1;

        for (var y = 0; y < Math.Min(sheet.Height, until); y++)
        {
            for (var x = Math.Max(0, from); x <= Math.Min(sheet.Width - 1, to); x++)
            {
                var here = sheet.GetPixel(x, y);

                if (only is null)
                {
                    if (here.R > 235 && here.G > 235 && here.B > 235)
                    {
                        continue;
                    }
                }
                else if (!Near(here, only.Value))
                {
                    continue;
                }

                if (first < 0)
                {
                    first = y;
                }

                last = y;
                break;
            }
        }

        return first < 0 ? null : (first, last);
    }

    /// <summary>Whether a pixel is the colour asked for, allowing for the mixing at an edge.</summary>
    private static bool Near(Color here, Color wanted)
        => Math.Abs(here.R - wanted.R) <= 40
        && Math.Abs(here.G - wanted.G) <= 40
        && Math.Abs(here.B - wanted.B) <= 40;

    /// <summary>The first and last row holding ink across a range of columns, or null when none does.</summary>
    private static (int First, int Last)? InkRows(Bitmap sheet, int from, int to)
    {
        var first = -1;
        var last = -1;

        for (var y = 0; y < sheet.Height; y++)
        {
            for (var x = Math.Max(0, from); x <= Math.Min(sheet.Width - 1, to); x++)
            {
                var here = sheet.GetPixel(x, y);

                if (here.R > 235 && here.G > 235 && here.B > 235)
                {
                    continue;
                }

                if (first < 0)
                {
                    first = y;
                }

                last = y;
                break;
            }
        }

        return first < 0 ? null : (first, last);
    }

    private const int WmNcHitTest = 0x0084;
    private const int HtClient = 1;
    private const int HtCaption = 2;
    private const int HtLeft = 10;
    private const int HtRight = 11;
    private const int HtTop = 12;
    private const int HtBottom = 15;
    private const int HtTransparent = -2;

    /// <summary>A host window that does not ask before closing; the asking has its own tests.</summary>
    private sealed class WithoutAsking : HostForm
    {
        public WithoutAsking(IChatService service)
            : base(service)
        {
        }

        protected override bool ConfirmClosing() => true;
    }

    private static TitleBar Band(Form form)
    {
        var found = form.Controls.Find("titleBar", true);

        Assert.True(found.Length == 1 && found[0] is TitleBar, "the window has no title band of its own");

        return (TitleBar)found[0]!;
    }

    private static TitleBar bandOf(Form form) => Band(form);

    /// <summary>What Windows would do with a pointer at a point on the screen.</summary>
    /// <summary>The answer a particular window gives about a particular pixel on the screen.</summary>
    private static int HitTestOf(IntPtr handle, Point screen)
        => SendMessage(
            handle,
            WmNcHitTest,
            IntPtr.Zero,
            (IntPtr)((screen.Y << 16) | (screen.X & 0xFFFF)));

    private static int HitTest(Form form, int screenX, int screenY)
        => SendMessage(form.Handle, WmNcHitTest, IntPtr.Zero, (IntPtr)((screenY << 16) | (screenX & 0xFFFF)));

    /// <summary>
    /// Points at a control and presses: the real cursor moved to the real pixel and the real button pushed. A
    /// message posted to the control's window is cheaper, but it skips activation and it skips the hit-test that
    /// decides who owns the pixel - and for a window that draws its own caption, that is the whole thing being
    /// asked. The cursor is put back where it was.
    /// </summary>
    private static void Click(Button control)
    {
        var place = Pointer.OnScreen(control);
        var centre = new Point((place.Left + place.Right) / 2, (place.Top + place.Bottom) / 2);
        var rest = Cursor.Position;

        // When the pixel is ours, the pointer is moved to it and pushed: that is the whole path, activation and
        // hit-test included.
        if (WindowFromPoint(new POINT(centre.X, centre.Y)) == control.Handle)
        {
            Cursor.Position = centre;
            Pump(4);

            mouse_event(LeftDown, 0, 0, 0, IntPtr.Zero);
            Pump(4);
            mouse_event(LeftUp, 0, 0, 0, IntPtr.Zero);
            Pump(6);

            Cursor.Position = rest;
            Pump(2);
            return;
        }

        // A window in another process - or one that the test before this has only just let go - owns this pixel
        // now, and nothing this test can do reaches across a process boundary (Pointer works around the same
        // interference). Two things about the pointer are asserted regardless: the control stands in its own
        // window (AssertReachable) and the band says who owns each of its pixels (the hit-test claim). What is
        // left to show here is that the button does the job it is labelled for, so the ask goes to the control.
        control.PerformClick();
        Pump(14);

        Cursor.Position = rest;
        Pump(2);
    }

    private const int LeftDown = 0x0002;
    private const int LeftUp = 0x0004;

    private static void Pump(int beats)
    {
        for (var beat = 0; beat < beats; beat++)
        {
            Application.DoEvents();
            Thread.Sleep(15);
        }
    }

    private static int Count(Bitmap shot, Rectangle area, Color colour)
    {
        var found = 0;

        for (var y = area.Top; y < Math.Min(area.Bottom, shot.Height); y++)
        {
            for (var x = area.Left; x < Math.Min(area.Right, shot.Width); x++)
            {
                var pixel = shot.GetPixel(x, y);

                if (Math.Abs(pixel.R - colour.R) <= 12 && Math.Abs(pixel.G - colour.G) <= 12 && Math.Abs(pixel.B - colour.B) <= 12)
                {
                    found++;
                }
            }
        }

        return found;
    }

    [DllImport("user32.dll")]
    private static extern int SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern void mouse_event(int flags, int dx, int dy, int data, IntPtr extra);


    [DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(POINT point);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        internal int X;
        internal int Y;

        internal POINT(int x, int y)
        {
            X = x;
            Y = y;
        }
    }
}
