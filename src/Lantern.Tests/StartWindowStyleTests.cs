using System.Drawing;
using Lantern.Core;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// The window a person meets first (v1.8).
/// </summary>
/// <remarks>
/// <c>docs/ui-design/Start screen@1x.png</c> is not a list of controls: it is a programme introduction. The
/// product says its name and what it does, a nickname is asked for over a white field, and the two ways into a
/// chat are two cards - each with a heading, a sentence about what happens if you press its button, and the
/// button itself. The mockups' rules about words apply hardest here, because this is the one screen somebody
/// reads who has never seen the program before: "Host a chat" beside "Start a server on this PC. Others nearby
/// can scan for it and join." The behaviour is not in question - <see cref="StartupFormTests"/> and
/// <see cref="StartupScanUiTests"/> already hold the nickname, the scan and the join - and every control keeps
/// the name those tests reach for.
/// </remarks>
[Collection("One window at a time")]
public sealed class StartWindowStyleTests
{
    /// <summary>
    /// The same claim the dialogs make: a field taller than the line it holds has to move that line into the middle
    /// of itself, or the words sit on the floor of the box and the box reads as two pixels too tall.
    /// </summary>
    /// <summary>
    /// The lantern by the program's name is the one picture in this window that is not words, and it is the one
    /// that goes soft first: a picture read for a taskbar button is 32 dots across, and stretched over the 46-dot
    /// space it fills here it is a blur with a shape in it. So the picture is asked how many dots it brings,
    /// against the space it has to fill on this display.
    /// </summary>
    /// <summary>
    /// One picture of the lantern is read for the whole program, and every window that shows it is shown the same
    /// one. A window is allowed to <i>use</i> that picture and is not allowed to throw it away: a start screen that
    /// disposes what it was borrowing takes the lantern out of every window that comes after it, and the next one
    /// to paint dies on the drawing rather than reporting anything.
    /// </summary>
    [Fact]
    public void AClosingWindowDoesNotTakeTheLanternOutOfTheWindowsThatFollowIt()
    {
        Sta.Run(() =>
        {
            var artwork = Lantern.UI.Logo.Current;

            Assert.NotNull(artwork);

            using (var first = new Lantern.UI.StartupForm())
            {
                first.Show();

                Pump();

                first.Close();
            }

            Pump();

            using var second = new Lantern.UI.StartupForm();
            second.Show();

            Pump();

            var mark = (PictureBox)Painting.Require(second, "picMark");

            Assert.True(
                ReferenceEquals(artwork, mark.Image),
                "the second window was given a different picture from the one the first window showed");

            // A disposed bitmap still looks like a bitmap right up to the moment something asks it for a pixel.
            var corner = artwork!.GetPixel(0, 0);

            Assert.True(corner.A >= 0, "the lantern the windows share is still a drawing");

            second.Dispose();
        });
    }

    [Fact]
    public void TheLanternOnTheStartWindowHasMoreDotsThanTheSpaceItFills()
    {
        Sta.Run(() =>
        {
            using var window = new Lantern.UI.StartupForm();
            window.Show();

            Pump();

            var mark = (PictureBox)Painting.Require(window, "picMark");

            Assert.NotNull(mark.Image);

            var room = mark.ClientSize.Width * (window.DeviceDpi / 96d);

            Assert.True(
                mark.Image!.Width >= room * 2,
                $"the picture behind the mark is {mark.Image.Width} dots across and the space it fills is {room:0} dots on this display: that is a small picture being stretched, not a drawing");

            window.Dispose();
        });
    }

