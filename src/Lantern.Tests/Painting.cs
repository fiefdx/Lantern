using System.Drawing;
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
    {
        // A control under the pointer is drawn as a control under the pointer - raised, hovered, one colour rather
        // than another. Where the pointer happens to be is not what these questions are about, so it is parked in
        // the corner of the working area and the window is given a moment to notice.
        var area = Screen.PrimaryScreen!.WorkingArea;
        Cursor.Position = new Point(area.Right - 4, area.Bottom - 4);

        for (var round = 0; round < 6; round++)
        {
            Application.DoEvents();
            Thread.Sleep(10);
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
}
