using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using Lantern.Core;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// The top of a chat window: the caption, which belongs to Windows.
/// </summary>
/// <remarks>
/// This window once drew its own title band, because the figure asked for the program's name and its role in
/// colour and no version of Windows colours one word of a caption. It was given back: the frame, the caption, the
/// buttons and everything a frame does for a window are Windows' again, and what the window has to say about its
/// role it says in the words of the caption - "Lantern - Host", "Lantern - Client". What is checked here is that
/// the frame really is Windows' (a caption and a sizing border in the window's own style), that the words name the
/// role, and that nothing of ours is painted where the caption is.
/// </remarks>
[Collection("One window at a time")]
public class WindowFrameTests
{
    private const int GwlStyle = -16;

    private const uint WsCaption = 0x00C0_0000;
    private const uint WsSysmenu = 0x0008_0000;
    private const uint WsThickframe = 0x0004_0000;
    private const uint WsMinimizeBox = 0x0002_0000;
    private const uint WsMaximizeBox = 0x0001_0000;

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int maxLength);

    /// <summary>
    /// The window's role is one word, and the caption is where it is said. The taskbar, an Alt+Tab list and a
    /// screen reader all read the caption, so the words have to be the window's own - which is what
    /// <c>GetWindowText</c> asks of the window rather than of the property that set it.
    /// </summary>
    [Fact]
    public void TheCaptionSaysWhichRoleThisWindowPlays()
    {
        Sta.Run(() =>
        {
            using var host = new HostForm(new FakeChatService("Haitao"));
            using var client = new ClientForm(new FakeChatService("Haitao"));

            Assert.True(
                CaptionOf(host) == "Lantern - Host",
                $"a host window's caption reads '{CaptionOf(host)}'");

            Assert.True(
                CaptionOf(client) == "Lantern - Client",
                $"a client window's caption reads '{CaptionOf(client)}'");
        });
    }

    /// <summary>
    /// A caption, a sizing border, a system menu and a pair of buttons: that is the frame Windows was asked to put
    /// back, and a window's own style bits are where it is recorded. A window that paints its own top has none of
    /// them, and then has to answer for dragging, resizing, snapping, minimising and maximising itself - which is
    /// what this program stopped doing.
    /// </summary>
    [Fact]
    public void TheFrameAndItsCaptionAreWindows()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(60, 50);
            form.Show();

            Pump(8);

            var style = (uint)GetWindowLongPtr(form.Handle, GwlStyle).ToInt64();

            var missing = new List<string>();

            if ((style & WsCaption) == 0)
            {
                missing.Add("a caption");
            }

            if ((style & WsThickframe) == 0)
            {
                missing.Add("a sizing border");
            }

            if ((style & WsSysmenu) == 0)
            {
                missing.Add("a system menu");
            }

            if ((style & WsMinimizeBox) == 0 || (style & WsMaximizeBox) == 0)
            {
                missing.Add("a minimize button and a maximize button");
            }

            Assert.True(missing.Count == 0, $"the window is given by Windows without {string.Join(", ", missing)}");

            // And the caption takes room of its own: the top of the client area - where this program's own drawing
            // starts - is below the top of the window.
            var topOfTheWindow = form.Top;
            var topOfWhatsOurs = form.RectangleToScreen(form.ClientRectangle).Top;

            Assert.True(
                topOfWhatsOurs > topOfTheWindow,
                $"the window's own drawing starts at the top of the window ({topOfWhatsOurs}), so there is no caption above it");

            form.Dispose();
        });
    }

    /// <summary>
    /// Nothing of ours is painted where the caption is. The drawn band was a control at the top of the window, and
    /// a leftover one would sit under the caption, above the menus, and take the room the transcript wants.
    /// </summary>
    [Fact]
    public void NothingOfOursIsPaintedWhereTheCaptionIs()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(60, 50);
            form.Show();

            Pump(8);

            Assert.True(
                form.Controls.Find("titleBar", true).Length == 0,
                "the window still carries a title band of its own");

            var menus = form.Controls.Find("menuStrip", true);

            Assert.True(menus.Length == 1, "the window has no menu strip to head its client area");

            var client = form.RectangleToScreen(form.ClientRectangle);
            var topOfMenus = menus[0].RectangleToScreen(menus[0].ClientRectangle).Top;

            Assert.True(
                topOfMenus == client.Top,
                $"the menus start at {topOfMenus} but the window's drawing starts at {client.Top}, so something is painted above them");

            form.Dispose();
        });
    }

    private static string CaptionOf(Form form)
    {
        var box = new StringBuilder(256);
        GetWindowText(form.Handle, box, box.Capacity);
        return box.ToString();
    }

    private static void Pump(int times)
    {
        for (var i = 0; i < times; i++)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
    }
}
