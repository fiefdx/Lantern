using System.Drawing.Drawing2D;

namespace Lantern.UI;

/// <summary>
/// The small page a shared file gets in the transcript (F8).
/// </summary>
/// <remarks>
/// A photo already looks like a photo, and a file looked like a sentence. That made a file the one entry in the
/// window with nothing to point at: right-clicking it meant aiming at a line of text, and a person who has just
/// seen a thumbnail beside every picture reasonably expects something beside every file too.
/// <para>
/// The picture is <em>drawn</em>, not shipped. There is no icon file in the repository to lose, to fail to copy
/// next to <c>Lantern.exe</c> (which is how the sounds nearly arrived), or to look wrong on somebody's display
/// scale; and because it is drawn from the file's own name, <c>deck.pdf</c> and <c>deck.zip</c> are visibly two
/// different things, which a single generic icon cannot manage. The cost of drawing it instead of shipping it is
/// that its colours are a decision in code, so they are named here and measured in a test like every other colour
/// the transcript is made of.
/// </para>
/// </remarks>
public static class FilePlaceholder
{
    /// <summary>
    /// Square-ish, because it is a card with a page on it rather than a page on its own: small enough not to shout
    /// over the message beside it, big enough that the card has air around the page and still reads as a card.
    /// </summary>
    public const int Width = 56;

    public const int Height = 56;

    /// <summary>The air between the card's edge and the page standing on it.</summary>
    public const int PageAir = 8;


    /// <summary>
    /// The card the page is drawn on: the window's pale blue-grey, which is what the mockup's attachment card
    /// measures (#DDE3EA) and what <see cref="Palette.Mist"/> is.
    /// </summary>
    public static readonly Color TileColor = Palette.Mist;

    /// <summary>
    /// The ink of the outline, the fold and the extension: the window's body ink, which is also the ink the
    /// mockup's mark is drawn in (#4A5568).
    /// </summary>
    public static readonly Color InkColor = Palette.Body;

    /// <summary>The suggested lines of writing on the page - decoration, in the window's quiet ink.</summary>
    public static readonly Color RuleColor = Palette.Quiet;

    /// <summary>How round the card is, in the window's one corner.</summary>
    public const int TileCorner = 8;

    /// <summary>
    /// The page: outline, a folded corner, two lines of suggested text, and the extension the file actually has.
    /// </summary>
    /// <remarks>
    /// Caller owns the returned bitmap; <see cref="InlineFor"/> disposes the one it makes.
    /// </remarks>
    public static Bitmap Bitmap(string fileName)
    {
        var bitmap = new Bitmap(Width, Height);
        using var g = Graphics.FromImage(bitmap);

        g.SmoothingMode = SmoothingMode.AntiAlias;

        // The transcript's own white first, so that whatever is left outside the card is the surface the mark
        // stands on rather than a hole cut in it.
        g.Clear(Palette.Card);

        // Then the card: the same pale blue-grey the mockup's attachment is drawn on, with the page on top of it.
        using (var card = DialogChrome.Rounded(new Rectangle(0, 0, Width - 1, Height - 1), TileCorner))
        using (var wash = new SolidBrush(TileColor))
        {
            g.FillPath(wash, card);
        }

        // The page stands in from the card's edge. A pen draws on the line it is given, so every edge of the page
        // is a whole pixel inside the card: a page drawn along the border would arrive with its outline cut away.
        var fold = 11;
        var left = PageAir + 1;
        var top = PageAir;
        var right = Width - PageAir - 1;
        var bottom = Height - PageAir - 1;

        var page = new[]
        {
            new Point(left, top),
            new Point(right - fold, top),
            new Point(right, top + fold),
            new Point(right, bottom),
            new Point(left, bottom),
        };

        using var ink = new Pen(InkColor, 1f);
        using var rule = new Pen(RuleColor, 1f);

        g.FillPolygon(Brushes.White, page);
        g.DrawPolygon(ink, page);


        // The folded corner, which is what makes a rectangle read as a document at thumbnail size.
        g.DrawLines(ink, new[]
        {
            new Point(right - fold, top),
            new Point(right - fold, top + fold),
            new Point(right, top + fold),
        });

        g.DrawLine(rule, left + 6, top + 19, right - 6, top + 19);
        g.DrawLine(rule, left + 6, top + 25, right - 12, top + 25);

        var label = Label(fileName);
        using var font = new Font("Segoe UI", 6.5f, FontStyle.Bold, GraphicsUnit.Point);
        using var text = new SolidBrush(InkColor);

        var measured = g.MeasureString(label, font);
        g.DrawString(
            label,
            font,
            text,
            new PointF(left + ((right - left - measured.Width) / 2f), bottom - measured.Height - 3f));

        return bitmap;
    }

    /// <summary>
    /// RTF for the transcript, or null when GDI+ could not encode the page. Null is not a failure: the entry's
    /// text line is already written, and a window that threw over an icon would lose the file and everything
    /// said after it.
    /// </summary>
    public static string? InlineFor(string fileName)
    {
        using var page = Bitmap(fileName);
        return RtfPicture.Inline(page);
    }

    /// <summary>
    /// What is written on the page: the extension in capitals, or FILE when there is no extension worth
    /// reading. Long ones go to FILE as well - six letters at this size is mud, and mud with a number of
    /// characters in it is not information.
    /// </summary>
    public static string Label(string fileName)
    {
        var extension = Path.GetExtension(fileName ?? string.Empty).TrimStart('.');

        if (extension.Length == 0 || extension.Length > 5 || !extension.All(char.IsLetterOrDigit))
        {
            return "FILE";
        }

        return extension.ToUpperInvariant();
    }
}
