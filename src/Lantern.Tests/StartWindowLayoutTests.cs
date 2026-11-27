using System.Drawing;
using Lantern.Core;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// Whether the parts of the start window are where a person can see them and press them (v1.8).
/// </summary>
/// <remarks>
/// The style increments made the start window look like the mockup - two cards, a heading and a sentence in each,
/// a button inside each card. What they did not check is whether the pieces fit the card they were put in. Two
/// complaints came back from looking at the running window: buttons with a piece missing, and one control painted
/// over another. Both are questions about geometry, and neither is answered by a test about colours.
/// <para>
/// <b>Why pixels are not enough here.</b> The chat window's corner tests ask what colour a pixel is. On this window
/// that answer is not sufficient: the list of chats is painted the same white as the card it sits in, so where it
/// covers the Join button, the corner test still sees card-coloured pixels and passes. The question has to be put to
/// the window instead - who owns this pixel - which is what <see cref="Pointer.AssertEdges"/> asks.
/// </para>
/// </remarks>
[Collection("One window at a time")]
public sealed class StartWindowLayoutTests
{
    /// <summary>
    /// A button is a whole shape: a pointer can land on each of its four corners.
    /// </summary>
    [Fact]
    public void TheButtonsHoldEveryPixelTheyWereGiven()
    {
        Sta.Run(() =>
        {
            using var form = new StartupForm(new LoopbackTransportFactory());

            PlaceOnDesktop(form);
            form.Show();
            Pump();

            foreach (var name in new[] { "btnStartServer", "btnScan", "btnJoin" })
            {
                var button = Painting.Require(form, name);

                Pointer.AssertEdges(button);
                Pointer.AssertUncovered(button);
            }
        });
    }

    /// <summary>
    /// Inside a card, no part is drawn on top of another part.
    /// </summary>
    /// <remarks>
    /// A card is a small fixed area with several things in it - a heading, a sentence, a list, a button - and a
    /// designer's coordinates for one of them being a few pixels too generous is how the others get covered. The
    /// list box's bottom was 10px below the Join button's top, which reads as a button with its top edge cut off.
    /// A control's z-order decides which of the two loses, so the claim is written without reference to which one
    /// is on top: the rectangles must not meet at all.
    /// </remarks>
    [Fact]
    public void NothingInACardIsPaintedOverAnotherThingInTheSameCard()
    {
        Sta.Run(() =>
        {
            using var form = new StartupForm(new LoopbackTransportFactory());

            PlaceOnDesktop(form);
            form.Show();
            Pump();

            foreach (var container in new Control[]
            {
                form,
                Painting.Require(form, "pnlNickname"),
                Painting.Require(form, "pnlHost"),
                Painting.Require(form, "pnlJoin"),
            })
            {
                Pointer.AssertNoOverlap(container);
            }
        });
    }

    /// <summary>
    /// The list of chats stops above the button that joins it, and keeps doing so when the window is made bigger.
    /// </summary>
    /// <remarks>
    /// Both are anchored to the bottom edge - the list to grow, the button to move down with the card - so a
    /// starting overlap does not heal when the window is resized, and a starting gap does not hold either: the
    /// claim has to be made twice, once as designed and once as stretched.
    /// </remarks>
    [Fact]
    public void TheListOfChatsEndsAboveTheButtonThatJoinsIt()
    {
        Sta.Run(() =>
        {
            using var form = new StartupForm(new LoopbackTransportFactory());

            PlaceOnDesktop(form);
            form.Show();
            Pump();

            AssertGap(form, "as the window opens");

            form.Size = new Size(880, 700);
            Pump();

            AssertGap(form, "with the window stretched to 880x700");

            form.Size = new Size(624, 524);
            Pump();

            AssertGap(form, "with the window shrunk to its smallest");
        });
    }

    /// <summary>
    /// A card has an edge on all four of its sides.
    /// </summary>
    /// <remarks>
    /// The outline is one path painted by the card's own paint handler, so an edge goes missing in only one way:
    /// something opaque painted over it. Six pixels of the card are sampled at the middle of each side - the two
    /// outermost must not be the card's own white, and the sixth must be, so the ink is an edge rather than a
    /// smudge.
    /// </remarks>
    [Fact]
    public void TheCardHasAnEdgeOnAllFourSides()
    {
        Sta.Run(() =>
        {
            using var form = new StartupForm(new LoopbackTransportFactory());

            PlaceOnDesktop(form);
            form.Show();
            Pump();

            foreach (var name in new[] { "pnlNickname", "pnlHost", "pnlJoin" })
            {
                var card = Painting.Require(form, name);

                using var bitmap = Painting.Painted(card);

                var across = new[]
                {
                    new Point(card.Width / 2, 0),
                    new Point(card.Width / 2, 1),
                };

                var down = new[]
                {
                    new Point(0, card.Height / 2),
                    new Point(1, card.Height / 2),
                };

                AssertEdge(card, bitmap, "the top", across);
                AssertEdge(card, bitmap, "the bottom", new[]
                {
                    new Point(card.Width / 2, card.Height - 1),
                    new Point(card.Width / 2, card.Height - 2),
                });
                AssertEdge(card, bitmap, "the left", down);
                AssertEdge(card, bitmap, "the right", new[]
                {
                    new Point(card.Width - 1, card.Height / 2),
                    new Point(card.Width - 2, card.Height / 2),
                });
            }
        });
    }

