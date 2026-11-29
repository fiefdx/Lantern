using System.Runtime.InteropServices;
using Lantern.Core;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// How a painted button answers a pointer, and how evenly its outline is drawn (v1.8).
/// </summary>
/// <remarks>
/// Two reports about the buttons that <see cref="DialogChrome.Round"/> paints: the hovered shadow is a square, and
/// the round part of the edge is a different colour or thickness from the straight parts. Neither is visible in a
/// property - a button asked what colour it is says "the paper it stands on", because the shape is painted over that
/// - so both are measured as pixels: what the corners hold while the pointer is on the button, and how much of the
/// stroke the darkest pixel around a corner carries compared with the darkest pixel on a side.
/// </remarks>
[Collection("One window at a time")]
public sealed class ButtonEdgesTests
{
    private const uint WmLButtonDown = 0x0201;

    private const uint WmLButtonUp = 0x0202;

    private const int MkLButton = 0x0001;

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    /// <summary>
    /// The pointer is answered inside the shape, not by lighting up the rectangle the shape sits in.
    /// </summary>
    [Fact]
    public void AHoveredButtonChangesItsShapeAndNotTheSquareAroundIt()
    {
        Sta.Run(() =>
        {
            using var dialog = new ConfirmDialog("Leave room", "Leave this chat?", "Leave room", destructive: false);

            Place(dialog);
            dialog.Show();
            Pump();

            Painting.AssertPointerAnswersInsideTheShape(
                (Button)Painting.Require(dialog, "btnCancel"),
                Palette.Paper,
                "the button that cancels a question");

            using var form = new HostForm(new FakeChatService("Haitao"));

            Place(form);
            form.Show();

            ((ListBox)Painting.Require(form, "lstRooms")).SelectedIndex = 0;
            Pump();

            Painting.AssertPointerAnswersInsideTheShape(
                (Button)Painting.Require(form, "btnSend"),
                Palette.Card,
                "the button that sends a message");

            Painting.AssertPointerAnswersInsideTheShape(
                (Button)Painting.Require(form, "btnNew"),
                Palette.Midnight,
                "the button that makes a room");

            form.Dispose();
            dialog.Dispose();
        });
    }

    /// <summary>
    /// An outlined button has no fill of its own, so the pointer is answered by its line getting heavier.
    /// </summary>
    /// <remarks>
    /// The obvious hover - darken what is inside - cannot work here. The surfaces an outline stands on are the
    /// palest things in the window, and darkening the inside far enough to be seen takes it past the weight of the
    /// hairline round it, so the shape loses the only edge it has at the moment the pointer arrives. Measured on the
    /// first attempt: the hover wash came out #E7E8EA and the outline #DDE3EA, and the round edge disappeared.
    /// </remarks>
    [Fact]
    public void AnOutlinedButtonWeightsItsLineWhenThePointerArrives()
    {
        Sta.Run(() =>
        {
            using var dialog = new ConfirmDialog("Leave room", "Leave this chat?", "Leave room", destructive: false);

            Place(dialog);
            dialog.Show();
            Pump();

            var button = (Button)Painting.Require(dialog, "btnCancel");

            var (resting, hovered) = Painting.RestAndHover(button);

            using (resting)
            using (hovered)
            {
                var middle = button.Width / 2;

                var atRest = resting.GetPixel(middle, 0);
                var awake = hovered.GetPixel(middle, 0);

                Assert.True(
                    Painting.Distance(atRest, awake) >= 100,
                    $"hovering {button.Text} does not weight its outline: along its top edge it is {Painting.Html(atRest)} at rest and {Painting.Html(awake)} under the pointer");

                Assert.True(
                    Painting.Ink(awake, Palette.Paper, Palette.Body) > Painting.Ink(atRest, Palette.Paper, Palette.Body),
                    $"hovering {button.Text} does not bring its outline nearer to the window's ink: {Painting.Html(atRest)} at rest, {Painting.Html(awake)} under the pointer");

                // The corner is still the surface, so the heavier line is still a round one.
                Assert.True(
                    Painting.Distance(hovered.GetPixel(0, 0), Palette.Paper) < 24,
                    $"the outline of {button.Text} stops being round when the pointer is over it: its top left corner is {Painting.Html(hovered.GetPixel(0, 0))} and the surface is {Painting.Html(Palette.Paper)}");
            }

            dialog.Dispose();
        });
    }

    /// <summary>
    /// Pressing a button moves the shape down, and leaves the surface outside it alone.
    /// </summary>
    /// <remarks>
    /// A mouse message is sent to the button's own handle rather than calling <c>PerformClick</c>: the state being
    /// measured is the one a pointer puts the control into, and the hold has to last while the pixels are read.
    /// </remarks>
    [Fact]
    public void APressedButtonGoesDownInsideItsShape()
    {
        Sta.Run(() =>
        {
            using var dialog = new ConfirmDialog("Delete room", "Delete room \"Lab 204\"?", "Delete room", destructive: true);

            Place(dialog);
            dialog.Show();
            Pump();

            var button = (Button)Painting.Require(dialog, "btnOk");

            using var resting = Painting.Painted(button);
            var centre = new Point(button.Width / 2, button.Height / 2);
            var before = resting.GetPixel(centre.X, centre.Y);

            var middle = (IntPtr)((centre.Y << 16) | (centre.X & 0xFFFF));

            SendMessage(button.Handle, WmLButtonDown, (IntPtr)MkLButton, middle);
            Pump();

            using var held = Painting.Painted(button, parkCursor: false);

            var after = held.GetPixel(centre.X, centre.Y);

            Assert.True(
                Painting.Distance(after, before) >= 8,
                $"pressing {button.Text} does not move its shape: the middle is {Painting.Html(before)} at rest and {Painting.Html(after)} under the button");

            foreach (var at in new[]
            {
                new Point(0, 0),
                new Point(button.Width - 1, 0),
                new Point(0, button.Height - 1),
                new Point(button.Width - 1, button.Height - 1),
            })
            {
                var seen = held.GetPixel(at.X, at.Y);

                Assert.True(
                    Painting.Same(seen, Palette.Paper),
                    $"pressing {button.Text} washes outside its shape: the corner at {at} is {Painting.Html(seen)}, not the footer's {Painting.Html(Palette.Paper)}");
            }

            SendMessage(button.Handle, WmLButtonUp, IntPtr.Zero, middle);
            Pump();

            dialog.Dispose();
        });
    }

