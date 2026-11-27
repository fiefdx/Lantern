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
/// ignored, and a button with round corners needs its region rebuilt whenever its size changes - including when
/// the system font scale changes, which is when the corners otherwise go square again.
/// </para>
/// </remarks>
public static class DialogChrome
{
    /// <summary>How round a dialog button's corners are.</summary>
    public const int Corner = 6;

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
    {
        button.FlatStyle = FlatStyle.Flat;
        button.UseVisualStyleBackColor = false;
        button.BackColor = Palette.Card;
        button.ForeColor = Palette.OnOutline;
        button.FlatAppearance.BorderColor = Palette.Hairline;
        button.FlatAppearance.BorderSize = 1;
        RoundCorners(button);
        button.SizeChanged += (_, _) => RoundCorners(button);
    }

    private static void Filled(Button button, Color back, Color text)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.UseVisualStyleBackColor = false;
        button.BackColor = back;
        button.ForeColor = text;
        button.FlatAppearance.BorderSize = 0;
        RoundCorners(button);
        button.SizeChanged += (_, _) => RoundCorners(button);

        // A flat button keeps its fill when it is disabled, which leaves a button that cannot be pressed looking
        // exactly like one that can. The mockups only draw these buttons awake, so the asleep state is said here.
        button.EnabledChanged += (_, _) =>
        {
            button.BackColor = button.Enabled ? back : Palette.SelectedOnLight;
            button.ForeColor = button.Enabled ? text : Palette.Quiet;
        };
    }

    /// <summary>
    /// Cuts a button to a rounded rectangle, which is how the mockups draw them. The corners show whatever the
    /// button is standing on - the footer's paper - so this only looks right on a button whose parent is known.
    /// </summary>
    public static void RoundCorners(Button button)
    {
        if (button.Width <= 0 || button.Height <= 0)
        {
            return;
        }

        using var shape = new GraphicsPath();
        shape.AddArc(0, 0, Corner * 2, Corner * 2, 180, 90);
        shape.AddArc(button.Width - Corner * 2, 0, Corner * 2, Corner * 2, 270, 90);
        shape.AddArc(button.Width - Corner * 2, button.Height - Corner * 2, Corner * 2, Corner * 2, 0, 90);
        shape.AddArc(0, button.Height - Corner * 2, Corner * 2, Corner * 2, 90, 90);
        shape.CloseFigure();

        button.Region = new Region(shape);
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
