using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace Lantern.UI;

/// <summary>
/// The band along the top of a chat window: the program's name, the role this window is playing, and the three
/// things a window is expected to do.
/// </summary>
/// <remarks>
/// <b>Why the window draws its own title.</b> <c>docs/ui-design/Chat window — redesign@1x.png</c> puts the name of
/// the program and a pill of pale amber with the word <c>Host</c> in it along the top of the window. A caption
/// belongs to Windows: its lettering can be reworded, and on Windows 11 the whole bar may be tinted, but no version
/// of Windows lets an application colour one word of it. So the top of this window is drawn here, where the colour
/// is this program's to choose - while <see cref="Form.Text"/> stays "Lantern - Host"/"Lantern - Client", because
/// that is what a taskbar, an Alt+Tab list and a screen reader read.
/// <para>
/// <b>What giving up the frame costs, and how it is paid back.</b> A window with no border has no caption to drag,
/// no edges to resize from, and maximises over the taskbar. All three are answered rather than reimplemented:
/// <see cref="TitleChrome.HitTest"/> tells Windows that this band is a caption and that these pixels are borders,
/// and Windows does the dragging, the snapping, the double-click and the resize; <see
/// cref="TitleChrome.ConstrainToWorkArea"/> keeps a maximised window inside the work area. That is why the band is
/// painted but not moved by hand.
/// </para>
/// </remarks>
public sealed class TitleBar : Panel
{
    /// <summary>How tall the band is in design units.</summary>
    public const int Thickness = 38;

    private readonly string program;
    private readonly string role;
    private readonly TitleButton minimize;
    private readonly TitleButton maximize;
    private readonly TitleButton close;

    private Font? brandFace;
    private Font? roleFace;
    private Rectangle pill;

    /// <summary>Makes the band for one window: what the program is called, and the role this window plays.</summary>
    public TitleBar(string program, string role)
    {
        this.program = program;
        this.role = role;

        Name = "titleBar";
        Dock = DockStyle.Top;
        BackColor = Palette.Card;

        // One name for the whole band, said once, with the role in it: the pill is a picture of a word, and a
        // screen reader should hear the word rather than a shape.
        AccessibleName = $"{program} - {role}";

        minimize = new TitleButton("Minimize", TitleGlyph.Minimize);
        maximize = new TitleButton("Maximize", TitleGlyph.Maximize);
        close = new TitleButton("Close", TitleGlyph.Close);

        minimize.Click += (_, _) => { if (FindForm() is { } window) window.WindowState = FormWindowState.Minimized; };

        maximize.Click += (_, _) =>
        {
            if (FindForm() is { } window)
            {
                window.WindowState = window.WindowState == FormWindowState.Maximized
                    ? FormWindowState.Normal
                    : FormWindowState.Maximized;
            }
        };

        close.Click += (_, _) => FindForm()?.Close();

        Controls.AddRange([minimize, maximize, close]);

        // Sized last: a band that changes size arranges its buttons, and it cannot do that before it has any.
        Height = Thickness;

        DoubleBuffered = true;
    }

    /// <summary>The word this window wears: "Host" or "Client".</summary>
    public string RoleWord => role;

    /// <summary>Where the pill sits inside the band, which is where the role word is read.</summary>
    public Rectangle PillBounds => pill;

    /// <summary>The band's own rectangle in screen pixels.</summary>
    public Rectangle BoundsOnScreen => RectangleToScreen(ClientRectangle);

    public Button MinimizeButton => minimize;

    public Button MaximizeButton => maximize;

    public Button CloseButton => close;

    /// <summary>Whether a point on the screen belongs to one of the band's own controls rather than to the band.</summary>
    public bool HoldsPointer(Point screen) => GetChildAtPoint(PointToClient(screen)) is not null;

