using System.Reflection;
using System.Runtime.InteropServices;
using Lantern.Core;
using Lantern.Domain;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// A shared file in the conversation: a card with its mark, its name, its size, and a button to put it somewhere.
/// </summary>
/// <remarks>
/// <para>
/// <c>Chat window — redesign@1x.png</c> shows the one entry that is not a sentence - <c>lab-results.xlsx</c> - as a
/// row inside a pale card: a document mark on a blue-tinted tile at the left, the name in the darkest ink with
/// <c>48 KB · Excel workbook</c> under it in grey, and a square download button at the right. Measured from the
/// mock and matched to this window's tokens - card #F6F7F9 (<see cref="Palette.Paper"/>) with a #E8ECF1 edge
/// (<see cref="Palette.Hairline"/>), tile #E3ECFB (<see cref="Palette.SelectedWash"/>), mark and arrow #1F5ED6
/// (<see cref="Palette.Primary"/>), name #0E1A2B (<see cref="Palette.Heading"/>), details #4A5568
/// (<see cref="Palette.Body"/>), button white, 240 × 46 with corners of about 8.
/// </para>
/// <para>
/// Before this, the same entry was the words <c>[file] deck.pdf (4,096 bytes)</c> beside a page outlined in a blue
/// that appears nowhere in the palette. The words are inside the card now, which costs something and the cost is
/// stated where the card is drawn: the name is no longer text in the transcript, so it cannot be selected or found
/// by searching the window's text. What it buys is the button - and a button is the thing the mock has and the
/// window did not.
/// </para>
/// </remarks>
[Collection("One window at a time")]
public sealed class SharedFileCardTests
{
    private const uint WmLButtonDown = 0x0201;
    private const uint WmLButtonUp = 0x0202;
    private const uint WmContextMenu = 0x007B;
    private const uint WmMouseMove = 0x0200;
    private const int MkLButton = 0x0001;

    [DllImport("user32.dll")]
    private static extern IntPtr PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    // ------------------------------------------------------------------ the words

    [Theory]
    [InlineData("lab-results.xlsx", "Excel workbook")]
    [InlineData("deck.pdf", "PDF")]
    [InlineData("notes.docx", "Word document")]
    [InlineData("slides.pptx", "PowerPoint presentation")]
    [InlineData("plain.txt", "text file")]
    [InlineData("holiday.JPG", "picture")]
    [InlineData("everything.zip", "archive")]
    [InlineData("cover.psd", "PSD file")]      // not in the list: it keeps its own name
    [InlineData("noextension", "file")]        // and nothing to keep
    public void TheKindIsSaidTheWayAPersonSaysIt(string fileName, string expected)
        => Assert.Equal(expected, TranscriptStyle.KindWord(fileName));

    [Theory]
    [InlineData(310, "310 bytes")]
    [InlineData(4_096, "4 KB")]
    [InlineData(46_080, "45 KB")]
    [InlineData(4_200_000, "4.0 MB")]
    [InlineData(2_147_483_648, "2.0 GB")]
    public void TheSizeIsSaidTheWayAPersonWouldSayIt(long bytes, string expected)
    {
        var file = new FileMessage("Haitao", "General", "deck.pdf", bytes);

        Assert.Contains(expected, TranscriptStyle.FileNote(file), StringComparison.Ordinal);
    }

    [Fact]
    public void TheCardSaysItsSizeAndThenWhatItIs()
    {
        var file = new FileMessage("Harsha", "General", "lab-results.xlsx", 49_152);

        Assert.Equal("48 KB · Excel workbook", TranscriptStyle.FileNote(file));
    }

    // ------------------------------------------------------------------ the card

