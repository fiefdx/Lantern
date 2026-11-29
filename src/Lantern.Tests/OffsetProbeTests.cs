using System.Drawing;
using Lantern.Core;
using Lantern.UI;
using System.Windows.Forms;
using Xunit;

namespace Lantern.Tests;

[Collection("One window at a time")]
public class OffsetProbeTests
{
    [Fact]
    public void Probe()
    {
        Sta.Run(() =>
        {
            var lines = new List<string>();

            // ---- the members column -------------------------------------------------------------
            using (var form = new HostForm(new FakeChatService("Haitao")))
            {
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new Point(40, 40);
                form.Show();

                for (var i = 0; i < 14; i++) { Application.DoEvents(); Thread.Sleep(10); }

                var list = (ListBox)form.Controls.Find("lstMembers", true)[0];

                using var sheet = new Bitmap(list.Width, list.Height);
                list.DrawToBitmap(sheet, new Rectangle(0, 0, list.Width, list.Height));

                lines.Add($"members {list.Width}x{list.Height} item height {list.ItemHeight} rows {list.Items.Count}");

                for (var index = 0; index < list.Items.Count; index++)
                {
                    var top = index * list.ItemHeight;
                    var first = -1;

                    for (var x = 0; x < sheet.Width; x++)
                    {
                        for (var y = top; y < Math.Min(sheet.Height, top + list.ItemHeight); y++)
                        {
                            var here = sheet.GetPixel(x, y);

                            if (Math.Abs(here.R - list.BackColor.R) <= 8
                                && Math.Abs(here.G - list.BackColor.G) <= 8
                                && Math.Abs(here.B - list.BackColor.B) <= 8)
                            {
                                continue;
                            }

                            first = x;
                            break;
                        }

                        if (first >= 0)
                        {
                            break;
                        }
                    }

                    lines.Add($"row {index} '{list.Items[index]}' first ink at x={first}");
                }

                form.Dispose();
            }

            // ---- the start window's status line ---------------------------------------------------
            using (var start = new StartupForm())
            {
                start.StartPosition = FormStartPosition.Manual;
                start.Location = new Point(40, 40);
                start.Show();

                for (var i = 0; i < 14; i++) { Application.DoEvents(); Thread.Sleep(10); }

                var strip = (StatusStrip)start.Controls.Find("statusStrip", true)[0];

                using var sheet = new Bitmap(strip.Width, strip.Height);
                strip.DrawToBitmap(sheet, new Rectangle(0, 0, strip.Width, strip.Height));

                lines.Add($"strip {strip.Width}x{strip.Height} padding {strip.Padding}");

                var left = int.MaxValue;
                var top = int.MaxValue;
                var right = -1;
                var bottom = -1;

                for (var y = 0; y < strip.Height; y++)
                {
                    for (var x = 0; x < strip.Width; x++)
                    {
                        var here = sheet.GetPixel(x, y);

                        if (Math.Abs(here.R - Palette.StatusConnected.R) > 40
                            || Math.Abs(here.G - Palette.StatusConnected.G) > 40
                            || Math.Abs(here.B - Palette.StatusConnected.B) > 40)
                        {
                            continue;
                        }

                        left = Math.Min(left, x);
                        top = Math.Min(top, y);
                        right = Math.Max(right, x);
                        bottom = Math.Max(bottom, y);
                    }
                }

                lines.Add($"dot at {left},{top} -> {right},{bottom}  size {right - left + 1}x{bottom - top + 1}");

                var first = strip.Items[0];
                lines.Add($"status item bounds {strip.Items[0].Bounds} margin {first.Margin} text '{first.Text}'");

                start.Dispose();
            }

            File.WriteAllLines("offset_probe.txt", lines);
        });
    }
}
