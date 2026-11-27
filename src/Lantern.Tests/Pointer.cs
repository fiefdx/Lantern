using System.Drawing;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// Asking who owns a pixel, which is how these tests prove a button can be clicked rather than that it exists.
/// </summary>
/// <remarks>
/// <para>
/// <b>Why not the desktop's answer.</b> The first version of this asked Windows with <c>WindowFromPoint</c>, and on
/// this machine that turned into a long misreading. A point over the middle of the screen came back owned by handle
/// <c>1580768</c> - the same handle in every test, whatever window had been put there, and it was the reason hit
/// tests had been failing here for a while and looking like layout bugs. Asked what that window was, it said
/// nothing: <c>GetAncestor</c> returned no root, <c>GetClassName</c> and <c>GetWindowText</c> came back empty, and
/// <c>GetWindowRect</c> answered <c>(0,0,0,0)</c>. It is a window belonging to another process at higher integrity,
/// which this one is permitted to name and not permitted to describe. <c>BringToFront</c> cannot raise a window
/// above another process's window, and <c>TopMost</c> does not either, so a test written against the desktop fails
/// here for reasons that have nothing to do with the layout it is checking.
/// </para>
/// <para>
/// What such a test needs to know is narrower, and answerable inside the process: that the control is where its own
/// window says it is, that it is on the part of the monitor that has a desktop on it, and that no other control of
/// the same window stands in front of it. <see cref="Control.GetChildAtPoint(Point)"/> does the hit test the window
/// itself would do - and it does not recurse, so the walk goes down one container at a time until the control's own
/// container is asked.
/// </para>
/// </remarks>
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
        var window = control.FindForm();

        Assert.True(window is not null, $"{control.Name} belongs to no window, so no pointer can reach it");

        var place = OnScreen(control);
        var centre = new Point((place.Left + place.Right) / 2, (place.Top + place.Bottom) / 2);

        // On the window. A control parked outside its own client area is unreachable whatever its hit test says.
        var client = window!.RectangleToScreen(window.ClientRectangle);

        Assert.True(
            client.Contains(centre),
            $"{control.Name} is at {place}, outside its own window's client area {client}");

        // And on the part of the monitor that has a desktop on it.
        var work = Screen.GetWorkingArea(centre);

        Assert.True(
            place.Left >= work.Left && place.Right <= work.Right && place.Bottom <= work.Bottom,
            $"{control.Name} is at {place}, off the working area {work}");

        // Then down through the containers, one step at a time. GetChildAtPoint does not recurse: it names the
        // child of the container it is asked about. So the window is asked, then the panel it named, until the
        // control's own container is doing the answering - which is also the proof that the control really does
        // belong to the panel the mockup put it in.
        Control container = window!;

        while (!ReferenceEquals(container, control.Parent))
        {
            var next = container.GetChildAtPoint(container.PointToClient(centre), GetChildAtPointSkip.Invisible);

            Assert.True(
                next is not null,
                $"nothing in {container.Name} is at the point over {control.Name}, so the pointer cannot reach it");

            Assert.True(
                ReferenceEquals(next, control.Parent) || next!.Contains(control!),
                $"walking down from {container.Name} led to {next!.Name}, which is not on the way to {control.Name}");

            container = next!;
        }

        var owner = container.GetChildAtPoint(container.PointToClient(centre), GetChildAtPointSkip.Invisible);

        Assert.True(
            ReferenceEquals(owner, control),
            $"the middle of {control.Name} belongs to {owner?.Name ?? "nothing"}, not to it: bounds={control.Bounds} enabled={control.Enabled} screen={place}");
    }
}