    /// <summary>
    /// The card is a card: paper, a hairline, and four corners that turn.
    /// </summary>
    [Fact]
    public void TheCardIsRoundAndHasAnEdge()
    {
        using var card = Render("deck.pdf", 4_096);

        foreach (var corner in new[] { new Point(0, 0), new Point(FileCard.Width - 1, 0), new Point(0, FileCard.Height - 1), new Point(FileCard.Width - 1, FileCard.Height - 1) })
        {
            var seen = card.GetPixel(corner.X, corner.Y);

            Assert.True(
                Painting.Same(seen, TranscriptStyle.BackgroundColor),
                $"the card's corner at ({corner.X},{corner.Y}) is {Painting.Html(seen)} and the conversation it stands on is {Painting.Html(TranscriptStyle.BackgroundColor)} - the card is a rectangle");
        }

        var edge = card.GetPixel(FileCard.Width / 2, 0);

        Assert.True(
            Painting.Same(edge, Palette.Hairline),
            $"the card has no edge: along its top it is {Painting.Html(edge)} and the window's hairline is {Painting.Html(Palette.Hairline)}");

        // The edge runs all the way round. A card cut to shape with a region would have corners gone and no line
        // anywhere, so this is the claim that it was drawn.
        // Half-way along each side, where the arcs cannot interfere with the line.
        foreach (var where in new[]
                 {
                     new Point(FileCard.Width / 2, 0),
                     new Point(FileCard.Width / 2, FileCard.Height - 1),
                     new Point(0, FileCard.Height / 2),
                     new Point(FileCard.Width - 1, FileCard.Height / 2),
                 })
        {
            var seen = card.GetPixel(where.X, where.Y);

            Assert.True(
                Painting.Distance(seen, Palette.Hairline) <= 14,
                $"the card has no edge at ({where.X},{where.Y}): {Painting.Html(seen)}, and the window's hairline is {Painting.Html(Palette.Hairline)}");
        }

        // What cannot be shown, and is said rather than asserted: the seam where the card's paper meets the ground
        // it stands on is six units of colour, and the seam where its hairline meets the white outside it is
        // fifteen. Both are inside the ten units a pixel has to move before this suite calls it a different
        // colour, so the anti-aliasing along the arcs is invisible here. The corners being white, and the line
        // running the whole way round, is what the window can prove about them.
    }

    /// <summary>
    /// The three things the mock puts in the card are in it: a mark on a tinted tile, words, and a button.
    /// </summary>
    [Fact]
    public void TheCardCarriesItsMarkItsWordsAndItsButton()
    {
        using var card = Render("lab-results.xlsx", 49_152);

        var tile = CountInk(card, FileCard.Tile, Palette.SelectedWash);
        var mark = CountInk(card, FileCard.Tile, Palette.Primary);

        Assert.True(tile >= FileCard.Tile.Width * FileCard.Tile.Height / 3, $"the tile the mark stands on is barely there: {tile} pixels of {Painting.Html(Palette.SelectedWash)}");
        Assert.True(mark > 24, $"the document mark is not drawn in the window's own blue: {mark} pixels of {Painting.Html(Palette.Primary)}");

        var button = FileCard.Button;

        var face = CountInk(card, button, Palette.Card);
        var arrow = CountInk(card, button, Palette.Primary);

        Assert.True(face > 200, $"the download button has no face: {face} pixels of {Painting.Html(Palette.Card)} inside its box");
        Assert.True(arrow > 20, $"the download button has no arrow: {arrow} pixels of {Painting.Html(Palette.Primary)} inside its box");

        // Words, in the two inks the mock uses.
        var words = FileCard.Words;
        var name = CountInk(card, new Rectangle(words.Left, words.Top, words.Width, 14), Palette.Heading);
        var note = CountInk(card, new Rectangle(words.Left, words.Top + 16, words.Width, 14), Palette.Body);

        Assert.True(name > 60, $"the file's name is not written in the window's darkest ink: {name} pixels of {Painting.Html(Palette.Heading)}");
        Assert.True(note > 40, $"what the file is and how big it is are not written in the window's body ink: {note} pixels of {Painting.Html(Palette.Body)}");
    }