    /// <summary>
    /// The sentence that explains a button stops short of the button, and fits the room it was given.
    /// </summary>
    /// <remarks>
    /// Both labels are AutoSize, which means their width is whatever their words happen to need at whatever font
    /// Windows is drawing with. A label that grows is one of the things that covers a button - and the label is
    /// the earlier child, so it is the one that wins. So the space is stated instead: the label is told how wide it
    /// may be, and the claim is that the words fit inside that.
    /// </remarks>
    [Fact]
    public void TheSentenceStopsShortOfTheButtonAndFitsTheRoomItIsGiven()
    {
        Sta.Run(() =>
        {
            using var form = new StartupForm(new LoopbackTransportFactory());

            PlaceOnDesktop(form);
            form.Show();
            Pump();

            AssertSentence(form, "lblHostHeading", "btnStartServer");
            AssertSentence(form, "lblHostHint", "btnStartServer");
            AssertSentence(form, "lblJoinHeading", "btnScan");
            AssertSentence(form, "lblServerList", "btnScan");
        });
    }

    private static void AssertSentence(Form form, string labelName, string buttonName)
    {
        var label = (Label)Painting.Require(form, labelName);
        var button = Painting.Require(form, buttonName);

        Assert.True(
            !label.Bounds.IntersectsWith(button.Bounds),
            $"{labelName} \"{label.Text}\" reaches {label.Bounds.Right}, over the button {buttonName} at {button.Bounds.Left}");

        var needed = TextRenderer.MeasureText(label.Text, label.Font).Width;

        Assert.True(
            !label.AutoSize || needed <= label.Width + 2 || needed + 8 <= button.Bounds.Left - label.Bounds.Left,
            $"{labelName} needs {needed}px of the {button.Bounds.Left - label.Bounds.Left}px between it and {buttonName}, at {label.Font.Name} {label.Font.Size}pt");
    }

    private static void AssertEdge(Control card, Bitmap bitmap, string which, Point[] samples)
    {
        var ink = samples.Any(p => Distance(bitmap.GetPixel(p.X, p.Y), Palette.Card) >= 12);

        Assert.True(ink, $"{card.Name} has no edge on {which} side: the two outermost pixels at the middle of it are the card's own white");

        var inside = which switch
        {
            "the top" => new Point(card.Width / 2, 6),
            "the bottom" => new Point(card.Width / 2, card.Height - 7),
            "the left" => new Point(6, card.Height / 2),
            _ => new Point(card.Width - 7, card.Height / 2),
        };

        Assert.True(
            Distance(bitmap.GetPixel(inside.X, inside.Y), Palette.Card) <= 6,
            $"{card.Name} is smudged in from {which} side: 6px inside the edge is {Painting.Html(bitmap.GetPixel(inside.X, inside.Y))} rather than the card's white");
    }

    private static int Distance(Color a, Color b)
        => Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B);

    private static void AssertGap(Form form, string when)
    {
        var list = Painting.Require(form, "lstServers");
        var join = Painting.Require(form, "btnJoin");
        var card = Painting.Require(form, "pnlJoin");

        Assert.True(
            list.Bottom + 4 <= join.Top,
            $"{when}, the list of chats reaches y={list.Bottom} and the Join button starts at y={join.Top}: {list.Bottom - join.Top}px of the button is under the list");

        Assert.True(
            join.Bottom + 8 <= card.Height,
            $"{when}, the Join button ends at y={join.Bottom} in a card {card.Height}px tall, so it is not inside the card it belongs to");

        Pointer.AssertEdges(join);
    }

    private static void PlaceOnDesktop(Form form)
    {
        var work = Screen.PrimaryScreen!.WorkingArea;

        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(work.Left + 12, work.Top + 12);
    }

    private static void Pump()
    {
        for (var round = 0; round < 12; round++)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
    }
}
