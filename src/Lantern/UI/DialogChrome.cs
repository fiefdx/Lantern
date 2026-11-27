using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Lantern.UI;

/// <summary>
/// The shared skin of the program's modal dialogs (v1.8): the two buttons every question offers, and the shape a
/// destructive one draws beside its words.
/// </summary>
/// <remarks>
/// The mockups (<c>docs/ui-design/Dialog — New room@1x.png</c>, <c>Dialog — Delete room@1x.png</c>,
/// <c>Dialog — Quit server@1x.png</c>) draw the same footer in all four: an outlined <c>Cancel</c> and one filled
/// button that names what is about to happen - Signal Blue when the dialog makes something, the darker amber when
/// it destroys something. Keeping that in one place is what stops the fourth dialog being the one that forgot.
/// <para>
/// Two details that are easy to get wrong and are therefore in here rather than in each designer: a flat button
/// needs <see cref="Button.UseVisualStyleBackColor"/> turned off or its <see cref="Button.BackColor"/> is silently
/// ignored, and a button with round corners has to be painted rather than cut - see <see cref="Round"/>.
/// </para>
/// </remarks>
public static class DialogChrome
{
    /// <summary>
    /// How round a button's corners are.
    /// </summary>
    /// <remarks>
    /// Six pixels on a button fifty-four pixels tall - the composer's Send - reads as a rectangle with grit in it.
    /// The mockups draw a corner that is visibly a corner, and it is the same corner everywhere in them, so it is
    /// one number here rather than one per window.
    /// </remarks>
    public const int Corner = 8;

    /// <summary>
    /// The heading face: the dialog's own font, larger and bold. The caller owns what comes back - a font made
    /// here is a handle, and it has to be given back when the window closes.
    /// </summary>
    /// <remarks>
    /// Built from the owner's font rather than from a named family, because the dialogs inherit the font the rest
    /// of the program uses. Naming a family here is how a dialog ends up typeset differently from the window that
    /// opened it.
    /// </remarks>
    public static Font HeadingFont(Control owner)
        => new(owner.Font.FontFamily, owner.Font.Size * 1.35f, FontStyle.Bold);

    /// <summary>The button that does the thing, when the thing builds something.</summary>
    public static void Primary(Button button)
        => Filled(button, Palette.Primary, Palette.PrimaryText);

    /// <summary>
    /// The button that does the thing, when the thing cannot be undone. The darker amber, not the bright accent:
    /// the accent is a highlight and is only 1.9 against white, so it cannot be written on.
    /// </summary>
    public static void Destructive(Button button)
        => Filled(button, Palette.Destructive, Palette.DestructiveText);

    /// <summary>
    /// Cancel. An outline on the same paper as everything around it: present, and the least prominent thing in the
    /// footer, because it is also the button Esc presses.
    /// </summary>
    public static void Quiet(Button button)
        => Quiet(button, button.Parent?.BackColor ?? Palette.Card);

    /// <summary>
    /// Cancel, on a surface named rather than inherited.
    /// </summary>
    /// <remarks>
    /// An outline has no fill of its own: what is inside it is the paper, the wash or the rail it stands on, which
    /// is why the mockup's Cancel reads as part of the footer rather than as a card glued to it. A panel between
    /// the two - the strip the offer buttons live in - has to be told, because it inherits the system's grey.
    /// </remarks>
    public static void Quiet(Button button, Color surface)
        => Round(button, surface, Palette.OnOutline, Palette.Hairline, surface);

    private static void Filled(Button button, Color back, Color text)
        => Round(button, back, text);

