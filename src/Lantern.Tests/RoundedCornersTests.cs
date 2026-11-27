using Lantern.Core;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// The corners the mockups draw and this window kept leaving out (v1.8): a Send that is a rectangle of blue, rail
/// buttons that are rectangles on a rail, and dialog buttons whose corners were cut rather than drawn.
/// </summary>
[Collection("One window at a time")]
public sealed class RoundedCornersTests
{
    /// <summary>
    /// The blue shape beside the word is a rounded one, standing on the card.
    /// </summary>
    /// <remarks>
    /// A filled button in the old style is a rectangle of colour the size of the control, and the mockup draws a
    /// shape with corners on it instead. The corners have to show the card the button stands on - which means the
    /// button's own background is the card, not the blue - and the curve has to be painted, because a control cut
    /// to a rounded region has stair-step corners that no anti-aliasing softens.
    /// </remarks>
    [Fact]
    public void TheSendButtonIsAShapeRatherThanABlock()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);

            PlaceTopLeft(form);
            form.Show();

            ((ListBox)Find(form, "lstRooms")).SelectedIndex = 0;
            Pump();

            var send = (Button)Find(form, "btnSend");

            Painting.AssertRound(send, Palette.Primary, Palette.Card, "the Send button");

            // And it still says what it does: the words are drawn on top of the shape, not buried under it.
            using var bitmap = Painting.Painted(send);
            var words = 0;

            for (var x = 0; x < send.Width; x++)
            {
                for (var y = 0; y < send.Height; y++)
                {
                    if (Painting.Same(bitmap.GetPixel(x, y), Palette.PrimaryText))
                    {
                        words++;
                    }
                }
            }

            Assert.True(words > 40, $"the Send button was drawn with {words} pixels of the word's ink");
        });
    }

    /// <summary>
    /// The rail's own buttons are rounded into the rail, not stuck on it.
    /// </summary>
    [Fact]
    public void TheRailsButtonsAreRoundedIntoTheRail()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);

            PlaceTopLeft(form);
            form.Show();

            ((ListBox)Find(form, "lstRooms")).SelectedIndex = 0;
            Pump();

            foreach (var name in new[] { "btnNew", "btnDelete" })
            {
                var button = (Button)Find(form, name);

                // An asleep button is drawn pale on purpose, so the shape is only worth measuring while it is awake.
                Assert.True(button.Enabled, $"the host's {name} button is asleep in the host's own window");

                var painted = Painting.DominantInterior(button);

                Assert.True(
                    Painting.Same(painted, Palette.SelectedOnDark),
                    $"the rail's {name} is filled with {Painting.Html(painted)} rather than the raised dark {Painting.Html(Palette.SelectedOnDark)}");

                Painting.AssertRound(button, Palette.SelectedOnDark, Palette.Midnight, $"the rail's {name} button");
            }
        });
    }

    /// <summary>
    /// The filled button in a dialog's footer is the same shape as every other filled button.
    /// </summary>
    [Fact]
    public void ADialogsFilledButtonIsRoundedOnItsFooter()
    {
        Sta.Run(() =>
        {
            using var dialog = new ConfirmDialog("Leave Room", "Leave room \"Lab 204\"?", "Leave room", destructive: false);

            dialog.Show();
            Pump();

            var action = (Button)Find(dialog, "btnOk");
            var footer = action.Parent!.BackColor;

            Painting.AssertRound(action, Palette.Primary, footer, "the button that leaves the room");
        });
    }

    /// <summary>
    /// Cancel is an outline, and the outline curves.
    /// </summary>
    /// <remarks>
    /// The outlined button is the one that was cut to a region: it had no fill to paint, so a region seemed enough.
    /// What that leaves is a stair of whole pixels where the mockup draws a curve, and a border clipped in half
    /// where the cut and the drawing disagree.
    /// </remarks>
    [Fact]
    public void AnOutlinedDialogButtonIsAnOutlineThatCurves()
    {
        Sta.Run(() =>
        {
            using var dialog = new ConfirmDialog("Leave Room", "Leave room \"Lab 204\"?", "Leave room", destructive: false);

            dialog.Show();
            Pump();

            var cancel = (Button)Find(dialog, "btnCancel");
            var footer = cancel.Parent!.BackColor;

            // Nothing is filled in: Cancel is a stroke on the footer's own paper.
            var painted = Painting.DominantInterior(cancel);

            Assert.True(
                Painting.Same(painted, footer),
                $"the outlined button is filled with {Painting.Html(painted)} rather than left as the footer's {Painting.Html(footer)}");

            Painting.AssertRoundOutline(cancel, Palette.Hairline, footer, "the button that cancels");
        });
    }

    private static void PlaceTopLeft(Form form)
    {
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(24, 24);
    }

    private static void Pump()
    {
        for (var round = 0; round < 40; round++)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
    }

    private static Control Find(Control parent, string name)
    {
        foreach (Control child in parent.Controls)
        {
            if (child.Name == name)
            {
                return child;
            }

            var deeper = Find(child, name);

            if (deeper != child)
            {
                return deeper;
            }
        }

        return parent;
    }
}
