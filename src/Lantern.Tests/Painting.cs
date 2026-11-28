using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// What a control was actually painted with, rather than what its properties say it should be painted with.
/// </summary>
/// <remarks>
/// A rounded button cannot be checked by reading <see cref="Button.BackColor"/>: in the new style a button's own
/// background is the surface it stands on, and the shape is a path painted over it. So the questions - is the
/// corner the rail or is it the button, does the edge curve, does it blend - are asked of the pixels the window
/// drew. <see cref="Control.DrawToBitmap"/> is enough for a button: unlike a rich text box, a button paints its
/// own surface into the bitmap it is given, and the corners of a card are the panel's paint rather than anybody's
/// glyphs.
/// </remarks>
internal static class Painting
{
    private const uint WmMouseMove = 0x0200;

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    /// <summary>How far apart two colours may be and still be called the same one, allowing for anti-aliasing.</summary>
    private const int Tolerance = 10;

    /// <summary>The corner radius every card and button in the new style is drawn with.</summary>
    internal static int Corner => Lantern.UI.DialogChrome.Corner;

    /// <summary>The control a window was built with, by the name the designer gave it.</summary>
    internal static Control Require(Control parent, string name)
    {
        foreach (Control child in parent.Controls)
        {
            if (child.Name == name)
            {
                return child;
            }

            var deeper = Require(child, name);

            if (deeper != child)
            {
                return deeper;
            }
        }

        return parent;
    }

    internal static Bitmap Painted(Control control)
        => Painted(control, parkCursor: true);

    /// <param name="parkCursor">false to draw the control exactly as the pointer is now - which is how a hovered
    /// button is looked at, and the reason the parking is a choice rather than always done.</param>
    internal static Bitmap Painted(Control control, bool parkCursor)
    {
        // A control under the pointer is drawn as a control under the pointer - raised, hovered, one colour rather
        // than another. Where the pointer happens to be is not what most of these questions are about, so it is
        // parked in the corner of the working area and the window is given a moment to notice.
        if (parkCursor)
        {
            var area = Screen.PrimaryScreen!.WorkingArea;
            Cursor.Position = new Point(area.Right - 4, area.Bottom - 4);

            for (var round = 0; round < 6; round++)
            {
                Application.DoEvents();
                Thread.Sleep(10);
            }
        }

        var bitmap = new Bitmap(control.Width, control.Height);

        control.DrawToBitmap(bitmap, new Rectangle(0, 0, control.Width, control.Height));

        return bitmap;
    }

    internal static bool Same(Color seen, Color wanted)
        => Math.Abs(seen.R - wanted.R) <= Tolerance
            && Math.Abs(seen.G - wanted.G) <= Tolerance
            && Math.Abs(seen.B - wanted.B) <= Tolerance;

    internal static string Html(Color colour) => $"#{colour.R:x2}{colour.G:x2}{colour.B:x2}";

    /// <summary>
    /// The colour a control's shape is filled with: the commonest one inside its own outline.
    /// </summary>
    /// <remarks>
    /// Not the colour of the middle pixel, because the middle is where the word is. A button that says Send is a
    /// shape with letters over it, and a sample that lands on the S reports the ink of the letters instead.
    /// </remarks>
    internal static Color DominantInterior(Control control)
    {
        using var bitmap = Painted(control);

        return DominantInterior(bitmap, control);
    }

    /// <summary>The same question of a bitmap already taken, so a state can be compared with a state.</summary>
    internal static Color DominantInterior(Bitmap bitmap, Control control)
    {
        var seen = new Dictionary<string, int>();
        Color? best = null;
        var most = 0;

        for (var x = Corner + 1; x < control.Width - Corner - 1; x++)
        {
            for (var y = Corner + 1; y < control.Height - Corner - 1; y++)
            {
                var pixel = bitmap.GetPixel(x, y);
                var key = $"{pixel.R >> 3},{pixel.G >> 3},{pixel.B >> 3}";
                var count = (seen.TryGetValue(key, out var before) ? before : 0) + 1;

                seen[key] = count;

                if (count > most)
                {
                    most = count;
                    best = pixel;
                }
            }
        }

        return best ?? Color.Empty;
    }

