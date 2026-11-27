using System.Drawing;
using System.Windows.Forms;
using Xunit;

namespace Lantern.Tests;

internal static class Pointer
{
    /// <summary>
    /// A control's outer rectangle on the screen. Its <see cref="Control.Bounds"/> are in its <em>parent's</em>
    /// coordinates, so the parent is what maps them: asked of the control itself, its own offset is counted twice
    /// and the test measures a window that does not exist.
    /// </summary>
    internal static Rectangle OnScreen(Control control)
        => control.Parent!.RectangleToScreen(control.Bounds);

    /// <summary>
    /// The middle of this control belongs to this control: it is inside its window, on the working area, and nothing
    /// in the window is standing in front of it.
    /// </summary>
    internal static void AssertReachable(Control control)
    {
        var place = OnScreen(control);

        AssertInsideItsWindow(control, place);

        AssertOwnedAt(control, CentreOf(place), "the middle");
    }

    /// <summary>
    /// All four corners of this control belong to it, and not to a sibling painted over them.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A rounded corner is the part of a button most easily covered and the least likely to be noticed: it is four
    /// pixels, it is exactly where a neighbour's edge tends to land, and a pixel test cannot always see it. A list
    /// box painted the colour of the card it sits on covers the top of the button beneath it, and the test that
    /// expects a corner of card colour behind the button's curve still passes, because it is measuring white
    /// against white. So this asks who owns the pixel rather than what colour it is.
    /// </para>
    /// <para>
    /// Two pixels in, not one: the outermost pixel of a rounded corner is the surface by design, so asking there
    /// would be asking whether the drawing is correct rather than whether the button is whole.
    /// </para>
    /// </remarks>
    internal static void AssertEdges(Control control)
    {
        var place = OnScreen(control);

        AssertInsideItsWindow(control, place);

        AssertOwnedAt(control, new Point(place.Left + 2, place.Top + 2), "the top left corner");
        AssertOwnedAt(control, new Point(place.Right - 3, place.Top + 2), "the top right corner");
        AssertOwnedAt(control, new Point(place.Left + 2, place.Bottom - 3), "the bottom left corner");
        AssertOwnedAt(control, new Point(place.Right - 3, place.Bottom - 3), "the bottom right corner");
    }

    /// <summary>
    /// Nothing of the same window is painted over this control's rectangle at all: not at its middle, not at its
    /// corners, not at any point along its edges.
    /// </summary>
    internal static void AssertUncovered(Control control)
    {
        var place = OnScreen(control);

        AssertInsideItsWindow(control, place);

        // Bottom and Right are one past the last pixel inside, so the walk stops before them: a point beyond the
        // edge belongs to nothing, and that is not the question being asked.
        for (var x = place.Left; x < place.Right; x += 3)
        {
            AssertOwnedAt(control, new Point(x, place.Top + 2), $"the top edge at x={x}");
            AssertOwnedAt(control, new Point(x, place.Bottom - 3), $"the bottom edge at x={x}");
        }

        for (var y = place.Top; y < place.Bottom; y += 3)
        {
            AssertOwnedAt(control, new Point(place.Left + 2, y), $"the left edge at y={y}");
            AssertOwnedAt(control, new Point(place.Right - 3, y), $"the right edge at y={y}");
        }
    }

    /// <summary>
    /// Nothing this container holds is painted on top of anything else it holds.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A card or a column is a small fixed area with several things in it - a heading, a sentence, a list, a button -
    /// and a few generous pixels in the designer is how one of them gets covered. The claim is written without
    /// reference to which of the two is nearer the front: the rectangles must not meet at all, because which one
    /// wins today is decided by child order, and child order is not something anybody intends to keep.
    /// </para>
    /// <para>
    /// A control that is not on the window covers nothing, so hidden ones are left out. The chat window's file-offer
    /// strip is the case that shows why: it is docked to the top, it holds a rectangle inside the columns' area
    /// while it is hidden, and the layout gives that area back to the columns the moment it appears.
    /// </para>
    /// </remarks>
    internal static void AssertNoOverlap(Control container)
    {
        foreach (Control first in container.Controls)
        {
            foreach (Control second in container.Controls)
            {
                if (ReferenceEquals(first, second) || string.CompareOrdinal(first.Name, second.Name) >= 0)
                {
                    continue;
                }

                if (!first.Visible || !second.Visible)
                {
                    continue;
                }

                var overlap = Rectangle.Intersect(first.Bounds, second.Bounds);

                Assert.True(
                    overlap.Width <= 0 || overlap.Height <= 0,
                    $"{first.Name} {first.Bounds} is painted over {second.Name} {second.Bounds} inside {container.Name}: {overlap.Width}x{overlap.Height}px in common");
            }
        }
    }

    private static Point CentreOf(Rectangle place) => new((place.Left + place.Right) / 2, (place.Top + place.Bottom) / 2);

    private static void AssertInsideItsWindow(Control control, Rectangle place)
    {
        var window = control.FindForm();

        Assert.True(window is not null, $"{control.Name} belongs to no window, so no pointer can reach it");

        var client = window!.RectangleToScreen(window.ClientRectangle);

        Assert.True(
            client.Contains(CentreOf(place)),
            $"{control.Name} is at {place}, outside its own window's client area {client}");

        var work = Screen.GetWorkingArea(CentreOf(place));

        Assert.True(
            place.Left >= work.Left && place.Right <= work.Right && place.Bottom <= work.Bottom,
            $"{control.Name} is at {place}, off the working area {work}");
    }

    private static void AssertOwnedAt(Control control, Point screenPoint, string what)
    {
        var window = control.FindForm()!;

        // Down through the containers one step at a time: GetChildAtPoint does not recurse, it names the child of
        // the container it is asked about.
        Control container = window;

        while (!ReferenceEquals(container, control.Parent))
        {
            var next = container.GetChildAtPoint(container.PointToClient(screenPoint), GetChildAtPointSkip.Invisible);

            Assert.True(
                next is not null,
                $"{what} of {control.Name} is over {screenPoint}, where nothing in {container.Name} is at all");

            Assert.True(
                ReferenceEquals(next, control.Parent) || next!.Contains(control!),
                $"{what} of {control.Name} leads down through {next!.Name}, which is not on the way to it");

            container = next!;
        }

        var owner = container.GetChildAtPoint(container.PointToClient(screenPoint), GetChildAtPointSkip.Invisible);

        Assert.True(
            ReferenceEquals(owner, control),
            $"{what} of {control.Name} belongs to {owner?.Name ?? "nothing"}, not to the button: bounds={control.Bounds} enabled={control.Enabled} screen={OnScreen(control)}");
    }
}
