using System.Text;
using Lantern.Domain;

namespace Lantern.UI;

/// <summary>
/// The one place that knows how to put a picture inside a <see cref="RichTextBox"/> (F7).
/// <para>
/// A RichTextBox has no "insert image" call. It shows a picture only when it is handed RTF containing
/// a <c>\pict</c> group, so the thumbnail is re-encoded as PNG and written as hex inside that group.
/// Re-encoding whatever format arrived (JPEG, GIF, BMP) as PNG means one code path and one picture
/// type on the clipboard of the transcript, at the cost of a few kilobytes - which a 160 pixel
/// thumbnail is not short of anyway.
/// </para>
/// </summary>
public static class RtfPicture
{
    /// <summary>
    /// Twips per screen pixel. RTF measures a picture in twips (1/1440 of an inch) and a bitmap is
    /// 96 to the inch, so 1440 / 96.
    /// </summary>
    public const int TwipsPerPixel = 15;

    /// <summary>
    /// The box, in twips, for a picture that is to come out <paramref name="dots"/> dots wide on a screen drawn at
    /// <paramref name="scale"/> dots to the logical inch.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A box written with <see cref="TwipsPerPixel"/> is 96-dot arithmetic, and RichEdit does not do 96-dot
    /// arithmetic: it lays a picture out in <em>inches</em> and pays whatever the screen charges. Measured on a
    /// 120 dot screen - one face written <c>\picwgoal270\pichgoal330</c>, which is 18 by 22 at 96 dots, and a
    /// reference bar 60 dots across put on the same screen the same way - the bar came out 75 dots wide, exactly
    /// the screen's 1.25. So a box counted in dots is the right size on an unscaled screen and bigger by the scale
    /// on every other one, which is what moved a face off the line it was standing on
    /// (see <see cref="ColorEmoji.InlineRtf(string,int,int,double)"/>).
    /// </para>
    /// <para>
    /// The transcript already knows this about its pictures and multiplies the same factor the other way when it
    /// works out what a click landed on (<c>ChatForm.PictureAtPixel</c>), so the box a picture is written with stays
    /// what it always was: <em>logical</em> pixels, 96 to the inch. What this asks for is the box that comes out a
    /// given number of dots, which is the unit a picture's own artwork is counted in when the artwork was painted for
    /// this screen.
    /// </para>
    /// </remarks>
    public static int Twips(int dots, double scale)
        => Math.Max(1, (int)Math.Round((Math.Max(1, dots) * TwipsPerPixel) / Math.Max(scale, 0.01d)));

    /// <summary>
    /// RTF for one thumbnail, or null when the image cannot be encoded. Returning null rather than
    /// throwing is what lets the transcript fall back to the text line: a picture the sender's camera
    /// produced in a format GDI+ cannot read is still a message that arrived, and a window that threw
    /// here would lose the line and everything after it.
    /// </summary>
    public static string? Inline(Image image) => Group(image) is { } group ? Document([group]) : null;

    /// <summary>
    /// A picture written into a box of the window's choosing rather than its own pixel size.
    /// </summary>
    /// <remarks>
    /// The box is what the control draws in - twips at 96 dots to the inch - and the pixels are what it has to
    /// draw with. Asking for a box and handing over pixels made for that box keeps the drawing one-to-one on the
    /// screen it is meant for, which is the difference between a card with words on it and a card of grey smudges.
    /// </remarks>
    public static string? Inline(Image image, int across, int down)
        => Group(image, across, down) is { } group ? Document([group]) : null;

    /// <summary>
    /// RTF for several pictures side by side, or null if any of them cannot be encoded.
    /// <para>
    /// <b>Several pictures in one document, which is not the same as one document per picture.</b> This is the
    /// difference between three faces arriving and one of them arriving: handing <c>SelectedRtf</c> three complete
    /// RTF documents in a row - which is what a sentence of three emoji used to be, because the header was written
    /// per picture - gets a document read, and what RichEdit does with the second and third is not put them on the
    /// screen. Measured: <c>🙂😀👍</c> came out with <b>one</b> picture in the transcript, so two of the three faces were
    /// simply gone, and the one that survived was whichever RichEdit had settled on.
    /// </para>
    /// <para>
    /// The header belongs to the document and the pictures belong inside it, which is how this writes them.
    /// </para>
    /// </summary>
    public static string? Document(IReadOnlyList<string> groups)
    {
        if (groups.Count == 0)
        {
            return null;
        }

        var rtf = new StringBuilder(4096);
        rtf.Append(@"{\rtf1\ansi\ansicpg1252\deff0\deflang1033");
        rtf.Append(@"\pard\plain\fs20 ");

        foreach (var group in groups)
        {
            rtf.Append(group);
        }

        rtf.Append('}');

        return rtf.ToString();
    }