    /// <summary>
    /// The three claims that make an outline round rather than rectangular: the corners of the box show the surface
    /// it stands on, the stroke turns before it reaches them, and the stroke is drawn rather than cut.
    /// </summary>
    internal static void AssertRoundOutline(Control control, Color stroke, Color surface, string what)
    {
        using var bitmap = Painted(control);

        foreach (var corner in new[]
        {
            new Point(0, 0),
            new Point(control.Width - 1, 0),
            new Point(0, control.Height - 1),
            new Point(control.Width - 1, control.Height - 1),
        })
        {
            var seen = bitmap.GetPixel(corner.X, corner.Y);

            Assert.True(
                Same(seen, surface),
                $"{what}: the corner at ({corner.X},{corner.Y}) is {Html(seen)}, not the {Html(surface)} it stands on - the outline runs to the corner of its box, so it is a rectangle");
        }

        var alongTheTop = 0;

        for (var x = Corner; x < control.Width - Corner; x++)
        {
            if (Same(bitmap.GetPixel(x, 0), stroke))
            {
                alongTheTop++;
            }
        }

        Assert.True(
            alongTheTop > (control.Width - (2 * Corner)) / 2,
            $"{what}: the outline drew {alongTheTop} pixels along the top of it, where a shape this wide would draw {control.Width - (2 * Corner)}");

        var downTheCorner = 0;

        for (var y = 0; y <= Corner; y++)
        {
            if (Same(bitmap.GetPixel(0, y), stroke))
            {
                downTheCorner++;
            }
        }

        Assert.True(
            downTheCorner <= 3,
            $"{what}: the outline runs {downTheCorner} pixels straight down the left of its corner box - a right angle, not a curve");

        Assert.True(
            Blends(bitmap, stroke, surface),
            $"{what}: every pixel near the corner is one colour or the other, so the outline was cut out of the button rather than drawn on it");
    }

    /// <summary>
    /// The four claims that make a corner round: the corners of the box show the surface, the edge steps in as it
    /// rises, and the step is made of blended pixels rather than whole ones.
    /// </summary>
    internal static void AssertRound(Control control, Color fill, Color surface, string what)
    {
        using var bitmap = Painted(control);

        var corners = new[]
        {
            new Point(0, 0),
            new Point(control.Width - 1, 0),
            new Point(0, control.Height - 1),
            new Point(control.Width - 1, control.Height - 1),
        };

        foreach (var corner in corners)
        {
            var seen = bitmap.GetPixel(corner.X, corner.Y);

            Assert.True(
                Same(seen, surface),
                $"{what}: the corner at ({corner.X},{corner.Y}) is {Html(seen)}, not the {Html(surface)} it stands on - the button is a rectangle");
        }

        var atTheEdge = Down(bitmap, 0, fill);
        var aCornerIn = Down(bitmap, Corner, fill);

        Assert.True(
            aCornerIn > atTheEdge,
            $"{what}: the first column of the corner holds {atTheEdge} filled pixels and column {Corner} holds {aCornerIn} - the same, so the edge turns at a right angle");

        Assert.True(
            Blends(bitmap, fill, surface),
            $"{what}: every pixel near the corner is one colour or the other, so the corner was cut out of the button rather than drawn on it");
    }

    /// <summary>How many pixels in a column, from the top down to the corner, are the fill.</summary>
    private static int Down(Bitmap bitmap, int x, Color fill)
    {
        var run = 0;

        for (var y = 0; y <= Corner; y++)
        {
            if (Same(bitmap.GetPixel(x, y), fill))
            {
                run++;
            }
        }

        return run;
    }