    [Fact]
    public void TheWordsTypedIntoTheNameFieldStandInTheMiddleOfIt()
    {
        Sta.Run(() =>
        {
            using var window = new Lantern.UI.StartupForm();
            window.TopMost = true;
            window.StartPosition = FormStartPosition.Manual;
            window.Location = new Point(90, 90);
            window.Show();

            Pump();

            var field = (TextBox)Painting.Require(window, "txtNickname");

            field.Focus();
            field.Text = "Haitao";

            Pump();

            using var shot = Painting.Painted(field);

            var first = -1;
            var last = -1;

            for (var y = 0; y < shot.Height; y++)
            {
                var ink = 0;

                for (var x = 0; x < shot.Width; x++)
                {
                    var here = shot.GetPixel(x, y);

                    if (here.R + here.G + here.B < 420)
                    {
                        ink++;
                    }
                }

                if (ink == 0)
                {
                    continue;
                }

                if (first < 0)
                {
                    first = y;
                }

                last = y;
            }

            Assert.True(first >= 0, "the name field shows no words at all");

            var middle = (first + last) / 2;
            var centre = (shot.Height - 1) / 2;

            Assert.True(
                Math.Abs(middle - centre) <= 2,
                $"the words run from {first} to {last} in a field {shot.Height} dots tall: their middle is {middle}, the field's is {centre}");

            window.Dispose();
        });
    }

    [Fact]
    public void TheWindowIntroducesTheProgram()
    {
        Sta.Run(() =>
        {
            using var form = new StartupForm(new LoopbackTransportFactory());

            form.Show();
            Pump();

            Assert.True(
                form.BackColor == Palette.Paper,
                $"the start window sits on {ColorTranslator.ToHtml(form.BackColor)} rather than the paper {Palette.Paper}");

            var title = LabelWithText(form, "Lantern");

            Assert.NotNull(title);
            Assert.True(
                title!.Font.Size >= 14,
                $"the product's own name is set at {title.Font.Size}pt");

            var subtitle = Find(form.Controls).FirstOrDefault(
                l => l.Text.Contains("chat", StringComparison.OrdinalIgnoreCase) && l != title);

            Assert.NotNull(subtitle);
            Assert.True(
                Palette.Contrast(subtitle!.ForeColor, Palette.Card) >= 3.5,
                "the line that explains the program is too faint to read");
        });
    }

    [Fact]
    public void TheTwoWaysInAreTwoCardsEachWithItsOwnWordsAndButton()
    {
        Sta.Run(() =>
        {
            using var form = new StartupForm(new LoopbackTransportFactory());

            form.Show();
            Pump();

            var host = ByName(form, "pnlHost");
            var join = ByName(form, "pnlJoin");

            Assert.Equal(Palette.Card, host.BackColor);
            Assert.Equal(Palette.Card, join.BackColor);

            // A card that holds the action is what makes the sheet's rule testable: the button and the sentence
            // that says what the button does are in the same place, and a person cannot read one and miss the other.
            Assert.Contains((Button)ByName(form, "btnStartServer"), Words(host).OfType<Button>());
            Assert.Contains((Button)ByName(form, "btnScan"), Words(join).OfType<Button>());
            Assert.Contains((Button)ByName(form, "btnJoin"), Words(join).OfType<Button>());

            var hostWords = Words(host).OfType<Label>();

            Assert.True(
                hostWords.Any(l => l.Text.StartsWith("Host a chat", StringComparison.Ordinal)),
                "the host card does not say what it is");

            Assert.True(
                hostWords.Any(l => l.Text.Contains("scan for it and join", StringComparison.OrdinalIgnoreCase)),
                "the host card does not say what happens when the button is pressed");

            // The nickname asks in words over a white field, rather than a box floating on grey.
            Assert.True(
                Find(form.Controls).Any(l => l.Text.Equals("Your nickname", StringComparison.Ordinal)),
                "the nickname box is not labelled in words");
        });
    }

