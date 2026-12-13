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
/// <b>What the colour is chosen from.</b> Since v1.8 increment 7 it is chosen from the person's <em>identity</em>
/// — the id of their connection — and before that from their name. Names were always a poor stand-in for people:
/// three blues among an unlimited number of people meant repeats even when every name was different, and two people
/// called Cara got the same disc, the same letter and the same word beside their name, which is to say the window
/// had two rows that said the same thing about two people. The id cannot repeat, and a hue folded out of it is
/// spread over the whole wheel rather than three slots, so people come out different.
/// </para>
/// <para>
/// What the change did not do is make the colour an identity on its own. It is still a repetition-breaker and not a
/// name: it is one hue out of hundreds with no lightness chosen to flatter it, the name is written in full beside it
/// wherever it appears, and <see cref="Lantern.Domain.PersonTag"/> puts a short mark after the name when the name
/// itself is shared. A disc that could be mistaken for somebody else's disc is no longer the only way to tell.
/// </para>
/// <para>
/// Callers pass whatever identity they hold, and the argument is deliberately a plain string: a member row has
/// <see cref="Lantern.Domain.User.ConnectionId"/>, a transcript entry has
/// <see cref="Lantern.Domain.Message.SenderId"/> which may be null on a line from an older build, and both end up
/// here as the same kind of thing — a key that is stable for one person. Passing a name still works and gives the
/// answer a name always gave; it is just no longer the best key available.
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

    /// <summary>How much colour a mark carries. Enough to tell two discs apart, not enough to shout.</summary>
    private const double Saturation = 0.55;

    /// <summary>
    /// The lightness a mark starts at, and the step it is darkened by until the letter in it can be read.
    /// A hue near yellow is bright at any lightness the blues tolerate, so one number cannot serve the wheel.
    /// </summary>
    private const double StartingLightness = 0.40;

    /// <summary>The least contrast the letter must have on the disc it stands on. Small type on a small shape.</summary>
    public const double LeastLetterContrast = 4.5;

    /// <summary>The same identity gets the same colour, in every part of the window and across a refresh.</summary>
    /// <param name="identity">Who the mark is for: their connection id, or their name when that is all there is.</param>
    public static Color Of(string identity) => InkOf(HueOf(identity));

    /// <summary>
    /// The hue a person's mark starts from: somewhere on the wheel, folded out of their identity.
    /// </summary>
    /// <remarks>
    /// Folded with FNV-1a, the same fold <see cref="Lantern.Domain.PersonTag"/> uses, because the two need to agree
    /// about nothing except that a small change of identity should move the answer a lot: two connections belonging
    /// to the same person are not related and should not look alike, and one person reconnecting is a new
    /// connection, a new id, and — correctly — a fresh disc.
    /// </remarks>
    public static double HueOf(string identity)
    {
        var hash = 2166136261u;

        foreach (var character in identity ?? string.Empty)
        {
            hash = (hash ^ character) * 16777619u;
        }

        return hash % 360;
    }

    /// <summary>
    /// An ink of this hue, dark enough to carry the letter that goes on it.
    /// </summary>
    /// <remarks>
    /// The letter is the window's own pale ink, and the contrast rule is the window's own
    /// (<see cref="Palette.Contrast"/>): the disc is darkened a step at a time, at the same saturation, until the
    /// letter clears <see cref="LeastLetterContrast"/> to 1. That is what keeps a yellow disc from arriving as a
    /// pale wash with a letter in it nobody can read, and what makes every disc in the window read as the same kind
    /// of object — an ink of one hue, rather than a colour wheel.
    /// </remarks>
    public static Color InkOf(double hue)
    {
        for (var lightness = StartingLightness; lightness > 0.08; lightness -= 0.02)
        {
            var ink = FromHsl(hue, Saturation, lightness);

            if (Palette.Contrast(Palette.OnDark, ink) >= LeastLetterContrast)
            {
                return ink;
            }
        }

        // The floor is the window's own dark blue, which has carried this letter since the sheet was drawn.
        return Palette.Harbor;
    }

    /// <summary>How far two hues are apart, measured round the shorter way.</summary>
    public static double Apart(double one, double other)
    {
        var gap = Math.Abs(((one - other) % 360 + 360) % 360);

        return gap > 180 ? 360 - gap : gap;
    }

    /// <summary>Hue, saturation and lightness in the 0..1 ranges, out as the RGB the window paints with.</summary>
    private static Color FromHsl(double hue, double saturation, double lightness)
    {
        var h = ((hue % 360) + 360) % 360 / 360.0;
        var s = Math.Clamp(saturation, 0, 1);
        var l = Math.Clamp(lightness, 0, 1);

        if (s == 0)
        {
            var grey = (byte)Math.Round(l * 255);

            return Color.FromArgb(grey, grey, grey);
        }

        var to = (double q, double p, double t) =>
        {
            var channel = t switch
            {
                < 0 => t + 1,
                > 1 => t - 1,
                _ => t,
            };

            return channel switch
            {
                < 1.0 / 6 => p + ((q - p) * 6 * channel),
                < 1.0 / 2 => q,
                < 2.0 / 3 => p + ((q - p) * ((2.0 / 3) - channel) * 6),
                _ => p,
            };
        };

        var upper = lightness < 0.5 ? lightness * (1 + s) : lightness + s - (lightness * s);
        var lower = (2 * lightness) - upper;

        return Color.FromArgb(
            (byte)Math.Round(to(upper, lower, h + (1.0 / 3)) * 255),
            (byte)Math.Round(to(upper, lower, h) * 255),
            (byte)Math.Round(to(upper, lower, h - (1.0 / 3)) * 255));
    }

    /// <summary>The letter carried in the disc.</summary>
    public static char Initial(string nickname)
        => nickname.Length == 0 ? '?' : char.ToUpperInvariant(nickname[0]);

    /// <summary>
    /// The mark of a person whose name is the only thing known about them.
    /// </summary>
    /// <remarks>
    /// The one-argument form is the shape this has always had, and it is still the right answer when a name is all
    /// there is — a line from a build that sends no sender id, a name typed into a test. Where the window does know
    /// who it is looking at, it says so with the two-argument form, because a mark chosen by name is a mark two
    /// people can be given.
    /// </remarks>
    public static Bitmap Render(string identity, double scale = 1.0) => Render(Of(identity), identity, scale);

    /// <summary>
    /// The mark, drawn in an ink somebody else has settled. Caller owns the returned bitmap.
    /// </summary>
    /// <remarks>
    /// For the window that knows which of the room's people this is and has therefore already worked out what they
    /// are wearing - which is every window with a room in front of it, since a room's marks are settled together
    /// rather than one person at a time (<see cref="PersonColours.For"/>). Everything else is the same disc.
    /// </remarks>
    /// <param name="ink">The disc's colour.</param>
    /// <param name="nickname">The name whose initial the disc carries.</param>
    /// <param name="scale">
    /// Dots per 96th of an inch on the screen this mark is going onto. Asked for in <see cref="Size"/> dots by
    /// <see cref="InlineFor"/>, so drawing it at more dots is what keeps the letter crisp on a scaled screen.
    /// </param>
    public static Bitmap Render(Color ink, string nickname, double scale = 1.0)
    {
        var side = Math.Max(1, (int)Math.Round(Size * scale));

        var bitmap = new Bitmap(side, side);
        bitmap.SetResolution(96f, 96f);

        using var graphics = Graphics.FromImage(bitmap);

        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;

        var disc = new Rectangle(0, 0, side - 1, side - 1);

        using (var paint = new SolidBrush(ink))
        {
            graphics.FillEllipse(paint, disc);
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
    /// The mark of a person known only by name, as RTF for the transcript.
    /// </summary>
    public static string? InlineFor(string identity, double scale = 1.0) => InlineFor(Of(identity), identity, scale);

    /// <summary>The mark, in an ink the caller has settled, as RTF for the transcript.</summary>
    public static string? InlineFor(Color ink, string nickname, double scale = 1.0)
    {
        using var mark = Render(ink, nickname, scale);

        return RtfPicture.Inline(mark, Size, Size);
    }

}