    /// <inheritdoc />
    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        Arrange();
    }

    /// <inheritdoc />
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Arrange();
    }

    /// <inheritdoc />
    protected override void OnParentChanged(EventArgs e)
    {
        base.OnParentChanged(e);

        if (FindForm() is { } window)
        {
            window.ClientSizeChanged += (_, _) => SayWhatMaximiseDoes();
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            brandFace?.Dispose();
            roleFace?.Dispose();
        }

        base.Dispose(disposing);
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        var graphics = e.Graphics;
        var dots = Dots;

        // The name of the program, in the ink a heading is written in.
        var brand = BrandFace();
        var across = TextRenderer.MeasureText(graphics, program, brand, Size.Empty, TextFormatFlags.NoPrefix).Width;

        TextRenderer.DrawText(
            graphics,
            program,
            brand,
            new Rectangle(Placed(14), 0, across + 4, Height),
            Palette.Heading,
            Color.Transparent,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

        // The pill the mock paints beside it: pale amber, the word in the darker amber the palette calls Ember.
        // It is drawn here rather than being a label with a background colour for the reason every other rounded
        // thing in this window is - a rectangle clipped to a stadium leaves a serrated edge.
        //
        // The word is set with Graphics.DrawString and grayscale antialiasing, not TextRenderer: ClearType puts
        // red and blue fringes on the edges of letters, and letters standing on a coloured ground take that cast
        // visibly. (The same lesson the file card learnt, see docs/notes/the-new-style.md.)
        var word = RoleFace();
        var lettering = TextRenderer.MeasureText(graphics, role, word, Size.Empty, TextFormatFlags.NoPrefix);

        pill = new Rectangle(
            Placed(14) + across + Placed(10),
            (Height - Placed(20)) / 2,
            lettering.Width + Placed(18),
            Placed(20));

        var smoothing = graphics.SmoothingMode;
        var hint = graphics.TextRenderingHint;

        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;

        using (var ground = new SolidBrush(Palette.AmberWash))
        {
            graphics.FillPath(ground, Stadium(pill));
        }

        using (var ink = new SolidBrush(Palette.Ember))
        {
            var at = new PointF(
                pill.Left + (pill.Width - lettering.Width) / 2f,
                pill.Top + (pill.Height - lettering.Height) / 2f);

            graphics.DrawString(role, word, ink, at);
        }

        graphics.SmoothingMode = smoothing;
        graphics.TextRenderingHint = hint;

        // The band is divided from what it heads, not framed.
        using (var hairline = new Pen(Palette.Hairline))
        {
            graphics.DrawLine(hairline, 0, Height - 1, Width - 1, Height - 1);
        }
    }

    /// <summary>The three buttons stand at the right of the band, where a window's buttons are looked for.</summary>
    private void Arrange()
    {
        if (Width <= 0)
        {
            return;
        }

        var buttonWidth = Placed(34);
        var buttonHeight = Height - Placed(10);
        var top = Placed(5);

        close.SetBounds(Width - buttonWidth, top, buttonWidth, buttonHeight);
        maximize.SetBounds(Width - (buttonWidth * 2), top, buttonWidth, buttonHeight);
        minimize.SetBounds(Width - (buttonWidth * 3), top, buttonWidth, buttonHeight);

        SayWhatMaximiseDoes();
    }

    /// <summary>The middle button says what it will do next: maximise, or put the window back.</summary>
    private void SayWhatMaximiseDoes()
    {
        var full = FindForm()?.WindowState == FormWindowState.Maximized;

        if (maximize.Restore != full)
        {
            maximize.Restore = full;
            maximize.Invalidate();
        }
    }

    private Font BrandFace()
        => brandFace ??= new Font(Font.FontFamily, Font.SizeInPoints * 1.12f, FontStyle.Bold);

    private Font RoleFace()
        => roleFace ??= new Font(Font.FontFamily, Font.SizeInPoints * 0.92f, FontStyle.Bold);

    /// <summary>The band's sizes at the pixels this screen actually has.</summary>
    private int Placed(int design) => Math.Max(1, (int)Math.Round(design * Dots));

    private double Dots => DeviceDpi / 96d;

    private static GraphicsPath Stadium(Rectangle area)
    {
        var path = new GraphicsPath();
        var across = area.Width - 1;
        var down = area.Height - 1;
        var round = Math.Min(down, Math.Min(across, down));

        path.AddArc(area.Left, area.Top, round, round, 90, 180);
        path.AddArc(area.Right - 1 - round, area.Top, round, round, 270, 180);
        path.CloseFigure();

        return path;
    }
}