    /// <summary>
    /// The buttons of both cards own their own pixels.
    /// </summary>
    /// <remarks>
    /// A start screen nobody can start from is not a style problem, and the mockup moves the actions from a column
    /// of loose controls into the two cards - which is exactly the kind of move that puts a button behind something,
    /// or off the window.
    /// <para>
    /// The desktop is not asked who owns the point. It was asked first, and on this machine its answer has been a
    /// window this process may name but not describe; <see cref="Pointer"/> says what happened and what is asked
    /// instead - that the control is inside its own window, on the working area, and in front of nothing.
    /// </para>
    /// </remarks>
    [Fact]
    public void TheButtonsOfBothCardsOwnTheirOwnPixels()
    {
        Sta.Run(() =>
        {
            using var form = new StartupForm(new LoopbackTransportFactory());

            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(
                Screen.PrimaryScreen!.WorkingArea.Left + 12,
                Screen.PrimaryScreen.WorkingArea.Top + 12);

            form.Show();
            Pump();

            foreach (var name in new[] { "btnStartServer", "btnScan", "btnJoin" })
            {
                var button = (Button)ByName(form, name);

                Pointer.AssertReachable(button);
            }
        });
    }

    /// <summary>
    /// A chat in the list is a row: a mark, the name and a hairline - and the chosen one is known by its ground,
    /// which is the only thing that says it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The mockup draws each server with the same Bluetooth mark the card uses, and marks the chosen row with a wash
    /// rather than with the blue bar a ListBox draws for itself. The list is owner-drawn so that is what happens.
    /// </para>
    /// <para>
    /// There used to be the word “Selected” at the end of the chosen row as well, and it went. It said over again
    /// what the ground had already said, and it did not even arrive whole: the room kept for it was a constant in
    /// dots while the word itself was set in the window's own face, so on a screen drawing 120 dots to the inch the
    /// last letters fell outside it and the row ended reading “Selecte”. A row that says half a word is worse than a
    /// row that says nothing, and the test below is the one that would have failed at the time: it asks for blue
    /// ink at the end of the row and calls it a fault when it finds any.
    /// </para>
    /// </remarks>
    [Fact]
    public void AChosenRowIsKnownByItsGroundAndWearsNoWord()
    {
        Sta.Run(() =>
        {
            using var form = new StartupForm(new LoopbackTransportFactory());

            form.Show();
            Pump();

            var list = (ListBox)ByName(form, "lstServers");

            list.Items.Add(new Lantern.Core.ServerEndpoint("test server 1", "127.0.0.1:43797", Guid.Empty));
            list.Items.Add(new Lantern.Core.ServerEndpoint("test server 2", "127.0.0.1:43798", Guid.Empty));
            list.SelectedIndex = 0;

            Pump();

            using var image = new Bitmap(list.ClientSize.Width, list.ClientSize.Height);
            list.DrawToBitmap(image, new Rectangle(Point.Empty, list.ClientSize));

            var row = new Rectangle(0, 0, image.Width, list.ItemHeight);
            var unchosen = new Rectangle(0, list.ItemHeight, image.Width, list.ItemHeight);

            Assert.True(
                LongestRun(image, row, Palette.ChosenRow) >= image.Width / 3,
                $"the chosen row is not painted on its ground: the row of {list.Items[0]} has no ChosenRow band");

            Assert.True(
                LongestRun(image, unchosen, Palette.ChosenRow) < image.Width / 3,
                "the row that was not chosen is painted like the row that was, so the ground says nothing");

            // And the ground is a difference a person can see, because on this row it is the only thing saying it.
            // Measured rather than eyeballed: the tint this test used to be satisfied with was 1.17:1 against the
            // card, and the report about it was that clicking from one chat to another appeared to do nothing.
            var difference = Palette.Contrast(Palette.Card, Palette.ChosenRow);

            Assert.True(
                difference >= 1.5,
                $"a chosen row's ground is {difference:F2}:1 against the card it sits on, which is not a change anybody can see");

            // The radio mark, in the signal blue, at the start of the row. Not asked for as an exact colour: what
            // has to be there is something blue and something strong enough to be noticed.
            Assert.True(
                BlueIn(image, new Rectangle(0, row.Top, image.Width / 2, row.Height)) >= 12,
                "the row of a chat holds no blue at its start, so it carries no mark");

            // And no blue at the end of either row. The word “Selected” was the only blue thing down there, in the
            // same SignalBlue as the mark, so this is the word being gone.
            var end = BlueIn(image, new Rectangle(image.Width / 2, row.Top, image.Width / 2, list.ItemHeight * 2));

            Assert.True(
                end == 0,
                $"the end of the rows holds {end} pixels of signal blue, which is the word “Selected” being painted again");
        });
    }

