using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Lantern.Core;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// The left column: a dark rail of rooms, with the room you are in picked out of it.
/// </summary>
/// <remarks>
/// <b>The mockup.</b> <c>docs/ui-design/Chat window — redesign@1x.png</c> draws the room list as something else
/// entirely: a Midnight column running the height of the window, its rooms listed in light ink, the chosen one a
/// rounded Harbor band with an amber "#" and white bold words. That is not decoration - it is how the picture says
/// "this column is the plumbing, that one is the conversation", and it is the single biggest difference between
/// the old three-identical-white-columns layout and the new one.
/// <para>
/// What the picture also draws, and this program has nothing to draw it with: a count on each room. Those digits
/// in the mockup are unread messages, and nothing in the domain counts messages that arrived in a room you are
/// not standing in. So there is no badge, rather than a badge that says nothing - recorded in
/// <c>docs/notes/the-new-style.md</c> with the other things the mockups ask for that are features, not styling.
/// </para>
/// </remarks>
[Collection("One window at a time")]
public class RoomRailTests
{
    /// <summary>How tall a row is, once the list is being drawn by hand.</summary>
    private const int RowHeight = 26;

    [Fact]
    public void TheRailIsDarkAndItIsFlushWithTheWindow()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));
            form.Show();

            // Midnight, and the header a step quieter than the rooms themselves: the mockup's "ROOMS" is a label
            // over a list, not a heading competing with the room names under it.
            AssertSame(Palette.Midnight, Ink(form, "pnlRooms").Back, "the rail");
            AssertSame(Palette.Midnight, Ink(form, "lstRooms").Back, "the list itself");
            AssertSame(Palette.Quiet, Ink(form, "lblRoomsHeader").Fore, "the Rooms header, on a dark surface");

            // Flush: the mockup's column touches the left, top and bottom of the window, and a column with three
            // pixels of paper around it is a card, which is the wrong thing for the plumbing to be.
            var rail = Control(form, "pnlRooms");
            var window = form.RectangleToScreen(form.ClientRectangle);
            var edge = OnScreen(rail);

            Assert.True(edge.Left == window.Left, $"the rail starts {edge.Left - window.Left} px in from the window's left edge");
            // Below the menu bar, and down to the top of the status strip: the rail is the full height of what is
            // left once the window has said its two standing lines.
            var menu = OnScreen(Control(form, "menuStrip"));

            Assert.True(edge.Top == menu.Bottom, $"the rail starts {edge.Top - menu.Bottom} px below the menu bar");

            var strip = OnScreen(Control(form, "statusStrip"));

            Assert.True(
                edge.Bottom == strip.Top,
                $"the rail stops {strip.Top - edge.Bottom} px above the status strip");

            form.Dispose();
        });
    }

    [Fact]
    public void TheChosenRoomIsAPartOfTheRailRatherThanABoxAroundSomeWords()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));
            form.Show();

            var rooms = (ListBox)Control(form, "lstRooms");

            // Drawn by hand, because a list drawn by Windows puts a square blue band behind the words, and the
            // mockup's band is a rounded one with an amber mark at its left edge.
            Assert.Equal(DrawMode.OwnerDrawFixed, rooms.DrawMode);
            Assert.True(rooms.ItemHeight >= RowHeight, $"a row is {rooms.ItemHeight} px tall; the mockup's has room for a word and a mark in it");

            // A window that has not entered a room has no chosen row - the rail is dark and every name is the
            // same ink - so "picked out" means something here rather than being a decoration that is always on.
            using var asItOpens = new Bitmap(rooms.Width, rooms.Height);
            rooms.DrawToBitmap(asItOpens, new Rectangle(0, 0, rooms.Width, rooms.Height));

            Assert.True(LongestRun(asItOpens, RowMiddle(rooms, 0), Palette.Harbor) <= 4, "a band is painted before any room is chosen");

            rooms.SelectedIndex = 0;

            using var shot = new Bitmap(rooms.Width, rooms.Height);
            rooms.DrawToBitmap(shot, new Rectangle(0, 0, rooms.Width, rooms.Height));

            var chosen = RowMiddle(rooms, 0);
            var other = RowMiddle(rooms, 1);

            // A band, not a scattering: measured as the longest unbroken stretch of Harbor across the row. This
            // is not pedantry - the anti-aliased edge of a light letter on a dark rail passes within a whisker of
            // Harbor, so a pixel count says "band" for ink alone. A band is wide, and only a band is wide.
            var across = LongestRun(shot, chosen, Palette.Harbor);
            var elsewhere = LongestRun(shot, other, Palette.Harbor);

            Assert.True(
                across > rooms.Width / 2,
                $"the chosen row's band is {across} px across a list {rooms.Width} px wide");

            Assert.True(elsewhere <= 4, $"the row that is not chosen has a {elsewhere} px band of Harbor in it");

            // The amber mark belongs to the chosen row only: in the mockup the "#" of the room you are in is the
            // accent, and every other room's is grey like its name.
            Assert.True(Count(shot, chosen, Palette.LanternAmber) > 8, "the chosen row has no amber mark at its left edge");
            Assert.True(Count(shot, other, Palette.LanternAmber) == 0, "a room you are not in has an amber mark, which is the mark that means chosen");

            // And the words are still the point: light ink on the dark rail, and whiter still on the chosen row.
            // Measured as "how much of this row is brighter than the rail", not as a count of the ink's exact
            // colour: text is drawn with subpixel colour fringes, so the pixels of a letter are not the colour the
            // code asked for, and a test that compared channels would be reading the rasteriser.
            Assert.True(Lit(shot, other, 120) > 60, "the name of an unchosen room is barely drawn");
            Assert.True(Lit(shot, chosen, 190) > 40, "the name of the chosen room is not drawn in white bold");

            form.Dispose();
        });
    }

    /// <summary>The room list still says which room is which, after all the painting.</summary>
    [Fact]
    public void PaintingTheRowsByHandHasNotLostTheRooms()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);
            form.Show();

            var rooms = (ListBox)Control(form, "lstRooms");

            Assert.Equal(3, rooms.Items.Count);
            Assert.Equal("Room 1", rooms.Items[0].ToString());

            // Picking a row still picks the room, not the pixels: a row is a Room, and that is what the rest of
            // the window acts on.
            rooms.SelectedIndex = 2;
            Assert.Equal("Room 3", rooms.SelectedItem!.ToString());

            // A room added while the window is open appears in the rail, drawn like the others.
            service.CreateRoomAsync("Field trip").GetAwaiter().GetResult();

            Assert.Equal(4, rooms.Items.Count);
            Assert.Contains("Field trip", rooms.Items.Cast<object>().Select(row => row.ToString()));

            form.Dispose();
        });
    }

    /// <summary>
    /// The buttons in the top of the rail are where a pointer can reach them.
    /// </summary>
    /// <remarks>
    /// <b>This one was written after the fix, not before it.</b> The room buttons - the host's New and Delete,
    /// the client's Leave - were anchored to the right edge of a header strip whose width they were pinned past,
    /// so they sat outside the strip they belonged to: created, enabled, reachable from the Edit menu and from
    /// Ctrl+N and Ctrl+D, and not one pixel of them on the screen. Four tests asked whether they existed and none
    /// asked whether they could be seen, which is the difference a suite can keep missing until a mockup with a
    /// "+" drawn in that corner turns up. So the assertion is the one that would have failed: the button is inside
    /// the strip, and a click at the middle of it lands on it.
    /// </remarks>
    [Fact]
    public void TheButtonsAtTheTopOfTheRailCanBePointedAt()
    {
        Sta.Run(() =>
        {
            Check(new HostForm(new FakeChatService("Haitao")), "btnNew", "btnDelete");
            Check(new ClientForm(new FakeChatService("Haitao")), "btnLeave");
        });
    }

    private static void Check(Form form, params string[] names)
    {
        using (form)
        {
            form.TopMost = true;
            form.Show();
            form.BringToFront();
            form.Activate();

            // Let the layout finish. A form that has just been shown has not been through a layout pass yet, and
            // reading bounds before it says things like "the button sits 84 px to the left of its own container" -
            // which is a fault of the test, not of the window.
            for (var i = 0; i < 20; i++)
            {
                Application.DoEvents();
                Thread.Sleep(10);
            }

            var strip = Control(form, "pnlRoomActions");
            var stripOnScreen = OnScreen(strip);

            foreach (var name in names)
            {
                var button = (Button)Control(form, name);
                var onScreen = OnScreen(button);

                Assert.True(button.Visible, $"{name} is not visible at all");
                Assert.True(
                    stripOnScreen.Contains(onScreen),
                    $"{name} is at x={onScreen.Left}..{onScreen.Right}, outside its strip at {stripOnScreen.Left}..{stripOnScreen.Right}");

                var centre = new Point((onScreen.Left + onScreen.Right) / 2, (onScreen.Top + onScreen.Bottom) / 2);
                var hit = WindowFromPoint(new POINT(centre.X, centre.Y));

                Assert.True(
                    hit == button.Handle,
                    $"a click at the middle of {name} lands on window {hit}, not on the button ({button.Handle})");
            }

            form.Hide();
        }
    }

    [DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(POINT pt);

    /// <summary>A point in screen coordinates, as Windows asks for it - by value, in the order the fields are named.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private readonly struct POINT(int x, int y)
    {
        private readonly int x = x;
        private readonly int y = y;
    }

    /// <summary>
    /// A control's outer rectangle on the screen. Its <c>Bounds</c> are in its <em>parent's</em> coordinates, so
    /// they are mapped by the parent - mapping them by the control itself counts the control's own offset twice,
    /// and a test that does that has measured a window that does not exist.
    /// </summary>
    private static Rectangle OnScreen(Control control)
        => control.Parent!.RectangleToScreen(control.Bounds);

    // ------------------------------------------------------------------ helpers

    /// <summary>The middle band of a row, inside the rounded one, where the words and the mark are.</summary>
    private static Rectangle RowMiddle(ListBox rooms, int index)
        => new(2, (index * rooms.ItemHeight) + 2, rooms.Width - 6, rooms.ItemHeight - 4);

    /// <summary>
    /// The longest unbroken stretch of this colour across any row of the area. A band is wide; a stray mixed
    /// pixel from anti-aliasing is one pixel wide.
    /// </summary>
    private static int LongestRun(Bitmap shot, Rectangle area, Color colour)
    {
        var best = 0;

        for (var y = area.Top; y < area.Bottom; y++)
        {
            var run = 0;

            for (var x = area.Left; x < area.Right; x++)
            {
                run = Close(shot.GetPixel(x, y), colour) ? run + 1 : 0;
                best = Math.Max(best, run);
            }
        }

        return best;
    }

    /// <summary>How many pixels of an area are at least this bright - which is how "a word is drawn here" is asked.</summary>
    private static int Lit(Bitmap shot, Rectangle area, int brightness)
    {
        var lit = 0;

        for (var y = area.Top; y < area.Bottom; y++)
        {
            for (var x = area.Left; x < area.Right; x++)
            {
                if (shot.GetPixel(x, y).G >= brightness)
                {
                    lit++;
                }
            }
        }

        return lit;
    }

    private static int Count(Bitmap shot, Rectangle area, Color colour)
    {
        var matching = 0;

        for (var y = area.Top; y < area.Bottom; y++)
        {
            for (var x = area.Left; x < area.Right; x++)
            {
                if (Close(shot.GetPixel(x, y), colour))
                {
                    matching++;
                }
            }
        }

        return matching;
    }

    /// <summary>
    /// Close enough to be the same colour. Anti-aliased text and rounded corners produce every mixture between
    /// the ink and the surface it sits on, so a test that demanded exact equality would only be testing the
    /// rasteriser - while still telling us whether the ink is there at all.
    /// </summary>
    private static bool Close(Color actual, Color wanted)
        => Math.Abs(actual.R - wanted.R) <= 24
            && Math.Abs(actual.G - wanted.G) <= 24
            && Math.Abs(actual.B - wanted.B) <= 24;

    private static void AssertSame(Color expected, Color actual, string what)
        => Assert.True(
            expected.ToArgb() == actual.ToArgb(),
            $"{what} is #{actual.ToArgb() & 0xFFFFFF:X6}, the mockup says #{expected.ToArgb() & 0xFFFFFF:X6}");

    private static Paint Ink(Control parent, string name)
    {
        var control = Control(parent, name);

        return new Paint(control.BackColor, control.ForeColor);
    }

    private static Control Control(Control parent, string name)
    {
        foreach (var child in parent.Controls)
        {
            if (child is not Control control)
            {
                continue;
            }

            if (control.Name == name)
            {
                return control;
            }

            var deeper = SomewhereIn(control, name);

            if (deeper is not null)
            {
                return deeper;
            }
        }

        throw new Xunit.Sdk.XunitException($"nothing named {name} in a window called {parent.Name}");
    }

    private static Control? SomewhereIn(Control parent, string name)
    {
        try
        {
            return Control(parent, name);
        }
        catch (Xunit.Sdk.XunitException)
        {
            return null;
        }
    }

    private readonly record struct Paint(Color Back, Color Fore);
}