    /// <summary>
    /// The words on the card are drawn in grey, not in coloured subpixels.
    /// </summary>
    /// <remarks>
    /// A card is a picture to the transcript, and a picture is written in twips measured at 96 dots to the inch -
    /// so on any other screen the control stretches the bitmap it was given. Text drawn with the operating system's
    /// subpixel antialiasing (what <c>TextRenderer</c> does) puts red and blue fringes on the left and right of
    /// every stroke; stretched, those fringes separate and the word reads twice, which is what the report called
    /// ghosting. Grey antialiasing survives a stretch: the edges soften evenly and the word stays one word.
    /// </remarks>
    [Fact]
    public void TheWordsOnTheCardAreNotDrawnInColour()
    {
        using var card = Render("lab-results.xlsx", 49_152);

        var words = FileCard.Words;
        var offLine = OffInkLine(card, words, out var worst);

        Assert.True(
            offLine == 0,
            $"{offLine} pixels of the card's words sit away from the line between their ink and the card's paper - "
            + $"the furthest is {worst} - which is how subpixel text looks, and stretched by the transcript that is the ghosting");

        // The measure has to be able to see the thing it forbids, or it measures nothing. Drawn the way the
        // operating system draws text on a screen - ClearType, one colour on one side of a stroke and another on
        // the other side - the same words in the same box are full of pixels off that line.
        using var subpixel = new Bitmap(FileCard.Width, FileCard.Height);

        using (var graphics = Graphics.FromImage(subpixel))
        {
            graphics.Clear(Palette.Paper);
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using var heading = new SolidBrush(Palette.Heading);

            graphics.DrawString(
                "lab-results.xlsx",
                new Font("Segoe UI", 9.75f, FontStyle.Bold),
                heading,
                new PointF(words.Left, words.Top));
        }

        var drawn = OffInkLine(subpixel, words, out _);

        Assert.True(
            drawn > 50,
            $"the measure found only {drawn} pixels off the ink line in text drawn with the operating system's own subpixel antialiasing, so it cannot tell the two ways of drawing apart");
    }

    /// <summary>
    /// The card is made at the dots the screen will draw it at.
    /// </summary>
    /// <remarks>
    /// RTF asks for a picture in twips measured at 96 dots to the inch, so a card made 240 dots wide is drawn 360
    /// dots wide on a 150 percent screen - the control resamples every stroke of every letter, which is how small
    /// text comes to look doubled. Asked for the same box in the same twips, a card drawn at the screen's own dots
    /// needs no resampling at all.
    /// </remarks>
    [Theory]
    [InlineData(1.0)]
    [InlineData(1.25)]
    [InlineData(1.5)]
    public void TheCardArrivesAtTheSizeTheControlWillDrawIt(double scale)
    {
        using var card = FileCard.Render(
            "lab-results.xlsx",
            TranscriptStyle.FileNote(new FileMessage("Harsha", "General", "lab-results.xlsx", 49_152)),
            new Font("Segoe UI", 9.75f, FontStyle.Bold),
            new Font("Segoe UI", 8.25f),
            scale);

        var across = (int)Math.Round(FileCard.Width * scale);
        var down = (int)Math.Round(FileCard.Height * scale);

        Assert.True(
            card.Width == across && card.Height == down,
            $"the transcript will draw the card {across} by {down} dots on this screen, and it was made {card.Width} by {card.Height} - the control resamples the difference");

        // And the words, the mark and the button are where the window says they are, in the same proportion.
        var button = new Rectangle(
            (int)Math.Round(FileCard.Button.Left * scale),
            (int)Math.Round(FileCard.Button.Top * scale),
            (int)Math.Round(FileCard.Button.Width * scale),
            (int)Math.Round(FileCard.Button.Height * scale));

        var face = 0;

        for (var x = button.Left + 3; x < button.Right - 3; x++)
        {
            for (var y = button.Top + 3; y < button.Top + 8; y++)
            {
                if (Painting.Distance(card.GetPixel(x, y), Palette.Card) <= 12)
                {
                    face++;
                }
            }
        }

        Assert.True(
            face > 20,
            $"at {scale:0.##} dots to the inch the download button is not where the window points clicks: {face} pixels of its face in its box");
    }