    /// <summary>How much signal-blue ink lies in this part of a picture.</summary>
    private static int BlueIn(Bitmap image, Rectangle area)
    {
        var blue = 0;

        for (var x = area.Left; x < area.Right && x < image.Width; x++)
        {
            for (var y = area.Top; y < area.Bottom && y < image.Height; y++)
            {
                var c = image.GetPixel(x, y);

                if (c.B > 140 && c.B - c.R > 60 && c.B - c.G > 40)
                {
                    blue++;
                }
            }
        }

        return blue;
    }

    // ---------------------------------------------------------------- finding the window's pieces

    private static IEnumerable<Label> Find(Control.ControlCollection controls)
    {
        foreach (Control child in controls)
        {
            if (child is Label label)
            {
                yield return label;
            }

            foreach (var deeper in Find(child.Controls))
            {
                yield return deeper;
            }
        }
    }

    private static Label? LabelWithText(Control parent, string text)
        => Find(parent.Controls).FirstOrDefault(l => l.Text == text);

    /// <summary>A control's outer rectangle on the screen - the only frame its controls and the desktop share.</summary>
    private static Rectangle OnScreen(Control control)
        => Pointer.OnScreen(control);

    /// <summary>Everything a card holds, labels and buttons alike, however deep it is nested inside it.</summary>
    private static IEnumerable<Control> Words(Control card)
    {
        foreach (Control child in card.Controls)
        {
            yield return child;

            foreach (var deeper in Words(child))
            {
                yield return deeper;
            }
        }
    }

    private static Control ByName(Control parent, string name)
    {
        foreach (Control child in parent.Controls)
        {
            if (child.Name == name)
            {
                return child;
            }

            foreach (var deeper in Words(child))
            {
                if (deeper.Name == name)
                {
                    return deeper;
                }
            }
        }

        Assert.Fail($"{parent.Name} has no control called {name}");
        throw new InvalidOperationException($"no control called {name}");
    }

    // ---------------------------------------------------------------- how a row of a list reads on the screen

    /// <summary>The longest unbroken run of a colour across a row's widest line.</summary>
    private static int LongestRun(Bitmap image, Rectangle row, Color colour)
    {
        var best = 0;
        var run = 0;
        var y = row.Top + row.Height / 2;

        for (var x = row.Left; x < Math.Min(row.Right, image.Width); x++)
        {
            var c = image.GetPixel(x, y);

            var within =
                Math.Abs(c.R - colour.R) <= 8 &&
                Math.Abs(c.G - colour.G) <= 8 &&
                Math.Abs(c.B - colour.B) <= 8;

            run = within ? run + 1 : 0;
            best = Math.Max(best, run);
        }

        return best;
    }

