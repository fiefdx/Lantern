using System.Drawing;
using System.Windows.Forms;
using Lantern.Core;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// The bottom of the middle column: the tools, the words being written, and the button that sends them - which the
/// mockups draw as one card, with the keys explained underneath.
/// </summary>
/// <remarks>
/// <b>The mockup.</b> <c>docs/ui-design/Chat window — redesign@1x.png</c>, bottom of the middle column: a card with
/// a hairline edge and round corners; inside it, a row of tools over a hairline, the words, and Send at the bottom
/// right in the primary blue with its own mark beside the word. Under the card, in the window's quiet ink, a line
/// saying what Enter does.
/// <para>
/// Before this, the same parts were three flush panes: the tools in one, the box in another, Send in a third. That
/// was tidy - it lined up with the transcript exactly - but it drew the window as a stack of plumbing, while the
/// mockup draws a place to write.
/// </para>
/// <para>
/// The card is painted rather than bordered: a panel with a rounded white fill and a Mist stroke, its contents inset
/// far enough that no child lands on a corner arc. That is why the box has no border of its own here: inside a card,
/// a second frame reads as a box inside a box.
/// </para>
/// </remarks>
public class ComposerCardTests
{
    [Fact]
    public void TheCardHoldsTheToolsTheWordsAndTheSendButton()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            form.Show();
            Pump();

            var card = Find(form, "pnlInput");

            foreach (var name in new[] { "pnlFormat", "txtMessage", "btnSend" })
            {
                var child = Find(form, name);

                Assert.True(card == child.Parent, $"{name} is not held by the card - it is in {child.Parent?.Name}");

                var inside = OnScreen(child);
                var edge = OnScreen(card);

                Assert.True(
                    inside.Left >= edge.Left + 4 && inside.Right <= edge.Right - 4,
                    $"{name} reaches the card's edge, so it sits on the outline rather than inside it");
            }

            // The box has no border of its own: the card is the frame.
            var box = (RichTextBox)Find(form, "txtMessage");

            Assert.Equal(BorderStyle.None, box.BorderStyle);