/// <summary>What a title-band button draws.</summary>
internal enum TitleGlyph
{
    Minimize,
    Maximize,
    Restore,
    Close,
}

/// <summary>
/// One of the three buttons in the title band. They are real buttons - a pointer finds them, and they answer to a
/// click - but they are drawn here, because the flat renderer would fill a rectangle and the mock's band has no
/// rectangles in it.
/// </summary>
internal sealed class TitleButton : Button
{
    private readonly TitleGlyph glyph;
    private bool resting = true;
    private bool pressed;

    internal TitleButton(string what, TitleGlyph glyph)
    {
        this.glyph = glyph;

        Text = string.Empty;
        TabStop = false;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;

        // The theme is made invisible, then the whole square is filled by hand: a flat button paints its own
        // hover before this control's paint runs, and the two would show through each other.
        FlatAppearance.MouseOverBackColor = Palette.Card;
        FlatAppearance.MouseDownBackColor = Palette.Card;
        BackColor = Palette.Card;
        UseVisualStyleBackColor = false;

        AccessibleName = what;

        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);

        MouseEnter += (_, _) =>
        {
            resting = false;
            Invalidate();
        };

        MouseLeave += (_, _) =>
        {
            resting = true;
            pressed = false;
            Invalidate();
        };

        MouseDown += (_, _) =>
        {
            pressed = true;
            Invalidate();
        };

        MouseUp += (_, _) =>
        {
            pressed = false;
            Invalidate();
        };
    }

    /// <summary>
    /// Whether this is the "put the window back" face rather than the "fill the screen" one. It follows the window,
    /// so it is not something a designer should try to remember: hidden from code serialization, which otherwise
    /// wants a serializer for the value (WFO1000).
    /// </summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal bool Restore { get; set; }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        var area = ClientRectangle;

        var destructive = glyph == TitleGlyph.Close || (Restore && glyph == TitleGlyph.Maximize);
        var (ground, ink) = Resting(destroying: destructive);

        using (var paper = new SolidBrush(ground))
        {
            graphics.FillRectangle(paper, area);
        }

        var mark = Math.Max(9, (int)Math.Round(11 * (DeviceDpi / 96d)));
        var middle = new Point(area.Left + (area.Width / 2), area.Top + (area.Height / 2));
        var half = mark / 2;

        var smoothing = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        var weight = (float)Math.Max(1.2, (DeviceDpi / 96d) * 1.2);

        using (var stroke = new Pen(ink, weight) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            switch (Restore ? TitleGlyph.Restore : glyph)
            {
                case TitleGlyph.Minimize:
                    graphics.DrawLine(stroke, middle.X - half, middle.Y, middle.X + half, middle.Y);
                    break;

                case TitleGlyph.Close:
                    graphics.DrawLine(stroke, middle.X - half, middle.Y - half, middle.X + half, middle.Y + half);
                    graphics.DrawLine(stroke, middle.X + half, middle.Y - half, middle.X - half, middle.Y + half);
                    break;

                case TitleGlyph.Maximize:
                    graphics.DrawRectangle(stroke, middle.X - half, middle.Y - half, mark, mark);
                    break;

                case TitleGlyph.Restore:
                    // Two squares, one in front: the mock's window has been filled and can be put back.
                    graphics.DrawRectangle(stroke, middle.X - half + 2, middle.Y - half + 2, mark - 3, mark - 3);
                    graphics.DrawRectangle(stroke, middle.X - half, middle.Y - half, mark - 3, mark - 3);
                    break;
            }
        }

        graphics.SmoothingMode = smoothing;
    }

    /// <summary>
    /// Resting, the button is the band it stands in and answers with its line. A pointer on it answers with a wash
    /// - grey for the two harmless ones, the palette's own destructive amber for the one that ends the chat.
    /// </summary>
    private (Color Ground, Color Ink) Resting(bool destroying)
    {
        if (resting)
        {
            return (Palette.Card, Palette.Body);
        }

        return destroying
            ? (pressed ? Palette.Ember : Palette.AmberWash, pressed ? Palette.Card : Palette.Ember)
            : (pressed ? Palette.Hairline : Palette.Mist, Palette.Heading);
    }
}