    /// <summary>
    /// A shape's outline weighs the same where it turns as where it runs straight.
    /// </summary>
    [Fact]
    public void AnOutlineWeighsTheSameWhereItTurnsAsWhereItRunsStraight()
    {
        Sta.Run(() =>
        {
            using var dialog = new ConfirmDialog("New room", "Name the room.", "Create room", destructive: false);

            Place(dialog);
            dialog.Show();
            Pump();

            Painting.AssertEvenOutline(
                (Button)Painting.Require(dialog, "btnCancel"),
                Palette.Hairline,
                Palette.Paper,
                "the outlined button in a dialog footer");

            using var form = new StartupForm(new LoopbackTransportFactory());

            Place(form);
            form.Show();
            Pump();

            foreach (var name in new[] { "pnlNickname", "pnlHost", "pnlJoin" })
            {
                Painting.AssertEvenOutline(
                    Painting.Require(form, name),
                    Palette.Hairline,
                    Palette.Paper,
                    $"the {name} card on the start window");
            }

            Painting.AssertEvenOutline(
                (Button)Painting.Require(form, "btnScan"),
                Palette.Hairline,
                Palette.Card,
                "the outlined button inside a card");

            form.Dispose();
            dialog.Dispose();
        });
    }

    /// <summary>
    /// The focus cue turns with the shape it is drawn inside, at the same corner.
    /// </summary>
    /// <remarks>
    /// A ring drawn at half the button's height is a capsule inside a shape whose corners are 8: it curves out where
    /// the shape curves in, and the window has two round edges of different radii sitting a few pixels apart. Along
    /// the diagonal from a corner, the ring should follow the shape's edge closely rather than bow away from it.
    /// </remarks>
    [Fact]
    public void TheFocusRingTurnsWithTheShapeItIsDrawnIn()
    {
        Sta.Run(() =>
        {
            using var dialog = new ConfirmDialog("Delete room", "Delete room \"Lab 204\"?", "Delete room", destructive: true);

            Place(dialog);
            dialog.Show();
            Pump();

            var button = (Button)Painting.Require(dialog, "btnOk");

            // The dialog no longer chooses a button when it opens - see DialogStyleTests - so the focus this claim
            // needs is given on purpose. What is being asked is what a ring looks like when a button has the
            // keyboard, not whether a confirmation hands the keyboard to a button by itself.
            button.Focus();
            Pump();

            Assert.True(button.Focused, $"no focus ring is being drawn at all: {button.Text} is not the focused control");

            using var bitmap = Painting.Painted(button);

            var fill = Palette.Destructive;

            // A ring pixel: much lighter than the body of the button, with the body on both sides of it. That is
            // what separates the dotted ring from the shape's own edge, which is a lighter line too but has the
            // surface - not the body - on its other side.
            static int RingRow(Bitmap shot, int x, Color body, int height)
            {
                for (var y = 1; y < height - 1; y++)
                {
                    var seen = shot.GetPixel(x, y);

                    if (Painting.Distance(seen, body) < 120)
                    {
                        continue;
                    }

                    var above = shot.GetPixel(x, Math.Max(0, y - 2));
                    var below = shot.GetPixel(x, Math.Min(height - 1, y + 2));

                    if (Painting.Distance(above, body) <= 90 && Painting.Distance(below, body) <= 90)
                    {
                        return y;
                    }
                }

                return -1;
            }

            // The ring is dotted, so a single column may fall in a gap: a few columns either way, and the first
            // row where the ring does appear.
            static int RingRowNear(Bitmap shot, int from, int to, Color body, int height)
            {
                for (var x = from; x <= to; x++)
                {
                    var row = RingRow(shot, x, body, height);

                    if (row > 0)
                    {
                        return row;
                    }
                }

                return -1;
            }

            var atTheCorner = RingRowNear(bitmap, Painting.Corner, Painting.Corner + 4, fill, button.Height);
            var atTheMiddle = RingRowNear(bitmap, (button.Width / 2) - 2, (button.Width / 2) + 2, fill, button.Height);

            Assert.True(atTheCorner > 0, $"{button.Text} has no focus ring just inside its corner");
            Assert.True(atTheMiddle > 0, $"{button.Text} has no focus ring along its top edge");

            var bow = Math.Abs(atTheCorner - atTheMiddle);

            Assert.True(
                bow <= 1,
                $"the focus ring of {button.Text} bows away from the shape: it sits {atTheCorner}px below the top edge just after the corner and {atTheMiddle}px in the middle, so the ring turns at a different radius from the shape's {Painting.Corner}px");

            dialog.Dispose();
        });
    }

    private static void Place(Form form)
    {
        var work = Screen.PrimaryScreen!.WorkingArea;

        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(work.Left + 30, work.Top + 30);
    }

    private static void Pump()
    {
        for (var round = 0; round < 12; round++)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
    }
}
