using System.Drawing.Drawing2D;

namespace Lantern.UI;

/// <summary>
/// One person's mark: a filled disc in one of the window's three blues, with the first letter of their name in it.
/// </summary>
/// <remarks>
/// <para>
/// The people column has drawn this mark since v1.8 increment 3, and <c>Chat window — redesign@1x.png</c> gives the
/// same mark to every entry in the conversation, standing in the gutter to the left of the sender's name. One
/// person, one mark, drawn in one place: the column paints it into its row and the transcript writes it into the
/// entry as a picture, which is the only way a shape can live inside a rich text box.
/// </para>
/// <para>
/// The colour is chosen from the name, so the same person is the same colour in both places and across a refresh.
/// It is not an identity - three blues for an unlimited number of people means repeats - and the name is written in
/// full beside the mark wherever it appears, which is what makes a repeat a repetition rather than a confusion.
/// </para>
/// <para>
/// The bitmap is made with air at its corners rather than a filled box: a picture in a transcript is a rectangle
/// of pixels, and only transparency keeps a round mark from arriving as a square one.
/// </para>
/// </remarks>
public static class PersonMark
{
    /// <summary>The mark's size on the card's own scale - the same disc the people column draws.</summary>
    public const int Size = 22;

    /// <summary>The three blues a mark is filled with, darkest first.</summary>
    private static readonly Color[] Discs = [Palette.Midnight, Palette.Harbor, Palette.SignalBlue];

    /// <summary>The same name gets the same mark, in every part of the window and across a refresh.</summary>
    public static Color Of(string nickname)
    {
        var fold = 0;

        foreach (var character in nickname)
        {
            fold = unchecked((fold * 31) + character);
        }

        return Discs[Math.Abs(fold) % Discs.Length];
    }

    /// <summary>The letter carried in the disc.</summary>
    public static char Initial(string nickname)
        => nickname.Length == 0 ? '?' : char.ToUpperInvariant(nickname[0]);

    /// <summary>
    /// The mark, drawn. Caller owns the returned bitmap.
    /// </summary>
    /// <param name="scale">
    /// Dots per 96th of an inch on the screen this mark is going onto. Asked for in <see cref="Size"/> dots by
    /// <see cref="InlineFor"/>, so drawing it at more dots is what keeps the letter crisp on a scaled screen.
    /// </param>
    public static Bitmap Render(string nickname, double scale = 1.0)
    {
        var side = Math.Max(1, (int)Math.Round(Size * scale));

        var bitmap = new Bitmap(side, side);
        bitmap.SetResolution(96f, 96f);

        using var graphics = Graphics.FromImage(bitmap);

        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;

        var disc = new Rectangle(0, 0, side - 1, side - 1);

        using (var ink = new SolidBrush(Of(nickname)))
        {
            graphics.FillEllipse(ink, disc);
        }

        using var letter = new SolidBrush(Palette.OnDark);
        using var face = new Font("Segoe UI", (float)(8.25 * scale), FontStyle.Bold, GraphicsUnit.Point);

        var layout = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.None,
            FormatFlags = StringFormatFlags.NoWrap,
        };

        // The letter is centred on the disc by its own ink box, since a typographic line box sits below the
        // middle of a round shape otherwise.
        var middle = new RectangleF(0, 0, side, side);

        graphics.DrawString(Initial(nickname).ToString(), face, letter, middle, layout);

        return bitmap;
    }

    /// <summary>
    /// The mark as RTF for the transcript, asked for in the design's box whatever its pixels are. Null when GDI+
    /// could not encode it, and an entry without its mark is still an entry.
    /// </summary>
    public static string? InlineFor(string nickname, double scale = 1.0)
    {
        using var mark = Render(nickname, scale);

        return RtfPicture.Inline(mark, Size, Size);
    }
}
