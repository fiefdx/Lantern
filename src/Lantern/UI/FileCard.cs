using System.Drawing.Drawing2D;

namespace Lantern.UI;

/// <summary>
/// The card a shared file is drawn as in the conversation (F8, restyled for v1.8).
/// </summary>
/// <remarks>
/// <para>
/// <c>Chat window — redesign@1x.png</c> shows the one entry that is not a sentence - <c>lab-results.xlsx</c> - as a
/// row: a document mark on a pale blue tile at the left, the file's name in the darkest ink with
/// <c>48 KB · Excel workbook</c> under it in grey, and a square download button at the right, all of it inside a
/// pale card with a hairline round it. Measured from the mock and matched to this window's tokens:
/// </para>
/// <list type="table">
/// <item><term>card</term><description>240 × 46, filled #F6F7F9 (<see cref="Palette.Paper"/>), hairline #E8ECF1 (<see cref="Palette.Hairline"/>), corners about 6-8 - this window's 8</description></item>
/// <item><term>tile</term><description>about 30 square, filled #E3ECFB (<see cref="Palette.SelectedWash"/>), mark in #1F5ED6 (<see cref="Palette.Primary"/>)</description></item>
/// <item><term>name</term><description>bold, #0E1A2B (<see cref="Palette.Heading"/>)</description></item>
/// <item><term>its details</term><description>#4A5568 (<see cref="Palette.Body"/>), size first then what the file is</description></item>
/// <item><term>button</term><description>24-28 square, white with a hairline, arrow in <see cref="Palette.Primary"/></description></item>
/// </list>
/// <para>
/// The whole row is one picture, which is a decision with a cost and it is recorded here rather than hidden: the
/// file's name is no longer text in the transcript, so it cannot be selected or copied out of the window, and a
/// search of the transcript's text would not find it. What it buys is the download button - a control cannot live
/// inside a RichTextBox, and the mock's row is not a row of text but a thing with a shape and a target. The name
/// is still said where it matters: on the card, and in the folder dialog the button opens.
/// </para>
/// <para>
/// Drawn in code, as the rest of the window's artwork is: no image file to lose next to <c>Lantern.exe</c>, the
/// colours are tokens rather than a picture's pixels, and every one of them can be measured in a test.
/// </para>
/// </remarks>
public static class FileCard
{
    /// <summary>The row's size, from the mock at the scale this window runs at.</summary>
    public const int Width = 240;

    public const int Height = 46;

    /// <summary>The window's one corner, for the card itself.</summary>
    public const int Corner = 8;

    /// <summary>How far the tile and the button stand in from the card's edge.</summary>
    public const int Inset = 8;

    public const int TileSize = 30;

    public const int ButtonSize = 28;

    /// <summary>The tile the document mark stands on.</summary>
    public static Rectangle Tile => new(Inset, (Height - TileSize) / 2, TileSize, TileSize);

    /// <summary>
    /// The download button, in the card's own pixels. Hit testing needs it: the card is one picture to the text
    /// control, so the only way to know a pointer was on the button is to know where the button was drawn.
    /// </summary>
    public static Rectangle Button => new(Width - Inset - ButtonSize, (Height - ButtonSize) / 2, ButtonSize, ButtonSize);

    /// <summary>Where the file's name and its details are written.</summary>
    public static Rectangle Words => new(Tile.Right + 12, 6, Button.Left - 14 - (Tile.Right + 12), Height - 12);