    /// <summary>
    /// A button drawn as a shape with corners, standing on the surface it is drawn into.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The obvious way to round a control in Windows Forms is to cut it: give it a rounded
    /// <see cref="Control.Region"/>. That is what these buttons used to have, and it is why their corners looked
    /// wrong rather than merely different. A region has no anti-aliasing, so the curve comes out as a stair of whole
    /// pixels; and the cut is applied to the control's window rather than to what the control paints, so a border
    /// drawn at its edge is sliced in half wherever the drawing and the cut disagree.
    /// </para>
    /// <para>
    /// Painting it is the other way round. The button's own background becomes the surface it stands on - the
    /// footer's paper, the rail's Midnight, the composer's card - so nothing needs cutting: the shape is a path
    /// filled with anti-aliasing over the top, and the words are drawn over that. The button keeps
    /// <see cref="Button.Text"/>, which is what the words are to a person using a screen reader and what every test
    /// in this solution uses to find a button; and a focused button gets a ring drawn inside its shape, because the
    /// cue the control would have drawn for itself is now underneath the fill.
    /// </para>
    /// </remarks>
    public static void Round(Button button, Color fill, Color ink, Color? stroke = null, Color? surface = null)
    {
        var ground = surface ?? button.Parent?.BackColor ?? Palette.Card;

        button.FlatStyle = FlatStyle.Flat;
        button.UseVisualStyleBackColor = false;
        button.FlatAppearance.BorderSize = 0;
        button.BackColor = ground;
        button.ForeColor = ink;

        // A flat button under the pointer washes itself in Windows' own selection blue, which belongs to no part of
        // this window's palette: on a dark rail it turns a button into a blue chip, and it makes the button's colour
        // unmeasurable. The pointer is said what it means instead - the shape, a little raised, a little pressed.
        button.FlatAppearance.MouseOverBackColor = Shift(fill, 0.14);
        button.FlatAppearance.MouseDownBackColor = Shift(fill, -0.14);

        var body = fill;
        var words = ink;
        var edge = stroke;

        // A flat button keeps its fill when it is disabled, which leaves a button that cannot be pressed looking
        // exactly like one that can. The mockups only draw these buttons awake, so the asleep state is said here.
        button.EnabledChanged += (_, _) =>
        {
            body = button.Enabled ? fill : Palette.SelectedOnLight;
            words = button.Enabled ? ink : Palette.Quiet;
            edge = stroke;
            button.Invalidate();
        };

        button.Paint += (sender, e) =>
        {
            var smoothing = e.Graphics.SmoothingMode;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            var outline = new Rectangle(0, 0, button.Width - 1, button.Height - 1);

            using (var shape = Rounded(outline, Math.Min(Corner, button.Height / 2)))
            {
                using (var paint = new SolidBrush(body))
                {
                    e.Graphics.FillPath(paint, shape);
                }

                if (edge is { } line)
                {
                    using var pen = new Pen(line, 1f);
                    e.Graphics.DrawPath(pen, shape);
                }

                if (button.Focused)
                {
                    DrawFocusRing(e.Graphics, button, words);
                }
            }

            DrawWords(e.Graphics, button, words);

            e.Graphics.SmoothingMode = smoothing;
        };
    }

