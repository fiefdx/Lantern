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
    /// <param name="scale">
    /// Dots per 96th of an inch on the screen this card is being made for. The card is drawn at the size the
    /// control will draw it at, because RTF asks for a picture in twips measured at 96 dots to the inch: made at
    /// one size and drawn at another, the control resamples every stroke of every letter, and small text that has
    /// been resampled reads as two words lying one on top of the other.
    /// </param>
    /// <remarks>
    /// Caller owns the returned bitmap. Its size is <see cref="Width"/> and <see cref="Height"/> times the scale;
    /// <see cref="InlineFor"/> asks for the unscaled box, so the two agree at every screen scale.
    /// </remarks>
    public static Bitmap Render(string fileName, string details, Font nameFont, Font noteFont, double scale = 1.0)
    {
        var across = Dots(Width, scale);
        var down = Dots(Height, scale);

        var bitmap = new Bitmap(across, down);
        bitmap.SetResolution(96f, 96f);

        using var graphics = Graphics.FromImage(bitmap);

        // The transcript's own white outside the card, so the card is a card standing on the conversation rather
        // than a hole cut in it.
        graphics.Clear(Palette.Card);

        var outline = new Rectangle(0, 0, across - 1, down - 1);

        using (var card = DialogChrome.Rounded(outline, Math.Max(1, Dots(Corner, scale))))
        {
            using var fill = new SolidBrush(Palette.Paper);
            graphics.FillPath(fill, card);

            using var edge = new Pen(Palette.Hairline, 1f);
            graphics.DrawPath(edge, card);
        }

        DrawMark(graphics, fileName, scale);
        DrawWords(graphics, fileName, details, nameFont, noteFont, scale);
        DrawButton(graphics, scale);

        return bitmap;
    }

    /// <summary>The same face, sized for the screen the card is being drawn for.</summary>
    private static Font Scale(Font face, double scale)
        => scale == 1.0
            ? (Font)face.Clone()
            : new Font(face.Name, (float)(face.SizeInPoints * scale), face.Style, face.Unit);

    /// <summary>A length on the card's own scale, in the dots of the screen it is being drawn for.</summary>
    private static int Dots(int design, double scale)
        => Math.Max(1, (int)Math.Round(design * scale));

    private static Rectangle Placed(Rectangle design, double scale)
        => new(Dots(design.Left, scale), Dots(design.Top, scale), Dots(design.Width, scale), Dots(design.Height, scale));

    /// <summary>
    /// RTF for the transcript, or null when GDI+ could not encode the card. Null is not a failure: an entry that
    /// cannot be drawn is still an entry that arrived, and a window that threw here would lose it and everything
    /// said after it.
    /// </summary>
    public static string? InlineFor(string fileName, string details, Font nameFont, Font noteFont, double scale = 1.0)
    {
        using var card = Render(fileName, details, nameFont, noteFont, scale);

        // The box is said in the design's units whatever the pixels are, so the card is drawn one dot for one dot
        // and the hit test, which knows the design, keeps its answer.
        return RtfPicture.Inline(card, Width, Height);
    }

    private static void DrawMark(Graphics graphics, string fileName, double scale)
    {
        var tile = Placed(Tile, scale);

        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        using (var shape = DialogChrome.Rounded(new Rectangle(tile.Left, tile.Top, tile.Width - 1, tile.Height - 1), Math.Max(1, Dots(6, scale))))
        using (var wash = new SolidBrush(Palette.SelectedWash))
        {
            graphics.FillPath(wash, shape);
        }

        // The mark is drawn the size it is drawn: a bitmap blown up two percent loses the corner of a stroke.
        var side = Math.Max(1, Dots(TileSize - 10, scale));
        using var glyph = ToolIcons.Document(side, Palette.Primary);

        graphics.DrawImage(glyph, tile.Left + ((tile.Width - side) / 2), tile.Top + ((tile.Height - side) / 2), side, side);
    }

    private static void DrawWords(Graphics graphics, string fileName, string details, Font nameFont, Font noteFont, double scale)
    {
        var words = Placed(Words, scale);

        // The name is the entry, and it is the one that gets room when there is not enough: a name shortened in
        // the middle is still a name, while a size that lost its unit is a number nobody can use. The words
        // themselves are said by TranscriptStyle, so a card and a sentence about the same file cannot disagree.
        using var nameFace = Scale(nameFont, scale);
        using var noteFace = Scale(noteFont, scale);

        var noteHeight = (int)Math.Ceiling(noteFace.GetHeight(graphics));
        var nameBounds = new RectangleF(words.Left, words.Top, words.Width, words.Height - noteHeight);
        var noteBounds = new RectangleF(words.Left, nameBounds.Bottom, words.Width, noteHeight);

        // Grey antialiasing, and the layout that comes with it. The operating system's own text drawer
        // (TextRenderer) writes subpixel colour - a red edge on the left of a stroke, a blue one on the right -
        // which is what makes text crisp on a fixed grid. A card is not on a fixed grid: it is a picture, written
        // into RTF in twips at 96 dots to the inch, and the control stretches it on every other screen. Stretched,
        // the two colours separate and each word reads twice. Grey has no sides to separate.
        var hint = graphics.TextRenderingHint;
        graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;

        using var layout = new StringFormat(StringFormat.GenericTypographic)
        {
            FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.LineLimit,
            Trimming = StringTrimming.EllipsisCharacter,
            Alignment = StringAlignment.Near,
            LineAlignment = StringAlignment.Near,
        };

        // The name is the entry, and it is the one that gets room when there is not enough: a name shortened in
        // the middle is still a name, while a size that lost its unit is a number nobody can use.
        using (var heading = new SolidBrush(Palette.Heading))
        {
            // The name is cut by the transcript's rule (TranscriptStyle.ShortenName), not by this card's own text
            // layout: one measure of how much of a name fits, applied where a name is written. The layout's
            // ellipsis stays underneath it as a last resort for a font this code has not met.
            graphics.DrawString(TranscriptStyle.ShortenName(fileName), nameFace, heading, nameBounds, layout);
        }

        using (var body = new SolidBrush(Palette.Body))
        {
            graphics.DrawString(details.TrimStart(' ', '·'), noteFace, body, noteBounds, layout);
        }

        graphics.TextRenderingHint = hint;
    }

    private static void DrawButton(Graphics graphics, double scale)
    {
        var button = Placed(Button, scale);

        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        using var shape = DialogChrome.Rounded(new Rectangle(button.Left, button.Top, button.Width - 1, button.Height - 1), Math.Max(1, Dots(6, scale)));

        using (var face = new SolidBrush(Palette.Card))
        {
            graphics.FillPath(face, shape);
        }

        using (var edge = new Pen(Palette.Hairline, 1f))
        {
            graphics.DrawPath(edge, shape);
        }

        // Drawn at the size it is seen at: made larger and shrunk, an arrow this size arrives as a smudge.
        var side = Math.Max(1, Dots(18, scale));

        using var arrow = ToolIcons.Download(side, Palette.Primary);

        graphics.DrawImage(arrow, button.Left + ((button.Width - side) / 2), button.Top + ((button.Height - side) / 2), side, side);
    }
}
