using Lantern.Core;
using Lantern.Domain;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// What a shared file looks like in the conversation, under the new style.
/// </summary>
/// <remarks>
/// <c>Chat window — redesign@1x.png</c> shows the one entry that is not a sentence: a pale rounded card (measured
/// #DDE3EA, which is this window's <see cref="Palette.Mist"/>) with a slate mark drawn on it (#4A5568, which is
/// <see cref="Palette.Body"/>) and the caption <c>whiteboard.jpg · picture</c> under it. The entry the program
/// actually draws had been decided in v1.4, before any of these colours existed: a page outlined in #1F4E79 on a
/// white ground, beside the words <c>[file] deck.pdf (4,096 bytes)</c>. It is the last part of the transcript still
/// wearing the old window.
/// <para>
/// The mock's card centres its mark above its caption, which is a layout a text control cannot do and still keep the
/// words as words. Here the caption stays real text - selectable, right-clickable, readable by anything that reads a
/// screen - and the card becomes the tile the mark is drawn on. That much of the mock is kept: the pale round card,
/// the slate mark on it, the caption naming the file and what it is.
/// </para>
/// </remarks>
public sealed class SharedFileCardTests
{
    /// <summary>
    /// A file is named, told what it is, and sized in words a person would say out loud.
    /// </summary>
    [Fact]
    public void AFileIsNamedAndToldInWords()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);

            form.Show();
            Rooms(form).SelectedIndex = 0;

            var job = service.SimulateIncomingFile("deck.pdf", 4_096);
            service.AdvanceFile(job, 4_096);

            var chat = Rt(form).Text;

            Assert.True(
                chat.Contains("deck.pdf · PDF · 4 KB", StringComparison.Ordinal),
                $"the entry says {Quote(chat)}: it should name the file, say what it is, and give its size the way a person would");

            Assert.True(
                !chat.Contains("[file]", StringComparison.Ordinal),
                $"the entry still carries the log marker: {Quote(chat)}");

            Assert.True(
                !chat.Contains("4,096", StringComparison.Ordinal),
                $"the entry counts bytes at the reader: {Quote(chat)}");

            form.Dispose();
        });
    }

    /// <summary>
    /// The name is the ink of the entry and everything else about it is quieter, the way the clock beside a name is.
    /// </summary>
    [Fact]
    public void TheNameIsInkAndItsDetailsAreQuieter()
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

            var name = chat.Text.IndexOf("deck.pdf", StringComparison.Ordinal);
            var details = chat.Text.IndexOf("· PDF · 4 KB", StringComparison.Ordinal);

            Assert.Multiple(
                () => Assert.True(name >= 0, $"there is no file name in the transcript: {Quote(chat.Text)}"),
                () => Assert.True(details >= 0, $"the transcript does not say what the file is and how big it is: {Quote(chat.Text)}"));

            chat.Select(name, "deck.pdf".Length);
            var inName = chat.SelectionColor;

            chat.Select(details, "· PDF · 4 KB".Length);
            var inDetails = chat.SelectionColor;

            Assert.True(
                Painting.Same(inName, TranscriptStyle.ContentColor),
                $"the file's name is written in {Painting.Html(inName)} rather than the entry's ink, {Painting.Html(TranscriptStyle.ContentColor)}");

            Assert.True(
                Painting.Same(inDetails, TranscriptStyle.NoteColor),
                $"what a file is and how big it is is written in {Painting.Html(inDetails)} rather than the window's quiet ink, {Painting.Html(TranscriptStyle.NoteColor)}");

            form.Dispose();
        });
    }

    /// <summary>
    /// A photograph is captioned the same way, and the mockup's own word for it.
    /// </summary>
    /// <remarks>
    /// The mock's attachment caption is <c>whiteboard.jpg · picture</c>. The program writes <c>[image] sunset.png
    /// (68 bytes)</c> - the same log marker a file had. One caption shape for both kinds of entry is what keeps a
    /// transcript from reading like a protocol trace whenever somebody shares a thing instead of a sentence.
    /// </remarks>
    [Fact]
    public void APictureIsNamedAndToldAsAPicture()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);

            form.Show();
            Rooms(form).SelectedIndex = 0;

            service.SimulateIncoming(new PictureMessage("User 2", "Room 1", "sunset.png", OnePixelPng()));

            var chat = Rt(form).Text;

            Assert.True(
                chat.Contains("sunset.png · picture", StringComparison.Ordinal),
                $"the entry says {Quote(chat)}: a photograph should be named and called a picture");

            Assert.True(
                !chat.Contains("[image]", StringComparison.Ordinal),
                $"the entry still carries the log marker: {Quote(chat)}");

            form.Dispose();
        });
    }

    private static byte[] OnePixelPng() => Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8DwHwAFAAH/q842iQAAAABJRU5ErkJggg==");

    /// <summary>
    /// Sizes are said the way a person says them, and never in bytes.
    /// </summary>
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

    /// <summary>
    /// The page is drawn in the window's own inks, on the window's own pale card.
    /// </summary>
    [Fact]
    public void ThePageIsDrawnInTheWindowsOwnInks()
    {
        using var page = FilePlaceholder.Bitmap("deck.pdf");

        var body = 0;
        var quiet = 0;
        Color? strayed = null;

        for (var y = 0; y < page.Height; y++)
        {
            for (var x = 0; x < page.Width; x++)
            {
                var seen = page.GetPixel(x, y);

                if (Painting.Distance(seen, Palette.Body) <= 12)
                {
                    body++;
                }
                else if (Painting.Distance(seen, Palette.Quiet) <= 12)
                {
                    quiet++;
                }
                else if (Painting.Distance(seen, Color.FromArgb(0x1F, 0x4E, 0x79)) <= 24
                         || Painting.Distance(seen, Color.FromArgb(0x6E, 0x6E, 0x6E)) <= 12)
                {
                    strayed = seen;
                }
            }
        }

        Assert.True(body > 40, $"the page has hardly any ink in the window's own body colour: {body} pixels");
        Assert.True(quiet > 10, $"the page's suggested lines of writing are not in the window's quiet ink: {quiet} pixels");

        Assert.True(
            strayed is null,
            $"the page is drawn in {Painting.Html(strayed ?? Color.Transparent)}, which is a colour from before this window had a palette");

        // And it can be read where it sits.
        var onTheCard = Palette.Contrast(Palette.Body, FilePlaceholder.TileColor);
        var onPage = Palette.Contrast(Palette.Body, Palette.Card);

        Assert.True(
            onTheCard >= 4.5 && onPage >= 4.5,
            $"the page's ink against its two grounds is {onTheCard:0.##}:1 on the card and {onPage:0.##}:1 on the page, below what reading costs");
    }

    /// <summary>
    /// The page sits on a pale rounded card, as the mockup's attachment does.
    /// </summary>
    [Fact]
    public void ThePageSitsOnAPaleRoundedCard()
    {
        using var page = FilePlaceholder.Bitmap("deck.pdf");

        var surface = TranscriptStyle.BackgroundColor;

        var corners = new[]
        {
            new Point(0, 0),
            new Point(page.Width - 1, 0),
            new Point(0, page.Height - 1),
            new Point(page.Width - 1, page.Height - 1),
        };

        foreach (var corner in corners)
        {
            var seen = page.GetPixel(corner.X, corner.Y);

            Assert.True(
                Painting.Same(seen, surface),
                $"the mark's card is a rectangle: its corner at ({corner.X},{corner.Y}) is {Painting.Html(seen)} and the transcript it stands on is {Painting.Html(surface)}");
        }

        var atTheEdge = Down(page, 0, FilePlaceholder.TileColor, 8);
        var aCornerIn = Down(page, 8, FilePlaceholder.TileColor, 8);

        Assert.True(
            aCornerIn > atTheEdge,
            $"the mark's card does not turn at its corner: column 0 holds {atTheEdge} card pixels and column 8 holds {aCornerIn}");

        Assert.True(
            Painting.Blends(page, FilePlaceholder.TileColor, surface),
            "the mark's card has no grey along its edge, so it was cut out rather than drawn");
    }

    // ------------------------------------------------------------------ harness

    /// <summary>How many pixels in a column, from the top down, are the card's own colour.</summary>
    private static int Down(Bitmap bitmap, int x, Color card, int asFarAs)
    {
        var run = 0;

        for (var y = 0; y <= asFarAs; y++)
        {
            if (Painting.Same(bitmap.GetPixel(x, y), card))
            {
                run++;
            }
        }

        return run;
    }

    private static string Quote(string text)
        => '"' + text.Replace('\n', ' ').Replace('\r', ' ').Trim() + '"';

    private static RichTextBox Rt(Control form) => (RichTextBox)form.Controls.Find("rtbChat", true)[0];

    private static ListBox Rooms(Control form) => (ListBox)form.Controls.Find("lstRooms", true)[0];
}