    /// <summary>
    /// The row for one file: card, tile, mark, name, size and kind, and the button that asks where to put it.
    /// </summary>
    /// <remarks>
    /// Caller owns the returned bitmap. It is stamped at 96 dots to the inch so <see cref="RtfPicture"/>'s mapping
    /// (15 twips to the pixel) puts it on the screen exactly this many pixels wide and tall.
    /// </remarks>
    public static Bitmap Render(string fileName, string details, Font nameFont, Font noteFont)
    {
        var bitmap = new Bitmap(Width, Height);
        bitmap.SetResolution(96f, 96f);

        using var graphics = Graphics.FromImage(bitmap);

        // The transcript's own white outside the card, so the card is a card standing on the conversation rather
        // than a hole cut in it.
        graphics.Clear(Palette.Card);

        var outline = new Rectangle(0, 0, Width - 1, Height - 1);

        using (var card = DialogChrome.Rounded(outline, Corner))
        {
            using var fill = new SolidBrush(Palette.Paper);
            graphics.FillPath(fill, card);

            using var edge = new Pen(Palette.Hairline, 1f);
            graphics.DrawPath(edge, card);
        }

        DrawMark(graphics, fileName);
        DrawWords(graphics, fileName, details, nameFont, noteFont);
        DrawButton(graphics);

        return bitmap;
    }

    /// <summary>
    /// RTF for the transcript, or null when GDI+ could not encode the card. Null is not a failure: an entry that
    /// cannot be drawn is still an entry that arrived, and a window that threw here would lose it and everything
    /// said after it.
    /// </summary>
    public static string? InlineFor(string fileName, string details, Font nameFont, Font noteFont)
    {
        using var card = Render(fileName, details, nameFont, noteFont);

        return RtfPicture.Inline(card);
    }

    private static void DrawMark(Graphics graphics, string fileName)
    {
        var tile = Tile;

        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        using (var shape = DialogChrome.Rounded(new Rectangle(tile.Left, tile.Top, tile.Width - 1, tile.Height - 1), 6))
        using (var wash = new SolidBrush(Palette.SelectedWash))
        {
            graphics.FillPath(wash, shape);
        }

        // The mark is drawn the size it is drawn: a bitmap blown up two percent loses the corner of a stroke.
        var side = tile.Width - 10;
        using var glyph = ToolIcons.Document(side, Palette.Primary);

        graphics.DrawImage(glyph, tile.Left + ((tile.Width - side) / 2), tile.Top + ((tile.Height - side) / 2), side, side);
    }

    private static void DrawWords(Graphics graphics, string fileName, string details, Font nameFont, Font noteFont)
    {
        var words = Words;

        // The name is the entry, and it is the one that gets room when there is not enough: a name shortened in
        // the middle is still a name, while a size that lost its unit is a number nobody can use. The words
        // themselves are said by TranscriptStyle, so a card and a sentence about the same file cannot disagree.
        var noteHeight = TextRenderer.MeasureText("g", noteFont).Height;
        var nameBounds = new Rectangle(words.Left, words.Top, words.Width, words.Height - noteHeight);
        var noteBounds = new Rectangle(words.Left, nameBounds.Bottom, words.Width, noteHeight);

        const TextFormatFlags flags = TextFormatFlags.SingleLine
            | TextFormatFlags.EndEllipsis
            | TextFormatFlags.Left
            | TextFormatFlags.Top;

        TextRenderer.DrawText(graphics, fileName, nameFont, nameBounds, Palette.Heading, flags);
        TextRenderer.DrawText(graphics, details.TrimStart(' ', '·'), noteFont, noteBounds, Palette.Body, flags);
    }

    private static void DrawButton(Graphics graphics)
    {
        var button = Button;

        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        using var shape = DialogChrome.Rounded(new Rectangle(button.Left, button.Top, button.Width - 1, button.Height - 1), 6);

        using (var face = new SolidBrush(Palette.Card))
        {
            graphics.FillPath(face, shape);
        }

        using (var edge = new Pen(Palette.Hairline, 1f))
        {
            graphics.DrawPath(edge, shape);
        }

        // Drawn at the size it is seen at: made larger and shrunk, an arrow this size arrives as a smudge.
        var side = 18;

        using var arrow = ToolIcons.Download(side, Palette.Primary);

        graphics.DrawImage(arrow, button.Left + ((button.Width - side) / 2), button.Top + ((button.Height - side) / 2), side, side);
    }
}
