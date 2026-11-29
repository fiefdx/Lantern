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

    // Which words, at which size on which kind of screen, the ink rows below were measured for.
    private (int Height, int Dpi, string Words)? measuredFor;
    private (int First, int Last) nameInk;
    private (int First, int Last) roleInk;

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
        var brandWhere = new Rectangle(Placed(14), 0, across + 4, Height);

        TextRenderer.DrawText(
            graphics,
            program,
            brand,
            brandWhere,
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

        // The name is set by a text layout and the pill by arithmetic, and each centres itself in the band in its
        // own way - a line box carries leading above and below the letters, and the two ways of setting letters
        // here disagree about how much, and neither box is the ink. So both are placed from the rows of ink they
        // actually paint: a pill centred on the band leaves its word two dots above the name it stands beside.
        var (name, wordInk) = MeasureInk(brandWhere, brand, lettering, word);
        var middleOfTheName = (name.First + name.Last) / 2f;

        pill = new Rectangle(
            Placed(14) + across + Placed(10),
            (int)Math.Round(middleOfTheName - (Placed(20) - 1) / 2f),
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
            // The word is put where its ink, not its box, comes level with the name's.
            var at = new PointF(
                pill.Left + (pill.Width - lettering.Width) / 2f,
                middleOfTheName - ((roleInk.First + roleInk.Last) / 2f));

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

    /// <summary>
    /// The rows of ink each of the two words paints, measured once for a band of a height on a screen of a density.
    /// <para>
    /// A box of words is not the ink of them. Above the tallest letter there is leading, below the lowest there is
    /// descent, and how much of each depends on which text engine was asked - the name goes through GDI, the word
    /// in the pill through GDI+, because ClearType leaves a colour cast on letters standing on a coloured ground.
    /// Setting the two boxes at the same height therefore puts the words two or three dots apart, and the eye reads
    /// a badge pinned on crooked. The ink is measured once, and the boxes are placed from it.
    /// </para>
    /// </summary>
    private ((int First, int Last) Name, (int First, int Last) Role) MeasureInk(
        Rectangle brandWhere,
        Font brand,
        Size lettering,
        Font word)
    {
        if (measuredFor is { } when && when == (Height, DeviceDpi, program + role))
        {
            return (nameInk, roleInk);
        }

        nameInk = InkRows(
            brandWhere.Width,
            Height,
            0,
            (graphics) => TextRenderer.DrawText(
                graphics,
                program,
                brand,
                new Rectangle(0, 0, brandWhere.Width, Height),
                Palette.Heading,
                Color.Transparent,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix));

        const int Air = 6;

        roleInk = InkRows(
            lettering.Width + (Air * 2),
            lettering.Height + (Air * 2),
            Air,
            (graphics) =>
            {
                using var ink = new SolidBrush(Palette.Ember);
                graphics.DrawString(role, word, ink, new PointF(Air, Air));
            });

        measuredFor = (Height, DeviceDpi, program + role);

        return (nameInk, roleInk);
    }

    /// <summary>
    /// The first and last row that hold ink when a word is drawn onto a card the same colour as the band. The rows
    /// are given back relative to <paramref name="offset"/>, which is where the word was drawn from.
    /// </summary>
    private static (int First, int Last) InkRows(int across, int down, int offset, Action<Graphics> draw)
    {
        using var sheet = new Bitmap(Math.Max(1, across), Math.Max(1, down));

        using (var graphics = Graphics.FromImage(sheet))
        {
            graphics.Clear(Palette.Card);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;

            draw(graphics);
        }

        var first = -1;
        var last = -1;

        for (var y = 0; y < sheet.Height; y++)
        {
            for (var x = 0; x < sheet.Width; x++)
            {
                var here = sheet.GetPixel(x, y);

                if (Math.Abs(here.R - Palette.Card.R) <= 12
                    && Math.Abs(here.G - Palette.Card.G) <= 12
                    && Math.Abs(here.B - Palette.Card.B) <= 12)
                {
                    continue;
                }

                if (first < 0)
                {
                    first = y;
                }

                last = y;
                break;
            }
        }

        return first < 0 ? (offset, offset) : (first - offset, last - offset);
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

    internal const int HtTransparent = -2;

    /// <summary>How far inside the window a pointer has to be before it counts as grabbing an edge.</summary>
    internal const int Edge = 6;

    /// <summary>
    /// Whether a point on the screen lies in the window's own outer ring: the band of pixels that is neither
    /// content nor decoration but the edge a person grabs to resize the window.
    /// </summary>
    internal static bool InRing(Form window, Point screen)
        => screen.X <= window.Left + Edge
        || screen.X >= window.Right - Edge
        || screen.Y <= window.Top + Edge
        || screen.Y >= window.Bottom - Edge;

    /// <summary>
    /// A control that has nothing to say about a pixel, saying so.
    /// <para>
    /// A borderless window is dragged and resized only where it tells Windows that a pixel is caption or border,
    /// and Windows asks the window <i>under the pointer</i> first. Every edge of this window has content standing
    /// at it - room list, members column, menus, status line, the band itself - so each of them would answer "this
    /// is my client area", and the window would be left with no edge to grab and no caption to drag. A child window
    /// that answers <c>HTTRANSPARENT</c> has the same question asked of its parent, which is where <see
    /// cref="HitTest"/> lives.
    /// </para>
    /// <para>
    /// This is fitted to controls with <see cref="NativeWindow"/> rather than by giving each one a subclass: the
    /// rule is a single rule - a control hands over the window's ring and nothing else - and it has to hold alike
    /// for a list box, a menu strip, a label and a panel.
    /// </para>
    /// </summary>
    internal sealed class EdgeRelay : NativeWindow
    {
        private readonly Control owner;
        private readonly Form window;

        /// <summary>Other pixels this control hands to the window - for the title band, its own caption.</summary>
        private readonly Func<Point, bool>? aside;

        internal EdgeRelay(Control owner, Form window, Func<Point, bool>? aside = null)
        {
            this.owner = owner;
            this.window = window;
            this.aside = aside;
        }

        /// <summary>Takes over the control's window, and takes it again whenever that window is remade.</summary>
        internal void Attach()
        {
            owner.HandleCreated += (_, _) => Take();
            owner.HandleDestroyed += (_, _) => Release();

            if (owner.IsHandleCreated)
            {
                Take();
            }
        }

        private void Take()
        {
            if (!owner.IsHandleCreated || Handle == owner.Handle)
            {
                return;
            }

            Release();
            AssignHandle(owner.Handle);
        }

        private void Release()
        {
            if (Handle != IntPtr.Zero)
            {
                ReleaseHandle();
            }
        }

        protected override void WndProc(ref System.Windows.Forms.Message message)
        {
            if (message.Msg == WmNcHitTest)
            {
                var screen = ScreenOf(message);

                if (InRing(window, screen) || aside?.Invoke(screen) == true)
                {
                    message.Result = (IntPtr)HtTransparent;
                    return;
                }
            }

            base.WndProc(ref message);
        }
    }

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