            form.Dispose();
        });
    }

    [Fact]
    public void TheCardIsOneRoundedOutlineOnTheWindowsOwnPaper()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            form.Show();
            Pump();

            var card = Find(form, "pnlInput");

            using var shot = new Bitmap(card.Width, card.Height);
            card.DrawToBitmap(shot, new Rectangle(0, 0, card.Width, card.Height));

            // The inside of the card is a card's white, not the window's grey.
            Assert.True(
                Close(shot.GetPixel(4, card.Height / 2), Palette.Card, 8),
                "the card is not filled with the card colour");

            // A round corner lets the window's paper through at the very corner.
            Assert.True(
                Close(shot.GetPixel(0, 0), Palette.Paper, 10),
                "the corner of the card is not round: the fill runs to the corner of the rectangle");

            // The outline, on two edges, so it cannot be an accident of one row.
            Assert.True(
                AnyWithin(shot, new Rectangle(card.Width / 2 - 8, 0, 16, 4), Palette.Hairline),
                "there is no hairline along the top of the card");

            Assert.True(
                AnyWithin(shot, new Rectangle(0, card.Height / 2 - 8, 4, 16), Palette.Hairline),
                "there is no hairline along the left of the card");

            form.Dispose();
        });
    }

    /// <summary>The tools are a row inside the card, divided from the words the way the mockup divides them.</summary>
    [Fact]
    public void TheToolsRowIsDividedFromTheWords()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            form.Show();
            Pump();

            var tools = Find(form, "pnlFormat");

            using var shot = new Bitmap(tools.Width, tools.Height);
            tools.DrawToBitmap(shot, new Rectangle(0, 0, tools.Width, tools.Height));

            var band = new Rectangle(0, tools.Height - 4, tools.Width, 4);

            Assert.True(
                LongestRun(shot, band, Palette.Hairline) > tools.Width / 2,
                "nothing separates the tools from the words they are about");

            form.Dispose();
        });
    }

    [Fact]
    public void TheToolsSitOnTheCardAndWarmUnderThePointer()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            form.Show();
            Pump();

            foreach (var name in new[] { "btnBold", "btnItalic", "btnUnderline", "btnSize", "btnColor", "btnEmoji", "btnShare" })
            {
                var tool = (Button)Find(form, name);

                Assert.True(tool.BackColor == Palette.Card, $"{name} still wears the window's grey rather than the card's white");

                // Hover is the accent's wash: the same amber the chosen room is marked with, at a seventh of its
                // strength, so "this is under your pointer" is quieter than "this is where you are".
                Assert.True(
                    tool.FlatAppearance.MouseOverBackColor == Palette.AccentWash,
                    $"{name} says nothing when the pointer comes over it");
            }

            form.Dispose();
        });
    }

    /// <summary>Under the card, in words, what the keys do - the mockup's line, and ours has to match the program.</summary>
    [Fact]
    public void UnderTheCardTheKeysAreNamed()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            form.Show();
            Pump();

            var hint = Find(form, "lblComposerHint");

            Assert.Contains("Enter", hint.Text, StringComparison.Ordinal);
            Assert.Contains("Shift+Enter", hint.Text, StringComparison.Ordinal);

            // The mockup prints this in the sheet's quiet grey, and it stays the body ink here: Haze is 3.1 against
            // white, and "Shift+Enter starts a new line" is an instruction somebody has to be able to read.
            Assert.True(hint.ForeColor == Palette.Body, "the line under the card is not in an ink anybody can read");

            // What the sentence claims is proved in StyledComposerTests ("Enter sends", "Shift+Enter is a new line"),
            // which presses both keys and counts what arrives in the transcript. This test only checks that the
            // window says it out loud, next to the box the keys act on.
            // Under the card, not in it: the sentence is about the box, and a line inside the card would read as
            // something already written.
            Assert.True(
                hint.Parent!.Name == "pnlChat",
                $"the keys are explained inside {hint.Parent!.Name} rather than under the card");

            form.Dispose();
        });
    }

    [Fact]
    public void TheSendButtonCarriesItsOwnMarkBesideTheWord()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            form.Show();
            Pump();

            var send = (Button)Find(form, "btnSend");

            Assert.NotNull(send.Image);
            Assert.Equal("Send", send.Text);

            // The mark beside the word, not instead of it: the sheet's rule that a colour or a shape is paired with
            // a label, and a plane alone could mean send, publish, or throw away.
            Assert.True(
                send.TextImageRelation == TextImageRelation.ImageBeforeText,
                "the mark is not beside the word");

            Assert.True(Palette.Contrast(Palette.PrimaryText, Palette.Primary) >= 3, "the button's mark cannot be seen on it");

            form.Dispose();
        });
    }

    // ------------------------------------------------------------------ helpers

    private static void Pump()
    {
        for (var i = 0; i < 20; i++)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
    }

    private static Rectangle OnScreen(Control control)
        => control.Parent!.RectangleToScreen(control.Bounds);

    private static bool Close(Color actual, Color wanted, int tolerance)
        => Math.Abs(actual.R - wanted.R) <= tolerance
            && Math.Abs(actual.G - wanted.G) <= tolerance
            && Math.Abs(actual.B - wanted.B) <= tolerance;

    private static bool AnyWithin(Bitmap shot, Rectangle area, Color wanted)
    {
        for (var y = area.Top; y < Math.Min(area.Bottom, shot.Height); y++)
        {
            for (var x = area.Left; x < Math.Min(area.Right, shot.Width); x++)
            {
                if (Close(shot.GetPixel(x, y), wanted, 18))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static int LongestRun(Bitmap shot, Rectangle area, Color wanted)
    {
        var best = 0;

        for (var y = area.Top; y < Math.Min(area.Bottom, shot.Height); y++)
        {
            var run = 0;

            for (var x = area.Left; x < Math.Min(area.Right, shot.Width); x++)
            {
                run = Close(shot.GetPixel(x, y), wanted, 14) ? run + 1 : 0;
                best = Math.Max(best, run);
            }
        }

        return best;
    }

    private static Control Find(Control parent, string name)
        => Search(parent, name) ?? throw new Xunit.Sdk.XunitException($"nothing named {name} anywhere under {parent.Name}");

    private static Control? Search(Control parent, string name)
    {
        foreach (var child in parent.Controls)
        {
            if (child is not Control control)
            {
                continue;
            }

            if (control.Name == name)
            {
                return control;
            }

            if (Search(control, name) is { } deeper)
            {
                return deeper;
            }
        }

        return null;
    }
}
