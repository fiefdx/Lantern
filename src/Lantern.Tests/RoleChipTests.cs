using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using Lantern.Core;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// Which window is which. The mockup puts the answer in its title band - a pill of pale amber beside the name of
/// the program, the word in it <c>Palette.Ember</c> - and a window that only says "host" in lowercase letters the
/// operating system draws leaves the two figures one letter apart on a taskbar full of windows.
/// </summary>
/// <remarks>
/// The title band in the mockup is drawn by that program; here the strip along the top of the window is drawn by
/// Windows, and its lettering cannot be coloured. So the word goes in twice: capitalised in the title, where a
/// taskbar and an Alt+Tab list read it, and on a pill in the menu strip, where this program can choose its own
/// colours. Measuring the mockup: pill #FDF1DC, the word #8F5200 (which is <see cref="Palette.Ember"/>), 48x17 dots.
/// </remarks>
public class RoleChipTests
{
    [Fact]
    public void TheTitleNamesTheRoleWithItsFirstLetterCapital()
    {
        Sta.Run(() =>
        {
            using var host = new HostForm(new FakeChatService("Haitao"));
            using var client = new ClientForm(new FakeChatService("Haitao"));

            Assert.True(
                host.Text == "Lantern - Host",
                $"the window that hosts says \"{host.Text}\"");

            Assert.True(
                client.Text == "Lantern - Client",
                $"the window that connects says \"{client.Text}\"");
        });
    }

    [Fact]
    public void TheWindowWearsItsRoleOnAPillOfAmber()
    {
        foreach (var (wanted, isHost) in new[] { ("Host", true), ("Client", false) })
        {
            Sta.Run(() =>
            {
                var service = new FakeChatService("Haitao", isHost: isHost);
                using var form = (Form)(isHost ? new HostForm(service) : new ClientForm(service));

                form.TopMost = true;
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new Point(60, 40);
                form.Show();

                for (var i = 0; i < 20; i++)
                {
                    Application.DoEvents();
                    Thread.Sleep(10);
                }

                var strip = (MenuStrip)Find(form, "menuStrip")!;
                var chip = strip.Items.Cast<ToolStripItem>().FirstOrDefault(item => item.Text == wanted);

                Assert.True(chip is not null, $"the menu strip of the {wanted.ToLowerInvariant()} window carries no item saying \"{wanted}\"");

                Assert.True(
                    chip!.Bounds.Height >= 12 && chip.Bounds.Height <= strip.Height,
                    $"the role pill is {chip.Bounds.Height} dots tall inside a strip {strip.Height} tall");

                // Painted, not merely labelled: the pill's own two colours, where the pill is.
                using var shot = new Bitmap(strip.Width, strip.Height);
                strip.DrawToBitmap(shot, new Rectangle(0, 0, strip.Width, strip.Height));

                var area = new Rectangle(chip.Bounds.X, chip.Bounds.Y, chip.Bounds.Width, chip.Bounds.Height);
                var wash = Count(shot, area, Palette.AmberWash);
                var ink = Count(shot, area, Palette.Ember);

                Assert.True(
                    wash >= area.Width * area.Height / 3,
                    $"the pill for \"{wanted}\" shows {wash} dots of its amber ground #{Palette.AmberWash.ToArgb() & 0xFFFFFF:X6} in {area.Width}x{area.Height}");

                Assert.True(
                    ink >= 12,
                    $"the word \"{wanted}\" on its pill shows {ink} dots of amber ink #{Palette.Ember.ToArgb() & 0xFFFFFF:X6}");

                form.Dispose();
            });
        }
    }

    /// <summary>The pill answers a pointer by saying nothing: it is a word about the window, not a control.</summary>
    [Fact]
    public void TheRolePillIsNotAButton()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));
            var strip = (MenuStrip)Find(form, "menuStrip")!;
            var chip = strip.Items.Cast<ToolStripItem>().Single(item => item.Text == "Host");

            Assert.True(
                chip is not ToolStripButton and not ToolStripMenuItem,
                $"the role is worn by a {chip.GetType().Name}, which a pointer could press");

            Assert.True(chip.AccessibleName is null || chip.AccessibleName == "Host", "the pill says something else to a screen reader");
        });
    }

    // ------------------------------------------------------------------ helpers

    private static Control? Find(Form form, string name)
    {
        foreach (var control in form.Controls.Find(name, true))
        {
            return control;
        }

        return null;
    }

    private static int Count(Bitmap shot, Rectangle area, Color colour)
    {
        var found = 0;

        for (var y = area.Top; y < Math.Min(area.Bottom, shot.Height); y++)
        {
            for (var x = area.Left; x < Math.Min(area.Right, shot.Width); x++)
            {
                var pixel = shot.GetPixel(x, y);

                if (Math.Abs(pixel.R - colour.R) <= 10 && Math.Abs(pixel.G - colour.G) <= 10 && Math.Abs(pixel.B - colour.B) <= 10)
                {
                    found++;
                }
            }
        }

        return found;
    }
}
