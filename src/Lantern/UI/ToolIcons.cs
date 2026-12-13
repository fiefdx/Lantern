using System.Drawing.Drawing2D;

namespace Lantern.UI;

/// <summary>
/// The pictures the strip above the message box draws for itself.
/// <para>
/// A tool whose face is a word has to be read before it is understood, and a strip of seven words is a strip nobody
/// reads. Two of the tools say what they are with a shape instead - a face for the emoji table, a sheet of paper for
/// sending a file - and both shapes are drawn here from nothing but lines.
/// </para>
/// <para>
/// Drawn rather than shipped as an image resource for three reasons: it takes the window's own text colour, so it is
/// still visible on a theme nobody has seen a picture of; it comes out sharp at whatever size the button is, on
/// whatever scale the monitor is; and eight lines of geometry can be read in a review, which a <c>.png</c> cannot.
/// </para>
/// </summary>
public static class ToolIcons
{
    /// <summary>
    /// A sheet of paper with its top-right corner folded over, which is what every file listing in the world has
    /// meant by "a file" since there were file listings.
    /// </summary>
    /// <remarks>
    /// The fold is drawn as its own two lines rather than left out: a rectangle with a corner missing is a rectangle
    /// with a corner missing, and it is the fold that says paper.
    /// </remarks>
    /// <param name="pixels">The square to draw in, as <see cref="ComposerStyle.PicturePixels"/> measures it.</param>
    public static Bitmap Page(int pixels)
    {
        if (pixels < 8)
        {
            throw new ArgumentOutOfRangeException(nameof(pixels), pixels, "a page smaller than eight pixels is a dot");
        }

        var bitmap = new Bitmap(pixels, pixels);

        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Color.Transparent);

        // The window's own text colour, so the icon is as readable as the sentence beside it on any theme.
        using var pen = new Pen(SystemColors.ControlText, Math.Max(1f, pixels / 14f))
        {
            LineJoin = LineJoin.Miter,
        };

        // Inset by half the pen, so the outside of the stroke is the edge of the picture rather than outside it.
        var edge = (pen.Width / 2f) + 0.5f;
        var left = edge;
        var top = edge;
        var right = pixels - 1 - edge;
        var bottom = pixels - 1 - edge;
        var fold = Math.Max(3f, (right - left) * 0.32f);

        graphics.DrawLines(pen,
        [
            new PointF(left, top),
            new PointF(right - fold, top),
            new PointF(right, top + fold),
            new PointF(right, bottom),
            new PointF(left, bottom),
            new PointF(left, top),
        ]);

        graphics.DrawLines(pen,
        [
            new PointF(right - fold, top),
            new PointF(right - fold, top + fold),
            new PointF(right, top + fold),
        ]);

        // Two lines of writing, and only at a size where two lines are two lines: at eighteen pixels they merge into
        // a smudge across the page, which reads as dirt rather than as words.
        if (pixels >= 22)
        {
            var first = top + fold + (bottom - top - fold) * 0.32f;
            var apart = (bottom - first) * 0.5f;

            graphics.DrawLine(pen, left + (fold * 0.4f), first, right - (fold * 0.4f), first);
            graphics.DrawLine(pen, left + (fold * 0.4f), first + apart, right - (fold * 0.4f), first + apart);
        }

