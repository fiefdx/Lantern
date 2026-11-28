using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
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

        // A flat button under the pointer fills its whole rectangle - the corners included - with its hover colour.
        // Those corners are the shape's absence, so whatever is painted there is a square with a rounded hole cut in
        // it, which is what the report called "a hovered shadow that is not rounded". The square is therefore kept
        // at the surface colour and the pointer is answered by the shape instead: a little lighter under the
        // pointer, a little darker under the button.
        button.FlatAppearance.MouseOverBackColor = ground;
        button.FlatAppearance.MouseDownBackColor = ground;

        var hot = false;
        var pressed = false;

        button.MouseEnter += (_, _) =>
        {
            hot = true;
            button.Invalidate();
        };

        button.MouseLeave += (_, _) =>
        {
            hot = false;
            pressed = false;
            button.Invalidate();
        };

        button.MouseDown += (_, _) =>
        {
            pressed = true;
            button.Invalidate();
        };

        button.MouseUp += (_, _) =>
        {
            pressed = false;
            button.Invalidate();
        };

        // A flat button keeps its fill when it is disabled, which leaves a button that cannot be pressed looking
        // exactly like one that can. The mockups only draw these buttons awake, so the asleep state is said here.
        button.EnabledChanged += (_, _) => button.Invalidate();

        button.Paint += (sender, e) =>
        {
            var smoothing = e.Graphics.SmoothingMode;

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            // The surface first, over the whole rectangle: the button has already painted its own hover square by
            // the time this runs, and this is what puts the window's paper back where the shape is not.
            using (var floor = new SolidBrush(ground))
            {
                e.Graphics.FillRectangle(floor, button.ClientRectangle);
            }

            var outlined = stroke is { };
            var body = Body(fill, button.Enabled, hot, pressed, outlined);
            var words = button.Enabled ? ink : Palette.Quiet;
            var outline = new Rectangle(0, 0, button.Width - 1, button.Height - 1);

            using (var shape = Rounded(outline, Math.Min(Corner, button.Height / 2)))
            {
                using (var paint = new SolidBrush(body))
                {
                    e.Graphics.FillPath(paint, shape);
                }

                if (stroke is { } line)
                {
                    Outline(e.Graphics, shape, Edge(line, hot, pressed));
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

    /// <param name="outlined">Whether the button has an outline of its own, which decides what answers the pointer.</param>
    private static Color Body(Color fill, bool awake, bool hot, bool pressed, bool outlined)
    {
        if (!awake)
        {
            return Palette.SelectedOnLight;
        }

        if (pressed)
        {
            return Shift(fill, outlined ? -0.04 : -0.10);
        }

        if (!hot)
        {
            return fill;
        }

        // A filled button is its own mass, so the mass lightens. An outlined one is a shape with nothing in it, and
        // its surface is already the palest thing in the window: lightening it is impossible (Shift asks #F6F7F9 for
        // #FFFFFF and gets a wash of nothing), and darkening it enough to see - six parts in a hundred - takes it
        // past the weight of the line round it, so the shape would lose its edge exactly as the pointer arrived.
        // An outline answers with its line instead, and only tints.
        return outlined ? Shift(fill, -0.02) : Shift(fill, 0.10);
    }

    /// <summary>The weight of an outline under the pointer: the line itself is what darkens.</summary>
    private static Color Edge(Color stroke, bool hot, bool pressed)
    {
        if (!hot)
        {
            return stroke;
        }

        return pressed ? Palette.Heading : Palette.Body;
    }

    /// <summary>
    /// The line round a card, a button or a band: one pixel wide, in the window's one hairline colour.
    /// </summary>
    /// <remarks>
    /// Measured against the mockup (<c>Dialog — Delete room@1x.png</c>), the outline of its Cancel button is
    /// #DDE2EA a pixel across and its panel's edge is the same colour again: one hairline for every edge in the
    /// window, which is what <see cref="Palette.Hairline"/> is for. Keeping the pen in one place is what stops the
    /// fifth dialog drawing its edges a pixel heavier than the first four.
    /// <para>
    /// Laying the path down twice was tried, on the theory that an anti-aliased corner carries less ink than a
    /// straight side. It measured as no difference whatever: the darkest pixel on a radius-8 arc already reaches the
    /// stroke's full colour - 1.00 of it, against 1.00 on the sides - and the second pass changed neither number nor
    /// the count of tinted pixels along the turn. One pass it stays, because a drawing should not keep a stroke
    /// nobody can measure.
    /// </para>
    /// </remarks>
    private static void Outline(Graphics graphics, GraphicsPath shape, Color line)
    {
        using var pen = new Pen(line, 1f);

        graphics.DrawPath(pen, shape);
    }

    /// <summary>
    /// The button's words, drawn over the shape. A picture and its words are treated as one block with the picture
    /// in front, which is how the composer's Send is laid out: a plane and then the word, together in the middle.
    /// </summary>
    private static void DrawWords(Graphics graphics, Button button, Color ink)
    {
        var text = button.Text ?? string.Empty;

        if (button.Image is not { } picture)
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

        if (text.Length == 0)
        {
            // A mark on its own, with nothing beside it. The flat button painted its own image before this handler
            // filled the shape over the top, so the mark is drawn here - centred, at the size it was made, which is
            // the size the caller made it for the screen it is going onto.
            graphics.DrawImage(
                picture,
                (button.Width - picture.Width) / 2,
                (button.Height - picture.Height) / 2,
                picture.Width,
                picture.Height);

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

    /// <summary>
    /// The focus cue, drawn inside the shape because the control's own cue is under the fill now.
    /// </summary>
    /// <remarks>
    /// It is drawn round the same corner as the shape it sits in. The first version used half the button's height,
    /// which for a button 36 tall is 18 - so the ring was a capsule inside a shape whose corners are 8: it curved out
    /// where the shape curved in, and the window ended up with two round edges of different radii four pixels apart,
    /// which is what "the round edge colour or thickness looks not the same as other edges" was pointing at. The same
    /// corner, inset, is what makes the two read as one shape rather than two.
    /// </remarks>
    private static void DrawFocusRing(Graphics graphics, Button button, Color ink)
    {
        const int inset = 4;

        var inside = new Rectangle(inset, inset, button.Width - (2 * inset) - 1, button.Height - (2 * inset) - 1);

        if (inside.Width <= 0 || inside.Height <= 0)
        {
            return;
        }

        var corner = Math.Max(1, Math.Min(Corner, button.Height / 2) - inset);

        using var ring = Rounded(inside, corner);
        using var pen = new Pen(ink, 1f) { DashStyle = DashStyle.Dot };

        graphics.DrawPath(pen, ring);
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

        Outline(e.Graphics, shape, Palette.Hairline);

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
    /// <summary>
    /// Puts a field's line of words in the middle of the field rather than at the top of it.
    /// <para>
    /// A Windows edit control fills whatever height it is given and lays its first line at the top of that height,
    /// so a field made taller than the words it holds - as the mockup's fields are, and as a field has to be to be
    /// pointable - shows its words sitting on the floor. The control's own answer is the formatting rectangle:
    /// EM_SETRECTNP moves the rectangle the text is laid out in and nothing else, and it works on a multiline
    /// edit, which is why these one-line fields are marked multiline.
    /// </para>
    /// </summary>
    public static void CentreLine(TextBox field)
    {
        ArgumentNullException.ThrowIfNull(field);

        if (!field.IsHandleCreated)
        {
            return;
        }

        var height = field.ClientSize.Height;
        var line = field.Font.Height;

        if (height <= line)
        {
            return;
        }

        var inset = (height - line) / 2;

        // Asked for before it is moved, for two reasons: the rectangle the control chose carries its own insets at
        // the sides, which are nobody's business to change; and a rectangle the edit has not worked out yet is not
        // one it will accept a replacement for - setting it straight from thin air does nothing at all.
        var area = new RECT();

        SendMessage(field.Handle, EmGetRect, IntPtr.Zero, ref area);

        // Not the mirror of the top: the edit refuses a rectangle no taller than one line, and a field only a line
        // or two taller than its words produces exactly that when the inset is applied to both edges. The bottom
        // gets its line and a little air, and the control clamps the rest.
        area.Top = inset;
        area.Bottom = Math.Min(height, inset + line + 4);

        SendMessage(field.Handle, EmSetRect, IntPtr.Zero, ref area);
    }

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, ref RECT lParam);

    private const int EmGetRect = 0x00B2;
    private const int EmSetRect = 0x00B3;

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    public static void WarningBadge(Control surface, PaintEventArgs e)
    {
        var side = Math.Min(surface.Width, surface.Height);
        var smoothing = e.Graphics.SmoothingMode;

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        using (var wash = new SolidBrush(Palette.AccentWash))
        {
            e.Graphics.FillEllipse(wash, 0, 0, side, side);
        }

        // The triangle, set inside the disc rather than against it. Its base sits a little above the badge's middle
        // so the disc's curve stays visible underneath, which is what makes the mark read as a warning rather than
        // as a shape on a coloured square.
        var middle = side / 2;
        var peakY = (int)Math.Round(side * 0.25);
        var baseY = (int)Math.Round(side * 0.70);
        var halfBase = (int)Math.Round(side * 0.30);

        var peak = new Point(middle, peakY);
        var left = new Point(middle - halfBase, baseY);
        var right = new Point(middle + halfBase, baseY);

        using (var warning = new Pen(Palette.AccentInk, Math.Max(1.6f, side * 0.045f)) { LineJoin = LineJoin.Round })
        {
            e.Graphics.DrawPolygon(warning, [peak, right, left]);
        }

        // The stroke that makes it a warning rather than a shape: the bar and the dot under it, laid out inside the
        // triangle rather than on top of it. Near the peak the triangle is only a few dots across, so a bar of any
        // width laid on there runs out through both sides - and a dot placed by arithmetic rather than by eye ends
        // up on the base line, where the two merge into one blob.
        var height = baseY - peakY;
        var barTop = peakY + (int)Math.Round(height * 0.42);
        var barBottom = peakY + (int)Math.Round(height * 0.66);
        var barWidth = Math.Max(2, (int)Math.Round(side * 0.07));
        var dotWidth = Math.Max(3, (int)Math.Round(side * 0.07));

        using (var ink = new SolidBrush(Palette.AccentInk))
        {
            e.Graphics.FillRectangle(ink, middle - barWidth / 2, barTop, barWidth, barBottom - barTop + 1);
            e.Graphics.FillEllipse(ink, middle - dotWidth / 2, barBottom + 2, dotWidth, dotWidth);
        }

        e.Graphics.SmoothingMode = smoothing;
    }
}