    /// <summary>
    /// One picture as an RTF group: a <c>\pict</c> and its hex, without a document round it. Null when the image
    /// cannot be encoded, which the caller turns into the text fallback.
    /// </summary>
    public static string? Group(Image image)
    {
        ArgumentNullException.ThrowIfNull(image);

        return Group(image, image.Width, image.Height);
    }

    /// <summary>
    /// One picture asked to be drawn its own size - in dots on a screen drawn at <paramref name="scale"/> dots to
    /// the logical inch, which is the unit the artwork was painted in.
    /// </summary>
    public static string? Group(Image image, double scale)
    {
        ArgumentNullException.ThrowIfNull(image);

        return Group(image, image.Width, image.Height, scale);
    }

    /// <summary>The one picture group, in the box it asks to be drawn in.</summary>
    private static string? Group(Image image, int across, int down) => Group(image, across, down, 1d);

    /// <summary>
    /// The one picture group, in the box its edges come out at on a screen of this scale: <c>across</c> and
    /// <c>down</c> are counted in dots on that screen, not in the 96-to-the-inch pixels RTF counts in.
    /// </summary>
    /// <remarks>
    /// The arithmetic of the picture itself is unchanged - the artwork is still the same pixels, drawn once and not
    /// stretched - so a picture written this way at 96 dots is the same picture, byte for byte, as the one the doors
    /// above write.
    /// </remarks>
    public static string? Group(Image image, int across, int down, double scale)
    {
        byte[] png;

        try
        {
            using var buffer = new MemoryStream();
            image.Save(buffer, System.Drawing.Imaging.ImageFormat.Png);
            png = buffer.ToArray();
        }
        catch (Exception ex) when (ex is OutOfMemoryException or ArgumentException or System.Runtime.InteropServices.ExternalException)
        {
            return null;
        }

        if (png.Length == 0)
        {
            return null;
        }

        var width = Math.Max(1, image.Width);
        var height = Math.Max(1, image.Height);

        var rtf = new StringBuilder(png.Length * 2 + 256);
        rtf.Append(@"{\pict\pngblip");
        rtf.Append(@"\picw").Append(width);
        rtf.Append(@"\pich").Append(height);
        rtf.Append(@"\picwgoal").Append(Twips(across, scale));
        rtf.Append(@"\pichgoal").Append(Twips(down, scale));
        rtf.Append(' ');

        foreach (var b in png)
        {
            rtf.Append(b.ToString("x2"));
        }

        rtf.Append('}');

        return rtf.ToString();
    }

    /// <summary>
    /// A picture message's thumbnail as RTF, with the box in pixels that RTF tells the control to draw it in, or
    /// null when there is no decodable image to show. The thumbnail is disposed here: the caller gets text, not a
    /// bitmap to look after.
    /// </summary>
    /// <remarks>
    /// The box comes back with the text because whoever puts a photograph into a transcript is the same person who
    /// then has to know where its edges are. A double click arrives in pixels and RichEdit stops answering for an
    /// inline picture once the click is past its middle, so whether a click was on a photograph is not a question
    /// the character index can answer on its own - and asking it later means decoding the photograph again to
    /// measure it, which is the sort of thing that turns a double click into a wait on a big image.
    /// </remarks>
    public static Thumbnail? InlineFor(PictureMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);

        var thumbnail = message.ToThumbnail();

        if (thumbnail is null)
        {
            return null;
        }

        try
        {
            return Inline(thumbnail) is { } rtf
                ? new Thumbnail(rtf, thumbnail.Width, thumbnail.Height)
                : null;
        }
        finally
        {
            thumbnail.Dispose();
        }
    }

    /// <summary>
    /// The RTF that draws a thumbnail, and how big a box in pixels it asks for. The box is what the RTF asks for
    /// rather than what the control ends up drawing, which at anything but 96 dots to the inch is a different
    /// number of dots - see <see cref="TwipsPerPixel"/>.
    /// </summary>
    public sealed record Thumbnail(string Rtf, int Across, int Down);
}