    /// <summary>
    /// Whether the corner is drawn with anti-aliasing. A <see cref="Region"/> has no grey: the pixels along its edge
    /// are either one colour or the other, and that stair of whole pixels is what made the old corners look wrong
    /// rather than merely different.
    /// </summary>
    internal static bool Blends(Bitmap bitmap, Color fill, Color surface)
    {
        for (var x = 0; x <= Corner + 1; x++)
        {
            for (var y = 0; y <= Corner + 1; y++)
            {
                var seen = bitmap.GetPixel(x, y);

                if (Same(seen, fill) || Same(seen, surface))
                {
                    continue;
                }

                if (Between(seen, fill, surface))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Whether every channel of a pixel lies between the two colours it is blending.</summary>
    private static bool Between(Color seen, Color first, Color second)
        => Within(seen.R, first.R, second.R)
            && Within(seen.G, first.G, second.G)
            && Within(seen.B, first.B, second.B);

    private static bool Within(byte seen, byte first, byte second)
        => seen >= Math.Min(first, second) && seen <= Math.Max(first, second);

    /// <summary>
    /// How much of a stroke a pixel carries: 1 is the stroke itself, 0 is the surface it is drawn on.
    /// </summary>
    internal static double Ink(Color seen, Color surface, Color stroke)
    {
        var wanted = Distance(surface, stroke);

        return wanted == 0 ? 0 : (double)Distance(seen, surface) / wanted;
    }

    internal static int Distance(Color first, Color second)
        => Math.Abs(first.R - second.R) + Math.Abs(first.G - second.G) + Math.Abs(first.B - second.B);

    /// <summary>
    /// A stroked shape whose line weighs the same where it turns as where it runs straight.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The eye reads a shape by its outline, and an outline drawn once with anti-aliasing is not even: a straight
    /// side lands on whole pixels and comes out at the stroke's full colour, while a corner turns through part of
    /// several pixels and comes out at perhaps two thirds. The corners then read thinner and paler than the sides,
    /// which is how it was reported - "the round edge colour or thickness looks not the same as other edges".
    /// </para>
    /// <para>
    /// So the measurement is a ratio rather than a colour: every side must carry the stroke (within the tolerance
    /// of one anti-aliased pass), and the darkest pixel found around each corner must carry at least as much of it
    /// as the sides do - 0.78 of the weakest side, measured along the arc the corner turns through.
    /// </para>
    /// </remarks>
    internal static void AssertEvenOutline(Control control, Color stroke, Color surface, string what)
    {
        using var bitmap = Painted(control);

        var sides = new (string Where, double Ink)[]
        {
            ("top", PeakAlong(bitmap, control.Width / 2, 0, vertical: false, surface, stroke)),
            ("bottom", PeakAlong(bitmap, control.Width / 2, control.Height - 1, vertical: false, surface, stroke)),
            ("left", PeakAlong(bitmap, 0, control.Height / 2, vertical: true, surface, stroke)),
            ("right", PeakAlong(bitmap, control.Width - 1, control.Height / 2, vertical: true, surface, stroke)),
        };

        foreach (var (where, ink) in sides)
        {
            Assert.True(
                ink >= 0.85,
                $"{what} has no stroke on its {where} side: the darkest pixel there carries {ink:F2} of {Html(stroke)} on {Html(surface)}");
        }

        var weakest = sides.Min(s => s.Ink);
        var radius = Math.Min(Corner, Math.Min(control.Width / 2, control.Height / 2));

        var corners = new (string Where, int X, int Y)[]
        {
            ("top left", radius, radius),
            ("top right", control.Width - 1 - radius, radius),
            ("bottom left", radius, control.Height - 1 - radius),
            ("bottom right", control.Width - 1 - radius, control.Height - 1 - radius),
        };

        foreach (var (where, centreX, centreY) in corners)
        {
            var ink = PeakOnArc(bitmap, centreX, centreY, radius, surface, stroke);

            Assert.True(
                ink >= weakest * 0.78,
                $"{what} is lighter where its outline turns: the darkest pixel on the {where} arc carries {ink:F2} of the stroke while the sides carry {weakest:F2}");
        }
    }

    /// <summary>The stroke's darkest pixel within a couple of pixels of a point on a straight side.</summary>
    private static double PeakAlong(Bitmap bitmap, int x, int y, bool vertical, Color surface, Color stroke)
    {
        var best = 0d;

        for (var i = -1; i <= 1; i++)
        {
            var column = vertical ? Math.Clamp(x + i, 0, bitmap.Width - 1) : x;
            var row = vertical ? y : Math.Clamp(y + i, 0, bitmap.Height - 1);

            best = Math.Max(best, Ink(bitmap.GetPixel(column, row), surface, stroke));
        }

        return best;
    }

    /// <summary>
    /// The stroke's darkest pixel on the arc of a corner.
    /// </summary>
    /// <remarks>
    /// Only on the arc. Sampling the square of pixels around a corner finds the straight sides where they begin, and
    /// they are always at full ink - which is how a first version of this measurement passed a drawing whose corners
    /// were demonstrably paler than its sides. The arc of a rounded rectangle drawn by
    /// <see cref="Lantern.UI.DialogChrome.Rounded"/> is the quarter of a circle centred one radius in from the
    /// corner, so the pixels asked about are the ones one radius away from that centre.
    /// </remarks>
    private static double PeakOnArc(Bitmap bitmap, int centreX, int centreY, int radius, Color surface, Color stroke)
    {
        var best = 0d;

        for (var x = centreX - radius - 1; x <= centreX + radius + 1; x++)
        {
            for (var y = centreY - radius - 1; y <= centreY + radius + 1; y++)
            {
                if (x < 0 || y < 0 || x >= bitmap.Width || y >= bitmap.Height)
                {
                    continue;
                }

                var across = x - centreX;
                var down = y - centreY;
                var fromCentre = Math.Sqrt((across * across) + (down * down));

                if (Math.Abs(fromCentre - radius) > 1.0)
                {
                    continue;
                }

                // The middle of the turn only. At its two ends the arc is tangent to a straight side, and those
                // pixels are at full ink whatever the drawing does - which is how a first version of this measured
                // a corner as evenly inked as a side.
                if (Math.Abs(across) < 2 || Math.Abs(down) < 2)
                {
                    continue;
                }

                best = Math.Max(best, Ink(bitmap.GetPixel(x, y), surface, stroke));
            }
        }

        return best;
    }

    /// <summary>
    /// What the pointer does to a painted button: the shape answers and the square around it does not.
    /// </summary>
    /// <remarks>
    /// A flat button under the pointer fills its whole rectangle - the four corners included, which are the shape's
    /// absence - with its hover colour. That is a square with a rounded hole in it, reported as "the button's
    /// hovered shadow is not rounded". The claim is the two halves of the fix: the corner pixels stay the surface
    /// the button stands on, and the body of the shape moves.
    /// </remarks>
    /// <summary>
    /// Two pictures of one button: the pointer elsewhere, then the pointer over it.
    /// </summary>
    internal static (Bitmap Resting, Bitmap Hovered) RestAndHover(Button button)
    {
        var resting = Painted(button);

        var form = button.FindForm();

        // The pointer only reaches a window that is where it says it is, so the window is brought forward first.
        // Then the pointer is moved for real and a mouse move is put to the button's own handle as well: a control
        // that has never been under the pointer does not know that it is, and waiting for Windows to notice has
        // proved unreliable here.
        form!.BringToFront();
        form.Activate();

        var place = Pointer.OnScreen(button);
        Cursor.Position = new Point(place.Left + (place.Width / 2), place.Top + (place.Height / 2));

        var middle = (IntPtr)((((button.Height / 2) << 16) | (button.Width / 2) & 0xFFFF));
        SendMessage(button.Handle, WmMouseMove, IntPtr.Zero, middle);

        for (var round = 0; round < 10; round++)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }

        var hovered = Painted(button, parkCursor: false);

        // A pointer that arrives is not always noticed on the first attempt - the window may not have been the one
        // under it yet, and WinForms tracks the hover from mouse messages it actually received. So the pointer is
        // moved again, a pixel away, and the picture taken again, until the button admits it is hovered. Nothing is
        // faked: this only insists that the real pointer is really over the real control.
        var atRest = DominantInterior(resting, button);

        for (var attempt = 0; attempt < 3 && Distance(DominantInterior(hovered, button), atRest) < 8; attempt++)
        {
            Cursor.Position = new Point(place.Left + (place.Width / 2) + attempt, place.Top + (place.Height / 2) + 1);
            SendMessage(button.Handle, WmMouseMove, IntPtr.Zero, middle);

            for (var round = 0; round < 10; round++)
            {
                Application.DoEvents();
                Thread.Sleep(10);
            }

            var again = Painted(button, parkCursor: false);

            hovered.Dispose();
            hovered = again;
        }

        var area = Screen.PrimaryScreen!.WorkingArea;
        Cursor.Position = new Point(area.Right - 4, area.Bottom - 4);

        return (resting, hovered);
    }

    internal static void AssertPointerAnswersInsideTheShape(Button button, Color surface, string what)
    {
        var (resting, under) = RestAndHover(button);

        using (resting)
        using (under)
        {
            var corners = new (string Where, Point At)[]
            {
                ("top left", new Point(0, 0)),
                ("top right", new Point(button.Width - 1, 0)),
                ("bottom left", new Point(0, button.Height - 1)),
                ("bottom right", new Point(button.Width - 1, button.Height - 1)),
            };

            var atRest = corners.Select(c => resting.GetPixel(c.At.X, c.At.Y)).ToArray();
            var before = DominantInterior(resting, button);

            for (var i = 0; i < corners.Length; i++)
            {
                var seen = under.GetPixel(corners[i].At.X, corners[i].At.Y);

                // The corners must not move at all. They are the shape's absence, so the only thing that can be
                // painted there is the surface - and the surface does not change when a pointer arrives.
                Assert.True(
                    Distance(seen, atRest[i]) <= 3,
                    $"{what} washes a square when the pointer is over it: its {corners[i].Where} corner, which is outside the shape, went from {Html(atRest[i])} to {Html(seen)} (the surface is {Html(surface)})");
            }

            var after = DominantInterior(under, button);

            Assert.True(
                Distance(after, before) >= 8,
                $"{what} does not answer the pointer inside its shape: its body stays {Html(before)} under the pointer as it was at rest");
        }
    }}
