using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using Lantern.Core;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// Help ▸ About: the box that says who this program is and which build of it is running.
/// </summary>
/// <remarks>
/// <b>What this replaced.</b> The About action used to hand five lines of text to <see cref="MessageBox.Show"/>.
/// Among them was the claim that this is a development build whose messages travel over a local loopback and not
/// over Bluetooth - true when it was written, and not true now. So the claims here are of two kinds: that the box
/// says the two things an About box exists to say (which build, what for), and that it says them in this program's
/// own window rather than in one Windows draws.
/// </remarks>
public class AboutDialogTests
{
    /// <summary>
    /// The About action opens a window of this program. It used to open a message box, which cannot be styled,
    /// cannot be measured, and showed its text in whatever font and colours the machine chose.
    /// </summary>
    [Fact]
    public void TheAboutActionOpensAWindowOfThisProgram()
    {
        Sta.Run(() =>
        {
            var form = new RememberingHost(new FakeChatService("Haitao"));

            form.Show();
            Pump(form);

            var strip = (MenuStrip)form.Controls.Find("menuStrip", searchAllChildren: true).Single();
            var help = (ToolStripMenuItem)strip.Items["helpMenu"]!;
            var about = (ToolStripMenuItem)help.DropDownItems["aboutMenuItem"]!;

            about.PerformClick();
            Pump(form);

            Assert.True(
                form.AboutCount == 1,
                $"Help ▸ About opened {form.AboutCount} windows of this program");

            form.Dispose();
        });
    }

    /// <summary>
    /// The box says which build it is, and the number it says is the number the build carries.
    /// </summary>
    /// <remarks>
    /// Read from the assembly rather than written into a string here, so the sentence cannot fall behind the
    /// program it describes - which is exactly how the old loopback sentence got stale.
    /// </remarks>
    [Fact]
    public void TheAboutBoxSaysWhichBuildItIs()
    {
        Sta.Run(() =>
        {
            using var box = new AboutDialog();
            box.Show();
            Pump(box);

            var version = Label(box, "lblVersion");

            Assert.True(
                version.Text.StartsWith("Version ", StringComparison.Ordinal),
                $"the box announces its build as \"{version.Text}\"");

            var digits = version.Text["Version ".Length..];

            Assert.True(
                digits.Length > 0 && digits[0] is >= '0' and <= '9',
                $"\"{version.Text}\" does not name a number");

            // The build the box is describing, which is the program's assembly - not the test assembly that
            // happens to be asking.
            var carried = typeof(AboutDialog).Assembly.GetName().Version;

            Assert.True(
                digits.StartsWith(carried!.ToString(3), StringComparison.Ordinal),
                $"the box says {digits} and this build is {carried}: the sentence has come apart from the build");

            box.Dispose();
        });
    }

    /// <summary>
    /// The box says, simply, what the program is for - and no longer claims the thing that used to be true of it.
    /// </summary>
    [Fact]
    public void TheAboutBoxSaysWhatTheProgramIsFor()
    {
        Sta.Run(() =>
        {
            using var box = new AboutDialog();
            box.Show();
            Pump(box);

            var body = Label(box, "lblBody").Text;

            Assert.True(
                body.Contains("chat", StringComparison.OrdinalIgnoreCase),
                "the box does not say what the program is for");

            Assert.True(
                body.Contains("Bluetooth", StringComparison.OrdinalIgnoreCase),
                "the box does not say how the machines are joined");

            // The sentence that went stale. If a future build does go back to talking to itself, the fix is to
            // change this sentence, not to let it be said wrong.
            Assert.True(
                !body.Contains("loopback", StringComparison.OrdinalIgnoreCase),
                "the box still describes this build as a development build on a loopback transport");

            Assert.True(
                body.Length < 400,
                $"the box explains itself in {body.Length} characters, which is a manual rather than a description");

            box.Dispose();
        });
    }

    /// <summary>
    /// The box is drawn like the other windows of this program: the heading in the darkest ink, the paper footer
    /// under a hairline, and the one button it has standing in that footer.
    /// </summary>
    [Fact]
    public void TheAboutBoxIsDrawnLikeTheRestOfTheProgram()
    {
        Sta.Run(() =>
        {
            using var box = new AboutDialog();
            box.Show();
            Pump(box);

            Assert.True(
                Label(box, "lblHeading").ForeColor == Palette.Heading,
                "the heading of the About box is not in the window's darkest ink");

            Assert.True(
                Label(box, "lblBody").ForeColor == Palette.Body,
                "the description in the About box is not in the window's body ink");

            var footer = (Panel)box.Controls.Find("pnlFooter", searchAllChildren: true).Single();

            Assert.True(
                footer.BackColor == Palette.Paper,
                "the About box's footer is not the sheet's paper");

            Assert.True(
                box.Controls.Find("pnlFooterRule", searchAllChildren: true).Single() is Panel rule
                    && rule.BackColor == Palette.Hairline,
                "the About box has no hairline over its footer");

            var close = (Button)box.Controls.Find("btnClose", searchAllChildren: true).Single();

            Assert.True(
                close.Text == "Close",
                $"the About box's button says \"{close.Text}\"");

            Assert.True(
                close.Parent == footer,
                $"the About box's button stands in {close.Parent?.Name} rather than in the footer band");

            // And inside the band on the screen, not merely below it in some other control's coordinates: a
            // button's Top is counted from its parent, and the footer is the parent.
            Assert.True(
                close.PointToScreen(Point.Empty).Y > footer.PointToScreen(Point.Empty).Y,
                "the About box's button is not standing below the hairline of its footer");

            box.Dispose();
        });
    }

    /// <summary>
    /// The box asks nothing, so it opens with nothing chosen, and the keyboard still gets out of it.
    /// </summary>
    [Fact]
    public void TheAboutBoxOpensWithNothingChosen()
    {
        Sta.Run(() =>
        {
            using var box = new AboutDialog();

            Assert.True(
                box.AcceptButton is null,
                "the About box presses a button for whoever presses Enter");

            box.Show();
            Pump(box);

            Assert.True(
                box.ActiveControl is not Button,
                $"the About box opened with {box.ActiveControl?.GetType().Name} already holding the keyboard");

            Assert.True(
                (Control)box.CancelButton! is { Name: "btnClose" },
                "Escape does not close the About box");

            box.Dispose();
        });
    }

    /// <summary>A host that counts the About windows it is asked to open, instead of standing in one.</summary>
    private sealed class RememberingHost : HostForm
    {
        public RememberingHost(IChatService service)
            : base(service)
        {
        }

        /// <summary>How many times the About action has been asked for.</summary>
        public int AboutCount { get; private set; }

        protected override void ShowAbout() => AboutCount++;
    }

    private static Label Label(Control parent, string name)
        => (Label)parent.Controls.Find(name, searchAllChildren: true).Single();

    private static void Pump(Control form)
    {
        for (var i = 0; i < 12; i++)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
    }
}