    /// <summary>
    /// Where the button is drawn is where the window says it is, because a click can only be answered in those
    /// terms: to the text control the whole card is one character.
    /// </summary>
    [Fact]
    public void TheButtonIsWhereTheHitTestThinksItIs()
    {
        using var card = Render("deck.pdf", 4_096);

        var stated = FileCard.Button;

        // Where the card stops being paper and starts being the button, along a line through the button's middle.
        // The box the window points at is where that happens; if it drifted, a click would land on a card and be
        // answered as a button, or the other way about.
        var row = stated.Top + (stated.Height / 2);

        var left = EdgeFrom(card, new Point(stated.Left - 8, row), right: true);
        var right = EdgeFrom(card, new Point(stated.Right + 3, row), right: false);

        Assert.True(
            Math.Abs(left - stated.Left) <= 2,
            $"the window points clicks at x {stated.Left} for the download button, but the button begins at x {left}");

        Assert.True(
            Math.Abs(right - (stated.Right - 1)) <= 2,
            $"the window points clicks up to x {stated.Right - 1} for the download button, but the button ends at x {right}");
    }

    /// <summary>
    /// The words on the card come from the file, not from a picture somebody drew once.
    /// </summary>
    [Fact]
    public void TheWordsOnTheCardComeFromTheFile()
    {
        using var one = Render("lab-results.xlsx", 49_152);
        using var other = Render("deck.pdf", 4_096);

        var words = FileCard.Words;

        Assert.True(
            Differs(one, other, new Rectangle(words.Left, words.Top, words.Width, 14)) > 40,
            "two different file names produce the same words on the card");

        Assert.True(
            Differs(one, other, new Rectangle(words.Left, words.Top + 16, words.Width, 14)) > 30,
            "a spreadsheet and a PDF are described with the same words on the card");
    }

    /// <summary>
    /// A long name stops short of the button instead of running under it.
    /// </summary>
    [Fact]
    public void ALongNameStopsBeforeTheButton()
    {
        using var card = Render("quarterly-comparison-of-laboratory-results-across-all-sites.xlsx", 49_152);

        var words = FileCard.Words;
        var button = FileCard.Button;

        var inked = 0;

        for (var x = button.Left; x < button.Right; x++)
        {
            for (var y = words.Top; y < words.Bottom; y++)
            {
                if (Painting.Same(card.GetPixel(x, y), Palette.Heading))
                {
                    inked++;
                }
            }
        }

        Assert.True(inked == 0, $"{inked} pixels of the file's name are painted where the download button is");
    }

    // ------------------------------------------------------------------ in the window