    /// <summary>
    /// The dot that says a server has been chosen is a mark, not a bullet the sentence is standing on. Two things
    /// were reported about it on the start window: it was too big for the line it sits in, and it was crowded against
    /// the window's left edge where everything else on that window keeps an inset.
    /// <para>
    /// Measured off the strip as painted: a mark of six to ten dots across, with at least seven dots of window
    /// between it and the strip's left edge. The upper bound keeps it a mark rather than the disc it was when it
    /// arrived fourteen dots wide; the lower bound keeps it seen at all.
    /// </para>
    /// </summary>
    [Fact]
    public void TheMarkThatSaysAServerIsChosenIsADotOfAProportionSetInFromTheEdge()
    {
        Sta.Run(() =>
        {
            using var window = new StartupForm(new LoopbackTransportFactory());
            window.StartPosition = FormStartPosition.Manual;
            window.Location = new Point(90, 90);
            window.Show();

            Pump();

            var field = (TextBox)Painting.Require(window, "txtNickname");

            field.Focus();
            field.Text = "Haitao";

            Pump();

            var strip = Painting.Require(window, "statusStrip");

            using var shot = Painting.Painted(strip);

            var first = -1;
            var widest = 0;

            // Only the left of the strip: the words beside the mark are drawn in the same blue, and a run of
            // letters is not a mark.
            for (var y = 0; y < shot.Height; y++)
            {
                var run = 0;

                for (var x = 0; x < Math.Min(32, shot.Width); x++)
                {
                    var pixel = shot.GetPixel(x, y);

                    if (Painting.Distance(pixel, Palette.StatusConnected) > 150)
                    {
                        run = 0;
                        continue;
                    }

                    run++;
                    widest = Math.Max(widest, run);

                    if (first < 0)
                    {
                        first = x;
                    }
                }
            }

            Assert.True(first >= 0, "the status line shows no mark in the signal colour at all");

            Assert.True(
                widest is >= 6 and <= 10,
                $"the mark is {widest} dots across in a {shot.Height}-dot line, which is neither a dot nor a disc");

            Assert.True(
                first >= 7,
                $"the mark starts {first} dots from the strip's left edge, where the rest of the window keeps an inset");

            window.Dispose();
        });
    }

    /// <summary>
    /// The mark beside 'Host a chat' is the program's mark, drawn the way the rest of the program draws it: a rune
    /// in the signal colour on a white card edged in the same blue. It used to be the other way round - an amber rune
    /// on a block of midnight - which made it the only dark thing on a light window, and it read as a different sort
    /// of control rather than as the program standing next to its own offer.
    /// </summary>
    [Fact]
    public void TheMarkBesideTheHostOfferIsLightWithABlueRuneAndABlueEdge()
    {
        Sta.Run(() =>
        {
            using var window = new StartupForm(new LoopbackTransportFactory());
            window.StartPosition = FormStartPosition.Manual;
            window.Location = new Point(100, 100);
            window.Show();

            Pump();

            var mark = Painting.Require(window, "pnlHostMark");

            using var shot = Painting.Painted(mark);

            foreach (var corner in new[]
            {
                new Point(1, 1),
                new Point(shot.Width - 2, 1),
                new Point(1, shot.Height - 2),
                new Point(shot.Width - 2, shot.Height - 2),
            })
            {
                var here = shot.GetPixel(corner.X, corner.Y);

                Assert.True(
                    Painting.Distance(here, Palette.Card) <= 45,
                    $"the corner of the card at {corner} is {here}, which is not the card's white: the mark is a dark block on a light window");
            }

            var blue = 0;

            for (var y = 0; y < shot.Height; y++)
            {
                for (var x = 0; x < shot.Width; x++)
                {
                    if (Painting.Distance(shot.GetPixel(x, y), Palette.SignalBlue) <= 200)
                    {
                        blue++;
                    }
                }
            }

            Assert.True(
                blue >= 60,
                $"the card holds {blue} dots of the signal colour, which is not a rune and an edge drawn in it");

            var edged = 0;
            var along = 0;

            for (var x = 8; x < shot.Width - 8; x++)
            {
                along++;

                if (Painting.Distance(shot.GetPixel(x, 2), Palette.SignalBlue) <= 300)
                {
                    edged++;
                }
            }

            Assert.True(
                edged >= (along * 2) / 3,
                $"the top edge of the card is blue in {edged} of {along} dots, so the card has no edge in the signal colour");

            window.Dispose();
        });
    }

    private static void Pump()
    {
        for (var i = 0; i < 12; i++)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
    }
}