        return bitmap;
    }

    /// <summary>
    /// A paper plane: the mark the mockup puts beside the word <c>Send</c>. Filled rather than outlined, because at
    /// the size a button holds, an outlined plane with a notch in its trailing edge reads as an arrowhead.
    /// </summary>
    /// <remarks>
    /// The ink is a parameter, unlike <see cref="Page"/>: this mark sits on a button of its own colour, so it takes
    /// the colour that button writes its word in. A plane drawn in the window's text colour would be dark on blue.
    /// </remarks>
    /// <param name="pixels">The square to draw in.</param>
    /// <param name="ink">What to draw it in.</param>
    public static Bitmap Send(int pixels, Color ink)
    {
        if (pixels < 8)
        {
            throw new ArgumentOutOfRangeException(nameof(pixels), pixels, "a plane smaller than eight pixels is a splinter");
        }

        var bitmap = new Bitmap(pixels, pixels);

        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Color.Transparent);

        using var paper = new SolidBrush(ink);

        // The plane as the mockup draws it: nose at the top right, tail cut in at the middle, the two fins meeting at
        // the lower left and the right edge.
        var left = pixels * 0.06f;
        var top = pixels * 0.08f;
        var right = pixels * 0.95f;
        var bottom = pixels * 0.92f;

        graphics.FillPolygon(paper,
        [
            new PointF(right, top),
            new PointF(left, pixels * 0.5f),
            new PointF(pixels * 0.5f, pixels * 0.62f),
            new PointF(pixels * 0.42f, bottom),
            new PointF(pixels * 0.62f, pixels * 0.66f),
            new PointF(right, top),
        ]);

        return bitmap;
    }
    /// <summary>
    /// A filled circle: the dot a status line carries beside its words.
    /// </summary>
    /// <remarks>
    /// Kept small and paired with words on purpose. The sheet's rule about state is that a colour never stands on
    /// its own, and a status line that is only a coloured dot is a status line that means different things to
    /// different people.
    /// </remarks>
    /// <summary>
    /// A sheet of paper with a folded corner and two ruled lines on it, in a colour the caller chooses: the mark a
    /// shared file carries in the transcript. <see cref="Page"/> is the same shape in the window's text colour, for
    /// the composer's tool strip.
    /// </summary>
    public static Bitmap Document(int pixels, Color ink)
    {
        if (pixels < 10)
        {
            throw new ArgumentOutOfRangeException(nameof(pixels), pixels, "a document smaller than ten pixels is a smudge");
        }

        var bitmap = new Bitmap(pixels, pixels);

        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Color.Transparent);

        using var pen = new Pen(ink, Math.Max(1f, pixels / 16f)) { LineJoin = LineJoin.Miter };

        var edge = (pen.Width / 2f) + 0.5f;
        var left = edge;
        var top = edge;
        var right = pixels - 1 - edge;
        var bottom = pixels - 1 - edge;
        var fold = Math.Max(3f, (right - left) * 0.34f);

        graphics.DrawLines(pen,
        [
            new PointF(left, top),
            new PointF(right - fold, top),
            new PointF(right, top + fold),
            new PointF(right, bottom),
            new PointF(left, bottom),
            new PointF(left, top),
        ]);

        graphics.DrawLines(pen,
        [
            new PointF(right - fold, top),
            new PointF(right - fold, top + fold),
            new PointF(right, top + fold),
        ]);

        // Two lines of writing, short and long, so the sheet is a document rather than a blank rectangle. They are
        // kept inside the sheet's own width; a line drawn to the edge reads as a table, not as text.
        var writing = Math.Max(1f, pen.Width);
        var first = top + fold + ((bottom - top - fold) * 0.30f);
        var second = first + ((bottom - first) * 0.34f);

        graphics.DrawLine(pen, left + writing * 2f, first, right - writing * 2f, first);
        graphics.DrawLine(pen, left + writing * 2f, second, right - ((right - left) * 0.38f), second);

        return bitmap;
    }

    /// <summary>
    /// An arrow pointing down into a shelf: the window's word for "put these bytes where I choose".
    /// </summary>
    /// <remarks>
    /// The shelf matters. An arrow on its own is any arrow, and this one has to say that something comes down and
    /// is caught, which is what a download is. Drawn as strokes rather than a filled shape so the same geometry
    /// works at the 24 pixels the mock's button is and at whatever a bigger scale asks for.
    /// </remarks>
    public static Bitmap Download(int pixels, Color ink)
    {
        if (pixels < 10)
        {
            throw new ArgumentOutOfRangeException(nameof(pixels), pixels, "an arrow smaller than ten pixels is a dot");
        }

        var bitmap = new Bitmap(pixels, pixels);

        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Color.Transparent);

        // A little heavier than the other glyphs: this one lives inside a button eighteen pixels across, and a
        // line a third of a pixel wide arrives as a smudge rather than an arrow.
        using var pen = new Pen(ink, Math.Max(1.6f, pixels / 9f))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round,
        };

        var edge = (pen.Width / 2f) + 0.5f;
        var middle = (pixels - 1) / 2f;
        var top = edge + (pixels * 0.08f);
        var shaftBottom = pixels - 1 - edge - (pixels * 0.26f);
        var wings = Math.Max(2f, pixels * 0.16f);

        graphics.DrawLine(pen, middle, top, middle, shaftBottom);

        graphics.DrawLines(pen,
        [
            new PointF(middle - wings, shaftBottom - wings),
            new PointF(middle, shaftBottom),
            new PointF(middle + wings, shaftBottom - wings),
        ]);

        // The shelf, with a pixel of air above it so the arrow is not sitting on the line it points at.
        graphics.DrawLine(pen, edge + (pixels * 0.14f), pixels - 1 - edge, pixels - 1 - edge - (pixels * 0.14f), pixels - 1 - edge);

        return bitmap;
    }

    /// <summary>
    /// The pencil: the mark for changing a room's name.
    /// </summary>
    /// <remarks>
    /// <b>What it used to be, and why that changed.</b> A line from corner to corner with a tick across it near
    /// each end. Measured, it was a diagonal, and a test was satisfied; seen, it was a slash - and a slash in a
    /// toolbar means nothing, or means "no". A person who had to be told which of the rail's marks renamed a room
    /// was right that the mark was not doing its job.
    /// <para>
    /// So it is drawn as the thing itself: a body wide enough to hold, narrowing over the last third to a writing
    /// point at the lower left, and cut by a band near the upper right where an eraser is held. The length is still
    /// the whole width of the button, because it is the length that tells this mark apart from the plus beside it,
    /// and the body is filled rather than outlined because an outline two dots wide disappears into a dark pill at
    /// this size.
    /// </para>
    /// </remarks>
    public static Bitmap Edit(int pixels, Color ink)
    {
        if (pixels < 10)
        {
            throw new ArgumentOutOfRangeException(nameof(pixels), pixels, "a pencil smaller than ten pixels is a slash");
        }

        var bitmap = new Bitmap(pixels, pixels);

        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Color.Transparent);

        // The axis: the writing point at the lower left, the end of the pencil at the upper right.
        var tip = new PointF(pixels * 0.15f, pixels * 0.85f);
        var end = new PointF(pixels * 0.85f, pixels * 0.15f);

        var alongX = end.X - tip.X;
        var alongY = end.Y - tip.Y;
        var span = MathF.Sqrt(alongX * alongX + alongY * alongY);

        // Half the body, measured at right angles to the axis. Wide, because a pencil drawn two dots across at this
        // size is a slash again: the body has to be about a third of the mark to read as a body.
        var half = pixels * 0.15f;
        var sideX = -alongY / span * half;
        var sideY = alongX / span * half;

        // Where the wood ends and the point begins. Everything nearer the tip than this narrows to it.
        var shoulderX = tip.X + alongX * 0.30f;
        var shoulderY = tip.Y + alongY * 0.30f;

        using var body = new SolidBrush(ink);

        // The point.
        graphics.FillPolygon(
            body,
            [
                new PointF(shoulderX + sideX, shoulderY + sideY),
                tip,
                new PointF(shoulderX - sideX, shoulderY - sideY),
            ]);

        // The shaft, the same width from the shoulder to the end.
        graphics.FillPolygon(
            body,
            [
                new PointF(shoulderX + sideX, shoulderY + sideY),
                new PointF(end.X + sideX, end.Y + sideY),
                new PointF(end.X - sideX, end.Y - sideY),
                new PointF(shoulderX - sideX, shoulderY - sideY),
            ]);

        // The ferrule: the band that holds the eraser, cut out of the body rather than drawn on it. In one colour,
        // a gap is the only way to say that the end of this is a different part of it.
        var at = 0.70f;
        var centreX = tip.X + alongX * at;
        var centreY = tip.Y + alongY * at;
        var thickX = alongX / span * (pixels * 0.075f);
        var thickY = alongY / span * (pixels * 0.075f);
        var reachX = sideX * 1.8f;
        var reachY = sideY * 1.8f;

        using var cut = new SolidBrush(Color.Transparent);
        graphics.CompositingMode = CompositingMode.SourceCopy;

        graphics.FillPolygon(
            cut,
            [
                new PointF(centreX - thickX + reachX, centreY - thickY + reachY),
                new PointF(centreX + thickX + reachX, centreY + thickY + reachY),
                new PointF(centreX + thickX - reachX, centreY + thickY - reachY),
                new PointF(centreX - thickX - reachX, centreY - thickY - reachY),
            ]);

        graphics.CompositingMode = CompositingMode.SourceOver;

        return bitmap;
    }

    public static Bitmap Dot(int pixels, Color ink)
    {
        var bitmap = new Bitmap(pixels, pixels);

        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.Transparent);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        using var fill = new SolidBrush(ink);
        graphics.FillEllipse(fill, 0, 0, pixels - 1, pixels - 1);

        return bitmap;
    }

    /// <summary>
    /// The Bluetooth rune: the card that starts a chat, and every chat found nearby.
    /// </summary>
    /// <remarks>
    /// The logo is one continuous stroke - the stave and the two arms that cross it - and drawing it that way,
    /// rather than as two triangles that happen to touch, is what makes the crossing read as a crossing. It is used
    /// where the mockup shows a radio rather than a word, and always beside words: the sheet's rule is that a shape
    /// is paired with a label, never left to mean connect, pair or beam.
    /// </remarks>
    public static Bitmap Bluetooth(int pixels, Color ink)
    {
        var bitmap = new Bitmap(pixels, pixels);

        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.Transparent);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        var weight = Math.Max(1.6f, pixels / 13f);

        using var stroke = new Pen(ink, weight) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };

        graphics.DrawLines(stroke,
        [
            At(pixels, 0.18, 0.30),
            At(pixels, 0.82, 0.70),
            At(pixels, 0.50, 0.98),
            At(pixels, 0.50, 0.02),
            At(pixels, 0.82, 0.30),
            At(pixels, 0.18, 0.70),
        ]);

        return bitmap;
    }

    /// <summary>A point on the unit square of an icon, at the size being drawn.</summary>
    private static PointF At(int pixels, double x, double y)
        => new(pixels * (float)x, pixels * (float)y);

    /// <summary>
    /// The circular arrow that means "look again".
    /// </summary>
    /// <remarks>
    /// The ring is left open at the top right and the arrowhead is put in the gap. A closed ring with an arrowhead
    /// somewhere on it reads as a clock, and a clock on a button is a promise about time rather than about searching.
    /// </remarks>

    public static Bitmap Refresh(int pixels, Color ink)
    {
        var bitmap = new Bitmap(pixels, pixels);

        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.Transparent);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        var weight = Math.Max(1.6f, pixels / 12f);
        var inset = weight * 1.8f;
        var ring = new RectangleF(inset, inset, pixels - (2 * inset), pixels - (2 * inset));

        // GDI measures an arc clockwise from three o'clock, so the ring opens toward the top right and the head
        // stands at the end of the stroke, pointing into the gap the ring left.
        const double Start = 300 * Math.PI / 180;

        using (var stroke = new Pen(ink, weight) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            graphics.DrawArc(stroke, ring, 300, 215);
        }

        var tip = new PointF(
            ring.Left + (ring.Width / 2) + ((ring.Width / 2) * (float)Math.Cos(Start)),
            ring.Top + (ring.Height / 2) + ((ring.Height / 2) * (float)Math.Sin(Start)));

        using (var head = new SolidBrush(ink))
        {
            graphics.FillPolygon(head,
            [
                tip,
                new PointF(tip.X - (pixels * 0.24f), tip.Y - (pixels * 0.06f)),
                new PointF(tip.X - (pixels * 0.04f), tip.Y + (pixels * 0.20f)),
            ]);
        }

        return bitmap;
    }

    /// <summary>
    /// A plus: two arms crossing in the middle of the square. The mark for "make another one", on the rail where the
    /// rooms are listed. It is a mark rather than the word "New" because the rail is a narrow column with two
    /// buttons in a row of it, and because a word in a button is the one place the machine's language can still get
    /// into a window that has chosen its own.
    /// </summary>
    public static Bitmap Plus(int pixels, Color ink)
    {
        if (pixels < 10)
        {
            throw new ArgumentOutOfRangeException(nameof(pixels), pixels, "a plus smaller than ten pixels is a dot");
        }

        var bitmap = new Bitmap(pixels, pixels);

        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Color.Transparent);

        var middle = pixels / 2f;
        var arm = pixels * 0.31f;

        // Heavier than a hairline: at sixteen dots a single-pixel cross reads as a smudge rather than as a mark,
        // and this one sits on a dark fill where the eye expects mass.
        using var pen = new Pen(ink, Math.Max(1.6f, pixels / 8f))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
        };

        graphics.DrawLine(pen, middle - arm, middle, middle + arm, middle);
        graphics.DrawLine(pen, middle, middle - arm, middle, middle + arm);

        return bitmap;
    }

    /// <summary>
    /// A bin: a lid across the top and a body with sides and air in the middle. The mark for "take this one away".
    /// </summary>
    /// <remarks>
    /// The hollow middle is not decoration. In a rail barely wider than two buttons, a plus and a bin are told apart
    /// at a glance or not at all, and the one thing they cannot share is what is at their centre: ink for a plus,
    /// nothing for a bin. The body is drawn as an open-topped can because a bin with a closed top is a box.
    /// </remarks>
    public static Bitmap Trash(int pixels, Color ink)
    {
        if (pixels < 10)
        {
            throw new ArgumentOutOfRangeException(nameof(pixels), pixels, "a bin smaller than ten pixels is a blob");
        }

        var bitmap = new Bitmap(pixels, pixels);

        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Color.Transparent);

        using var pen = new Pen(ink, Math.Max(1.6f, pixels / 9f))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round,
        };

        var left = pixels * 0.19f;
        var right = pixels * 0.81f;
        var lid = pixels * 0.31f;

        // The lid, and the handle standing on it.
        graphics.DrawLine(pen, left, lid, right, lid);
        graphics.DrawLine(
            pen,
            pixels * 0.40f,
            lid - (pixels * 0.10f),
            pixels * 0.60f,
            lid - (pixels * 0.10f));

        // The body: down one side, across the bottom, up the other. Left open at the top, which is where the lid is.
        var top = lid + (pixels * 0.10f);
        var bottom = pixels * 0.82f;
        var wall = pixels * 0.06f;

        graphics.DrawLine(pen, left + wall, top, left + wall, bottom);
        graphics.DrawLine(pen, left + wall, bottom, right - wall, bottom);
        graphics.DrawLine(pen, right - wall, bottom, right - wall, top);

        return bitmap;
    }

    /// <summary>
    /// A doorway with an arrow going out through it: the mark for "leave this room", which is the one thing the
    /// client can do to the room it is standing in.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The door is drawn with its right hand side missing rather than as a closed square, because a square with an
    /// arrow over it is a square with an arrow over it: it takes a moment to work out whether the arrow is going in
    /// or coming out, and a mark that has to be worked out is a mark that has failed. A lintel, a jamb and a sill
    /// with the whole opening on the right can only be one thing.
    /// </para>
    /// <para>
    /// The arrow starts inside the doorway and ends outside it, so the direction of travel is drawn rather than
    /// implied - and so that the mark cannot be read as "come in", which is the host's business and not this
    /// button's.
    /// </para>
    /// </remarks>
    public static Bitmap Leave(int pixels, Color ink)
    {
        if (pixels < 10)
        {
            throw new ArgumentOutOfRangeException(nameof(pixels), pixels, "a doorway smaller than ten pixels is a smudge");
        }

        var bitmap = new Bitmap(pixels, pixels);

        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Color.Transparent);

        using var pen = new Pen(ink, Math.Max(1.6f, pixels / 9f))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round,
        };

        // The door frame: lintel, jamb, sill. Open on the right, which is the way out.
        var left = pixels * 0.18f;
        var top = pixels * 0.16f;
        var bottom = pixels * 0.84f;
        var jamb = pixels * 0.54f;

        graphics.DrawLine(pen, jamb, top, left, top);
        graphics.DrawLine(pen, left, top, left, bottom);
        graphics.DrawLine(pen, left, bottom, jamb, bottom);

        // The arrow, through the opening. Its shaft begins inside the door and its head is past where the frame
        // would have been, so the mark reads outward at any size.
        var middle = pixels * 0.5f;
        var tip = pixels * 0.86f;
        var wing = pixels * 0.17f;

        graphics.DrawLine(pen, pixels * 0.42f, middle, tip, middle);
        graphics.DrawLine(pen, tip - wing, middle - wing, tip, middle);
        graphics.DrawLine(pen, tip - wing, middle + wing, tip, middle);

        return bitmap;
    }
}