    /// <summary>
    /// The button's words, drawn over the shape. A picture and its words are treated as one block with the picture
    /// in front, which is how the composer's Send is laid out: a plane and then the word, together in the middle.
    /// </summary>
    private static void DrawWords(Graphics graphics, Button button, Color ink)
    {
        var text = button.Text ?? string.Empty;

        if (button.Image is not { } picture || text.Length == 0)
        {
            TextRenderer.DrawText(
                graphics,
                text,
                button.Font,
                button.ClientRectangle,
                ink,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            return;
        }

        var measured = TextRenderer.MeasureText(text, button.Font);
        const int gap = 6;
        var block = picture.Width + gap + measured.Width;
        var left = Math.Max(0, (button.Width - block) / 2);

        graphics.DrawImage(picture, left, (button.Height - picture.Height) / 2, picture.Width, picture.Height);

        TextRenderer.DrawText(
            graphics,
            text,
            button.Font,
            new Rectangle(left + picture.Width + gap, 0, measured.Width + 8, button.Height),
            ink,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }

    /// <summary>The same colour, moved towards white or away from it by a fraction.</summary>
    private static Color Shift(Color colour, double amount)
    {
        var by = (int)Math.Round(255 * amount);

        return Color.FromArgb(
            Math.Clamp(colour.R + by, 0, 255),
            Math.Clamp(colour.G + by, 0, 255),
            Math.Clamp(colour.B + by, 0, 255));
    }

    /// <summary>The focus cue, drawn inside the shape because the control's own cue is under the fill now.</summary>
    private static void DrawFocusRing(Graphics graphics, Button button, Color ink)
    {
        var inside = new Rectangle(3, 3, button.Width - 7, button.Height - 7);

        if (inside.Width <= 0 || inside.Height <= 0)
        {
            return;
        }

        using var ring = Rounded(inside, Math.Max(1, inside.Height / 2));
        using var pen = new Pen(ink, 1f) { DashStyle = DashStyle.Dot };

        graphics.DrawPath(pen, ring);
    }

    /// <summary>
    /// A card: the window's paper behind it, white on top of that, and a hairline round the edge.
    /// </summary>
    /// <remarks>
    /// The paper underneath is not a background. The panel's own rectangle is square and nothing clips it, so the
    /// corners only read as round because what shows through them is the colour the window is sitting on. The
    /// stroke is one pixel inside the panel, which is what keeps the outline from being cut off at the edges.
    /// </remarks>
    public static void Card(PaintEventArgs e, Control surface, int corner)
    {
        var ground = new Rectangle(0, 0, surface.Width, surface.Height);
        var smoothing = e.Graphics.SmoothingMode;

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        using (var paper = new SolidBrush(Palette.Paper))
        {
            e.Graphics.FillRectangle(paper, ground);
        }

        using var shape = Rounded(new Rectangle(0, 0, surface.Width - 1, surface.Height - 1), corner);

        using (var field = new SolidBrush(Palette.Card))
        {
            e.Graphics.FillPath(field, shape);
        }

        using (var edge = new Pen(Palette.Hairline))
        {
            e.Graphics.DrawPath(edge, shape);
        }

        e.Graphics.SmoothingMode = smoothing;
    }

    /// <summary>The rounded rectangle a card, a badge or a band is cut from.</summary>
    public static GraphicsPath Rounded(Rectangle area, int corner)
    {
        var shape = new GraphicsPath();

        shape.AddArc(area.Left, area.Top, corner * 2, corner * 2, 180, 90);
        shape.AddArc(area.Right - corner * 2, area.Top, corner * 2, corner * 2, 270, 90);
        shape.AddArc(area.Right - corner * 2, area.Bottom - corner * 2, corner * 2, corner * 2, 0, 90);
        shape.AddArc(area.Left, area.Bottom - corner * 2, corner * 2, corner * 2, 90, 90);
        shape.CloseFigure();

        return shape;
    }

    /// <summary>: a warning triangle in the warning ink, sitting in a wash of the
    /// accent. The wash is not the message - the triangle and the words beside it are - which is the sheet's rule
    /// that a colour never stands on its own.
    /// </summary>
    public static void WarningBadge(Control surface, PaintEventArgs e)
    {
        var disc = new Rectangle(0, 0, surface.Width, surface.Height);
        var smoothing = e.Graphics.SmoothingMode;

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        using (var wash = new SolidBrush(Palette.AccentWash))
        {
            e.Graphics.FillEllipse(wash, disc);
        }

        // The triangle, a half of the disc wide and tall.
        var mark = new Rectangle(
            disc.Left + (disc.Width / 4),
            disc.Top + (disc.Height / 5),
            disc.Width / 2,
            (disc.Height / 2) + 2);

        var peak = new Point(mark.Left + (mark.Width / 2), mark.Top);
        var left = new Point(mark.Left, mark.Bottom);
        var right = new Point(mark.Right, mark.Bottom);

        using (var warning = new Pen(Palette.AccentInk, 2f) { LineJoin = LineJoin.Round })
        {
            e.Graphics.DrawPolygon(warning, [peak, right, left]);
        }

        // The stroke that makes it a warning rather than a shape: a short bar and the dot under it.
        var bar = new Rectangle(peak.X - 1, peak.Y + 5, 3, mark.Bottom - peak.Y - 11);

        using (var ink = new SolidBrush(Palette.AccentInk))
        {
            e.Graphics.FillRectangle(ink, bar);
            e.Graphics.FillEllipse(ink, peak.X - 1, bar.Bottom + 3, 3, 3);
        }

        e.Graphics.SmoothingMode = smoothing;
    }
}