    /// <summary>
    /// The entry a shared file leaves in the conversation is a card: one picture, no log marker, and something a
    /// pointer can land on.
    /// </summary>
    [Fact]
    public void ASharedFileIsACardInTheConversation()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);

            form.Show();
            Rooms(form).SelectedIndex = 0;

            var job = service.SimulateIncomingFile("deck.pdf", 4_096);
            service.AdvanceFile(job, 4_096);

            var chat = Rt(form);

            Assert.True(
                !chat.Text.Contains("[file]", StringComparison.Ordinal),
                $"the entry still carries the log marker: {Quote(chat.Text)}");

            Assert.True(
                !chat.Text.Contains("4,096", StringComparison.Ordinal),
                $"the entry counts bytes at the reader: {Quote(chat.Text)}");

            Assert.True(
                TranscriptPictures.Content(chat) == 1,
                $"the entry left {TranscriptPictures.Content(chat)} pictures besides the sender's mark, and a card is one");

            // The card is something a right click can do something about, which is what the old caption's
            // "or the line of a shared file" was papering over.
            var card = CardAt(chat, "User 2");

            Assert.True(
                form.CanSaveSharedAt(card),
                "the card is in the transcript but the window does not know it belongs to a file");

            form.Dispose();
        });
    }

    /// <summary>
    /// The card starts on the line under the name, with no empty line between them.
    /// </summary>
    /// <remarks>
    /// The entry used to write a line of words between its headline and its picture - the caption - and the line
    /// stayed when the words moved inside the card. A blank row between a name and the thing the name shared reads
    /// as two entries rather than one, and the mock has the card sitting straight under the sentence.
    /// </remarks>
    [Fact]
    public void TheCardStartsOnTheLineUnderTheName()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);

            form.Show();
            Rooms(form).SelectedIndex = 0;

            var job = service.SimulateIncomingFile("deck.pdf", 4_096);
            service.AdvanceFile(job, 4_096);

            var chat = Rt(form);
            var headline = chat.GetLineFromCharIndex(chat.Text.LastIndexOf("User 2", StringComparison.Ordinal));
            var card = CardAt(chat, "User 2");

            // A line carrying only a picture holds no text, so the card's line is found by its character; what is
            // asked here is that it is the very next line.
            var where = chat.GetLineFromCharIndex(card);

            Assert.True(
                where == headline + 1,
                $"the name is on line {headline} and the card on line {where}: {where - headline - 1} empty line(s) between them");

            form.Dispose();
        });
    }

    /// <summary>
    /// The download button asks where to put the file. A real click, at the pixels the card says the button is.
    /// </summary>
    [Fact]
    public void ClickingTheDownloadButtonAsksWhereToPutTheFile()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new Asking(service);

            form.Show();
            Rooms(form).SelectedIndex = 0;

            var job = service.SimulateIncomingFile("deck.pdf", 4_096);
            service.AdvanceFile(job, 4_096);

            var chat = Rt(form);
            var on = ButtonPoint(chat, CardAt(chat, "User 2"));

            LeftClick(chat, on);

            Assert.True(
                form.Asked.Contains("deck.pdf"),
                $"a click on the download button asked for nothing: the window was asked for nothing at all");

            form.Dispose();
        });
    }

    /// <summary>
    /// A click beside the button is a click on the card, not on the button: it asks for nothing.
    /// </summary>
    [Fact]
    public void AClickBesideTheButtonAsksForNothing()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new Asking(service);

            form.Show();
            Rooms(form).SelectedIndex = 0;

            var job = service.SimulateIncomingFile("deck.pdf", 4_096);
            service.AdvanceFile(job, 4_096);

            var chat = Rt(form);
            var corner = chat.GetPositionFromCharIndex(CardAt(chat, "User 2"));

            LeftClick(chat, new Point(corner.X + 6, corner.Y + (FileCard.Height / 2)));

            Assert.Empty(form.Asked);

            form.Dispose();
        });
    }

    /// <summary>
    /// Over the button the pointer turns into a hand, and off it it turns back.
    /// </summary>
    [Fact]
    public void ThePointerTurnsToAHandOverTheButton()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);

            form.Show();
            Rooms(form).SelectedIndex = 0;

            var job = service.SimulateIncomingFile("deck.pdf", 4_096);
            service.AdvanceFile(job, 4_096);

            var chat = Rt(form);
            var card = CardAt(chat, "User 2");
            var button = ButtonPoint(chat, card);

            // The pointer is a real thing in a real screen, and another window in another test can be under it.
            form.BringToFront();
            form.Activate();
            Pump();

            Hover(chat, new Point(button.X + 4, button.Y + 4));
            var over = chat.Cursor;

            Hover(chat, new Point(chat.GetPositionFromCharIndex(card).X + 6, chat.GetPositionFromCharIndex(card).Y + (FileCard.Height / 2)));
            var off = chat.Cursor;

            Assert.Multiple(
                () => Assert.True(over == Cursors.Hand, $"the pointer stays {over} over the download button, which should say what it is before it is used"),
                () => Assert.True(off != Cursors.Hand, $"the pointer stays a hand off the button too, so nothing distinguishes the target"));

            form.Dispose();
        });
    }

    /// <summary>
    /// A right click on the card still offers the file, in its middle as well as at its start.
    /// </summary>
    [Fact]
    public void ARightClickOnTheCardOffersToSaveThatFile()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);

            form.Show();
            Rooms(form).SelectedIndex = 0;

            var job = service.SimulateIncomingFile("deck.pdf", 4_096);
            service.AdvanceFile(job, 4_096);

            var chat = Rt(form);
            var corner = chat.GetPositionFromCharIndex(CardAt(chat, "User 2"));

            foreach (var where in new[]
                     {
                         new Point(corner.X + 2, corner.Y + 2),
                         new Point(corner.X + (FileCard.Width / 2), corner.Y + (FileCard.Height / 2)),
                         new Point(corner.X + FileCard.Width - 2, corner.Y + FileCard.Height - 2),
                     })
            {
                var menu = RightClick(chat, where);

                Assert.True(menu.Visible, $"a right click at ({where.X},{where.Y}) offers nothing, though the card is there");
                Assert.Equal("Save file to…", menu.Items[0].Text);

                menu.Close();
            }

            form.Dispose();
        });
    }

    /// <summary>
    /// A file is not a picture, and the viewer is for pictures.
    /// </summary>
    [Fact]
    public void ADoubleClickOnTheCardOpensNoViewer()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);

            form.Show();
            Rooms(form).SelectedIndex = 0;

            var job = service.SimulateIncomingFile("deck.pdf", 4_096);
            service.AdvanceFile(job, 4_096);

            var chat = Rt(form);
            var corner = chat.GetPositionFromCharIndex(CardAt(chat, "User 2"));

            DoubleClickAt(chat, new Point(corner.X + (FileCard.Width / 2), corner.Y + (FileCard.Height / 2)));

            Assert.Equal(0, form.OwnedForms.Count(f => f is PictureViewerForm));

            form.Dispose();
        });
    }

    /// <summary>
    /// A photograph keeps its thumbnail, and does not get a card as well.
    /// </summary>
    [Fact]
    public void APictureEntryGetsItsThumbnailAndNotACard()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);

            form.Show();
            Rooms(form).SelectedIndex = 0;

            service.SimulateIncoming(new PictureMessage("User 2", "Room 1", "sunset.png", OnePixelPng()));
            service.SimulateIncomingFile("deck.pdf", 4_096);

            var chat = Rt(form);

            Assert.True(
                chat.Text.Contains("sunset.png · picture", StringComparison.Ordinal),
                $"a photograph's caption is missing: {Quote(chat.Text)}");

            Assert.True(
                !chat.Text.Contains("[image]", StringComparison.Ordinal),
                $"a photograph's entry still carries the log marker: {Quote(chat.Text)}");

            // Two pictures in the transcript: the photograph's own thumbnail, and one card. Not two cards.
            Assert.True(
                TranscriptPictures.Content(chat) == 2,
                $"a photograph and a file together left {TranscriptPictures.Content(chat)} pictures besides their marks, and they should be two");

            form.Dispose();
        });
    }

    // ------------------------------------------------------------------ harness

    /// <summary>A window that says what it was asked to save, instead of opening a folder dialog in a test run.</summary>
    private sealed class Asking : HostForm
    {
        public Asking(IChatService service)
            : base(service)
        {
        }

        public List<string> Asked { get; } = new();

        protected override string? AskForFolder(string fileName)
        {
            Asked.Add(fileName);
            return null;
        }
    }

    private static Bitmap Render(string fileName, long bytes)
        => FileCard.Render(fileName, TranscriptStyle.FileNote(new FileMessage("Harsha", "General", fileName, bytes)), new Font("Segoe UI", 9.75f, FontStyle.Bold), new Font("Segoe UI", 8.25f));

    /// <summary>
    /// The first pixel along a row that is not the card's own paper, walked from <paramref name="from"/>.
    /// </summary>
    private static int EdgeFrom(Bitmap bitmap, Point from, bool right)
    {
        for (var step = 0; step < 24; step++)
        {
            var x = from.X + (right ? step : -step);

            if (Painting.Distance(bitmap.GetPixel(x, from.Y), Palette.Paper) > 10)
            {
                return x;
            }
        }

        return -1;
    }

    /// <summary>
    /// How many pixels in a box sit away from the straight line between the card's paper and the ink they are
    /// written in.
    /// </summary>
    /// <remarks>
    /// Grey antialiasing mixes ink with paper, and a mixture of two colours is always on the line between them.
    /// Subpixel antialiasing lifts one channel at a stroke's left edge and another at its right, and a pixel like
    /// that is off the line however the two colours are mixed - which is why this counts a way of drawing rather
    /// than the window's palette, whose greys are themselves faintly blue.
    /// </remarks>
    private static int OffInkLine(Bitmap bitmap, Rectangle box, out string worst)
    {
        var inks = new[] { Palette.Heading, Palette.Body };
        var count = 0;
        var furthest = 0.0;
        worst = "nothing";

        for (var x = box.Left; x < box.Right; x++)
        {
            for (var y = box.Top; y < box.Bottom; y++)
            {
                var seen = bitmap.GetPixel(x, y);

                if (Painting.Distance(seen, Palette.Paper) <= 12)
                {
                    continue;
                }

                var best = double.MaxValue;
                var toward = Palette.Heading;

                foreach (var ink in inks)
                {
                    var distance = AwayFromMix(seen, Palette.Paper, ink);

                    if (distance < best)
                    {
                        best = distance;
                        toward = ink;
                    }
                }

                if (best > 30)
                {
                    count++;
                }

                if (best > furthest)
                {
                    furthest = best;
                    worst = $"({x},{y}) #{seen.R:X2}{seen.G:X2}{seen.B:X2} against {Painting.Html(toward)} at {best:F1}";
                }
            }
        }

        return count;
    }

    /// <summary>How far a colour sits from the line drawn between two others, in colour space.</summary>
    private static double AwayFromMix(Color seen, Color first, Color second)
    {
        var dx = second.R - first.R;
        var dy = second.G - first.G;
        var dz = second.B - first.B;

        var px = seen.R - first.R;
        var py = seen.G - first.G;
        var pz = seen.B - first.B;

        var length = (dx * dx) + (dy * dy) + (dz * dz);
        // Not integer division: the projection is a fraction of the way along the line, and truncated to
        // zero it would put every pixel at the line's start and call the whole card a measurement.
        var along = length == 0 ? 0d : (double)((px * dx) + (py * dy) + (pz * dz)) / length;

        var ox = px - (along * dx);
        var oy = py - (along * dy);
        var oz = pz - (along * dz);

        return Math.Sqrt((ox * ox) + (oy * oy) + (oz * oz));
    }

    private static string Worst(Bitmap bitmap, Rectangle box)
    {
        var picks = new List<(int cast, string text)>();

        for (var x = box.Left; x < box.Right; x++)
        {
            for (var y = box.Top; y < box.Bottom; y++)
            {
                var seen = bitmap.GetPixel(x, y);
                var cast = Math.Max(Math.Abs(seen.R - seen.B), Math.Max(Math.Abs(seen.R - seen.G), Math.Abs(seen.G - seen.B)));

                if (cast > 24)
                {
                    picks.Add((cast, $"({x},{y}) #{seen.R:X2}{seen.G:X2}{seen.B:X2}"));
                }
            }
        }

        return string.Join(" ", picks.OrderByDescending(p => p.cast).Take(6).Select(p => p.text));
    }
    /// <summary>How many pixels in a box are within a few units of a colour.</summary>
    private static int CountInk(Bitmap bitmap, Rectangle box, Color wanted)
    {
        var count = 0;

        for (var x = box.Left; x < box.Right; x++)
        {
            for (var y = box.Top; y < box.Bottom; y++)
            {
                if (Painting.Distance(bitmap.GetPixel(x, y), wanted) <= 24)
                {
                    count++;
                }
            }
        }

        return count;
    }

    private static int Differs(Bitmap one, Bitmap other, Rectangle box)
    {
        var count = 0;

        for (var x = box.Left; x < box.Right; x++)
        {
            for (var y = box.Top; y < box.Bottom; y++)
            {
                if (Painting.Distance(one.GetPixel(x, y), other.GetPixel(x, y)) > 60)
                {
                    count++;
                }
            }
        }

        return count;
    }

    /// <summary>The character the card for the entry naming this sender was written on.</summary>
    private static int CardAt(RichTextBox chat, string senderInTheEntry)
    {
        var index = chat.Text.LastIndexOf(senderInTheEntry, StringComparison.Ordinal);
        Assert.True(index >= 0, $"there is no {senderInTheEntry} in the transcript");

        // Which of the lines after the headline holds the card is not worth knowing: a RichTextBox keeps an
        // embedded picture out of its plain text, so a line holding only a card reads as empty. The first line
        // after the headline that holds nothing a person typed is the one the card was written on.
        for (var line = chat.GetLineFromCharIndex(index) + 1; line < chat.Lines.Length; line++)
        {
            var start = chat.GetFirstCharIndexFromLine(line);

            if (start <= index || chat.Lines[line].TrimEnd().Length > 0 || chat.Text[start] == (char)10)
            {
                continue;
            }

            return start;
        }

        throw new InvalidOperationException($"no card was written below {senderInTheEntry}");
    }

    /// <summary>
    /// A point inside the card's download button, in the control's own pixels: the RTF asked for the card at 96
    /// dots to the inch, so on this screen it is drawn that many dots bigger or smaller.
    /// </summary>
    private static Point ButtonPoint(RichTextBox chat, int cardAt)
    {
        var corner = chat.GetPositionFromCharIndex(cardAt);
        var each = chat.DeviceDpi / 96d;

        return new Point(
            corner.X + (int)Math.Round((FileCard.Button.Left + (FileCard.Button.Width / 2)) * each),
            corner.Y + (int)Math.Round((FileCard.Button.Top + (FileCard.Button.Height / 2)) * each));
    }

    private static void LeftClick(RichTextBox chat, Point client)
    {
        var screen = chat.PointToScreen(client);
        Cursor.Position = screen;

        var packed = (IntPtr)(((client.Y << 16) | (client.X & 0xFFFF)));

        PostMessage(chat.Handle, WmMouseMove, IntPtr.Zero, packed);
        Pump();
        PostMessage(chat.Handle, WmLButtonDown, (IntPtr)MkLButton, packed);
        Pump();
        PostMessage(chat.Handle, WmLButtonUp, (IntPtr)MkLButton, packed);
        Pump();
    }

    private static void Hover(RichTextBox chat, Point client)
    {
        Cursor.Position = chat.PointToScreen(client);
        PostMessage(chat.Handle, WmMouseMove, IntPtr.Zero, (IntPtr)(((client.Y << 16) | (client.X & 0xFFFF))));
        Pump();
    }

    private static ContextMenuStrip RightClick(RichTextBox chat, Point client)
    {
        var screen = chat.PointToScreen(client);
        Cursor.Position = screen;

        PostMessage(chat.Handle, WmContextMenu, chat.Handle, (IntPtr)(((screen.Y << 16) | (screen.X & 0xFFFF))));
        Pump();

        return chat.ContextMenuStrip ?? throw new InvalidOperationException("the transcript has no menu attached");
    }

    private static void DoubleClickAt(RichTextBox chat, Point client)
    {
        var raise = typeof(Control).GetMethod("OnMouseDoubleClick", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(raise);

        raise!.Invoke(chat, new object?[] { new MouseEventArgs(MouseButtons.Left, 2, client.X, client.Y, 0) });
        Pump();
    }

    private static int EmbeddedPictures(RichTextBox chat)
        => System.Text.RegularExpressions.Regex.Matches(chat.Rtf ?? string.Empty, @"\\pict").Count;

    private static void Pump()
    {
        for (var i = 0; i < 12; i++)
        {
            Application.DoEvents();
            Thread.Sleep(15);
        }
    }

    private static string Quote(string text)
        => '"' + text.Replace('\n', ' ').Replace('\r', ' ').Trim() + '"';

    private static RichTextBox Rt(Control form) => (RichTextBox)form.Controls.Find("rtbChat", true)[0];

    private static ListBox Rooms(Control form) => (ListBox)form.Controls.Find("lstRooms", true)[0];

    private static byte[] OnePixelPng() => Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8DwHwAFAAH/q842iQAAAABJRU5ErkJggg==");
}