/// <summary>
/// The parts of a borderless window that Windows would otherwise not know how to do: which pixels are a caption,
/// which are borders, and how far a maximised window may go.
/// </summary>
internal static class TitleChrome
{
    internal const int WmNcHitTest = 0x0084;
    internal const int WmGetMinMaxInfo = 0x0024;

    internal const int HtClient = 1;
    internal const int HtCaption = 2;
    internal const int HtLeft = 10;
    internal const int HtRight = 11;
    internal const int HtTop = 12;
    internal const int HtTopLeft = 13;
    internal const int HtTopRight = 14;
    internal const int HtBottom = 15;
    internal const int HtBottomLeft = 16;
    internal const int HtBottomRight = 17;

    /// <summary>How far inside the window a pointer has to be before it counts as grabbing an edge.</summary>
    internal const int Edge = 6;

    /// <summary>
    /// What Windows should do with a pointer at a point on the screen: 0 leaves the answer it already gave alone.
    /// A border answers before the band does, so that the top edge of a window is still an edge a person can drag.
    /// </summary>
    internal static int HitTest(TitleBar band, Rectangle window, Point screen)
    {
        var left = screen.X <= window.Left + Edge;
        var right = screen.X >= window.Right - Edge;
        var top = screen.Y <= window.Top + Edge;
        var bottom = screen.Y >= window.Bottom - Edge;

        if (top && left)
        {
            return HtTopLeft;
        }

        if (top && right)
        {
            return HtTopRight;
        }

        if (bottom && left)
        {
            return HtBottomLeft;
        }

        if (bottom && right)
        {
            return HtBottomRight;
        }

        if (left)
        {
            return HtLeft;
        }

        if (right)
        {
            return HtRight;
        }

        if (top)
        {
            return HtTop;
        }

        if (bottom)
        {
            return HtBottom;
        }

        if (band.BoundsOnScreen.Contains(screen) && !band.HoldsPointer(screen))
        {
            // A caption, not a picture of one: Windows drags it, snaps it to the side of the screen, and reads a
            // double-click on it as a maximise, none of which this program would have to write.
            return HtCaption;
        }

        return 0;
    }

    /// <summary>The point a WM_NCHITTEST message is asking about, in screen pixels.</summary>
    internal static Point ScreenOf(System.Windows.Forms.Message message)
        => new(unchecked((short)(message.LParam.ToInt64() & 0xFFFF)), unchecked((short)((message.LParam.ToInt64() >> 16) & 0xFFFF)));

    /// <summary>
    /// How big a maximised window may get. Without a frame Windows maximises to the whole screen, taskbar
    /// included, which would hide the one thing that says the chat is still running.
    /// </summary>
    internal static void ConstrainToWorkArea(System.Windows.Forms.Message message, Control form)
    {
        var area = Screen.FromControl(form).WorkingArea;

        var edges = Marshal.PtrToStructure<MinMaxInfo>(message.LParam);

        edges.MaxPosition = new Point2D(area.Left, area.Top);
        edges.MaxSize = new Point2D(area.Width, area.Height);

        // The smallest window that still shows a column of rooms, a transcript and a composer.
        var narrow = Math.Max(560, (int)Math.Round(560 * (form.DeviceDpi / 96d)));
        var short_ = Math.Max(360, (int)Math.Round(360 * (form.DeviceDpi / 96d)));

        edges.MinTrackSize = new Point2D(narrow, short_);

        Marshal.StructureToPtr(edges, message.LParam, true);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Point2D
    {
        internal int X;
        internal int Y;

        internal Point2D(int x, int y)
        {
            X = x;
            Y = y;
        }
    }

    /// <summary>
    /// Windows' MINMAXINFO, field for field and in its order: reserved, the size a maximised window gets, where it
    /// is put, and the two tracking limits. Reading them out of order is not a compile error and not even a crash -
    /// it is a window maximised off the bottom-right corner of the screen at the size of its minimum, which is what
    /// this was when the two middle fields were swapped.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct MinMaxInfo
    {
        internal Point2D Reserved;
        internal Point2D MaxSize;
        internal Point2D MaxPosition;
        internal Point2D MinTrackSize;
        internal Point2D MaxTrackSize;
    }
}
