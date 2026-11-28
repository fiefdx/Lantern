using System.Drawing;
using System.Runtime.InteropServices;
using Lantern.Core;
using Lantern.UI;
using Xunit;
using Xunit.Abstractions;

namespace Lantern.Tests;

/// <summary>Does the click reach the button, and does minimizing stick?</summary>
public sealed class MinimiseProbeTests(ITestOutputHelper output)
{
    [Fact]
    public void TheMinimizeButtonAnswers()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));
            form.TopMost = true;
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(120, 90);
            form.Show();

            Pump(16);

            var band = (TitleBar)form.Controls.Find("titleBar", true)[0]!;
            var button = band.MinimizeButton;

            band.MinimizeButton.Click += (_, _) => output.WriteLine("CLICK fired");
            form.Resize += (_, _) => output.WriteLine($"resize -> {form.WindowState} bounds {form.Bounds}");

            var place = form.RectangleToScreen(band.MinimizeButton.Bounds);
            var centre = button.PointToClient(new Point((place.Left + place.Right) / 2, (place.Top + place.Bottom) / 2));
            var lParam = (IntPtr)((centre.Y << 16) | (centre.X & 0xFFFF));

            output.WriteLine($"button rect on screen {place}; client centre {centre}; handle {button.Handle} visible {button.Visible} enabled {button.Enabled}");

            PostMessage(button.Handle, WmLButtonDown, IntPtr.Zero, lParam);
            Pump(4);
            PostMessage(button.Handle, WmLButtonUp, IntPtr.Zero, lParam);
            Pump(8);

            output.WriteLine($"after click state {form.WindowState}");

            form.WindowState = FormWindowState.Minimized;
            Pump(8);
            output.WriteLine($"after setting Minimized by hand {form.WindowState}");

            form.WindowState = FormWindowState.Normal;
            Pump(8);
            form.Dispose();
        });
    }

    private const int WmLButtonDown = 0x0201;
    private const int WmLButtonUp = 0x0202;

    private static void Pump(int beats)
    {
        for (var i = 0; i < beats; i++)
        {
            Application.DoEvents();
            Thread.Sleep(15);
        }
    }

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
}
