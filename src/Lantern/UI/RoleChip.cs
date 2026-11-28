using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Lantern.UI;

/// <summary>
/// The word that says which window this is - <c>Host</c> or <c>Client</c> - worn as a pill of pale amber with the
/// word in the darker amber of the palette, the way <c>docs/ui-design/Chat window — redesign@1x.png</c> puts it in
/// the band beside the name of the program.
/// </summary>
/// <remarks>
/// It sits in the menu strip because that is the band this program owns. The title bar is drawn by Windows: its
/// lettering can be changed, and it is (see the two role forms), but it cannot be coloured, and a role that is only
/// a letter-case difference is easy to miss on a taskbar.
///
/// A word about the window, not a control: nothing happens when it is pointed at or pressed, and it carries the
/// same <see cref="ToolStripItem.AccessibleName"/> it shows, so a screen reader is told the same thing a pair of
/// eyes is.
///
/// Drawn rather than a <see cref="ToolStripLabel"/> with a background colour, for the reason every other rounded
/// thing in this window is drawn: the flat renderer fills a rectangle, and clipping it to a shape leaves a serrated
/// edge.
/// </remarks>
public sealed class RoleChip : ToolStripItem
{
    /// <summary>Amber ground the word sits on, measured off the mockup's pill (#FDF1DC).</summary>
    public static Color Wash => Palette.AmberWash;

    /// <summary>The word itself, in the palette's amber - the same ink as "Receiving" in the members column.</summary>
    public static Color Ink => Palette.Ember;

    private const int PadAcross = 9;
    private const int PadDown = 3;

    private readonly Font face;
    private string role = string.Empty;

    public RoleChip(string role)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(role);

        Name = "roleChip";
        AccessibleName = role.Trim();
        Overflow = ToolStripItemOverflow.Never;
        AutoSize = false;

        face = new Font("Segoe UI", 8.25f, FontStyle.Bold);

        SetRole(role);
    }

    /// <summary>The word on the pill, with the first letter capital and the rest small.</summary>
    public void SetRole(string role)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(role);

        this.role = role.Trim();
        Text = this.role;
        AccessibleName = this.role;

        var measured = TextRenderer.MeasureText(this.role, face);

        Size = new Size(measured.Width + (2 * PadAcross), measured.Height + (2 * PadDown));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);

        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        using (var ground = new SolidBrush(Wash))
        using (var pill = Pill(bounds))
        {
            graphics.FillPath(ground, pill);
        }

        TextRenderer.DrawText(
            graphics,
            role,
            face,
            bounds,
            Ink,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }

    /// <summary>A stadium: two half-circles at the ends of a rectangle, which is what a pill is.</summary>
    private static GraphicsPath Pill(Rectangle bounds)
    {
        var path = new GraphicsPath();
        var down = bounds.Height - 1;

        path.AddArc(bounds.Left, bounds.Top, down, down, 90, 180);
        path.AddArc(bounds.Right - 1 - down, bounds.Top, down, down, 270, 180);
        path.CloseFigure();

        return path;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            face.Dispose();
        }

        base.Dispose(disposing);
    }
}
