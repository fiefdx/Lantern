using System.Drawing;
using System.Windows.Forms;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// The four dialogs the mockups draw: new room, rename, delete room, quit server. They are the parts of the
/// program a person looks at hardest for the shortest time, and the mockups give them a shape the code does not
/// have yet - a question in two sizes, a footer band holding the buttons, and one filled button that says what
/// is about to happen.
/// </summary>
/// <remarks>
/// <b>The mockups.</b> <c>docs/ui-design/Dialog — New room@1x.png</c> and <c>Dialog — Delete room@1x.png</c>.
/// Both are a white body and a paler footer separated by a hairline, with <c>Cancel</c> drawn as an outlined
/// button and the action as a filled one - Signal Blue for making a room, the darker amber for destroying one.
/// The delete question adds a warning shape in an amber wash; the words carry the same warning ("This can't be
/// undone"), which is the colour sheet's rule that a colour never stands alone.
/// <para>
/// A confirmation is asked in two sizes in the mockups - the question itself as a heading, and the consequence
/// underneath it. The program has always had both strings (title and message) but drew only one, as a body line,
/// with the question parked in the title bar where nobody reads it.
/// </para>
/// </remarks>
[Collection("One window at a time")]
public class DialogStyleTests
{
    [Fact]
    public void AConfirmationAsksItsQuestionInTwoSizes()
    {
        Sta.Run(() =>
        {
            using var dialog = new ConfirmDialog(
                "Delete Room",
                "The room will be removed for everyone connected to this server. This can't be undone.",
                "Delete room",
                destructive: true);

            dialog.Show();

            var heading = Find(dialog, "lblHeading");
            var body = Find(dialog, "lblMessage");

            Assert.Equal("Delete Room", heading.Text);
            Assert.Contains("can't be undone", body.Text, StringComparison.Ordinal);

            // The question is the larger of the two, and it is the darkest ink the palette owns. A dialog whose
            // heading and body are the same size is a paragraph, not a question.
            Assert.True(heading.Font.Size > body.Font.Size, "the question is not larger than the consequence");
            Assert.Equal(Palette.Heading, heading.ForeColor);
            Assert.Equal(Palette.Body, body.ForeColor);

            dialog.Dispose();
        });
    }

    [Fact]
    public void ADestructiveQuestionCarriesAWarningShapeAsWellAsItsWords()
    {
        Sta.Run(() =>
        {
            using var dialog = new ConfirmDialog(
                "Delete Room",
                "The room will be removed for everyone connected to this server. This can't be undone.",
                "Delete room",
                destructive: true);

            dialog.Show();

            var badge = Find(dialog, "pnlBadge");

            Assert.True(badge.Visible, "a destructive question has no warning shape next to it");

            using var shot = new Bitmap(badge.Width, badge.Height);
            badge.DrawToBitmap(shot, new Rectangle(0, 0, badge.Width, badge.Height));

            // A wash of amber, and a mark drawn in it. The wash alone would be a colour by itself, which is what
            // the sheet says not to do, so there is a shape in the middle and words beside it.
            Assert.True(Count(shot, Palette.AccentWash) >= 40, "the warning has no wash to sit on");
            Assert.True(Amberish(shot) >= 12, "there is no amber mark drawn in the wash");
            Assert.True(Dark(shot) >= 12, "the warning shape has no mark drawn in it");

            // The button that does the damage wears the destructive colour, not the accent: the accent is a
            // highlight, the destructive ink is a warning, and only one of them is dark enough to write white on.
            var action = (Button)Find(dialog, "btnOk");

            // What the button is painted with, not what its BackColor says: in the new style a button's own
            // background is the paper it stands on and the shape is painted over it.
            Painting.AssertRound(action, Palette.Destructive, action.Parent!.BackColor, "the button that destroys something");
            Assert.Equal(Palette.DestructiveText, action.ForeColor);
            Assert.True(Palette.Contrast(Palette.DestructiveText, Palette.Destructive) >= 4.5, "the destructive button cannot be read");

            dialog.Dispose();
        });
    }

    /// <summary>Making a room is not a warning, so it is not allowed to borrow the warning's colour.</summary>
    /// <summary>
    /// The warning mark is three things standing inside one another: a disc of pale wash, a triangle drawn in the
    /// ink, and an exclamation inside the triangle. The exclamation is the part that goes wrong, because a triangle
    /// is only a few dots wide near its peak: a bar of fixed width laid on at that height runs out through both
    /// sides, and a dot placed by arithmetic rather than by eye lands on the base line.
    /// </summary>
    [Fact]
    public void TheWarningMarkIsATriangleWithAnExclamationInsideIt()
    {
        using var sheet = new Bitmap(Badge, Badge);
        using var surface = new Panel { Size = new Size(Badge, Badge) };

        using (var graphics = Graphics.FromImage(sheet))
        {
            DialogChrome.WarningBadge(surface, new PaintEventArgs(graphics, new Rectangle(0, 0, Badge, Badge)));
        }

        var disc = Outside(sheet, Palette.AccentWash);
        var mark = Outside(sheet, Palette.AccentInk);

        Assert.True(
            disc.Width >= 40 && disc.Height >= 40,
            $"the disc is {disc.Width} by {disc.Height} in a badge {Badge} dots across");

        Assert.True(
            mark.Left >= disc.Left + 3 && mark.Right <= disc.Right - 3 && mark.Top >= disc.Top + 3 && mark.Bottom <= disc.Bottom - 3,
            $"the triangle {mark} stands against the edge of the disc {disc}");

        // Straight down the middle the ink comes in four runs: the peak, the bar, the dot, the base. The two in the
        // middle are the exclamation, and they are the two that have to have ground of their own.
        var middle = Badge / 2;
        var down = RunsDown(sheet, middle);
        var exclamation = down.Skip(1).Take(Math.Max(0, down.Count - 2)).ToList();

        Assert.True(
            exclamation.Count == 2,
            $"down the middle of the mark the ink comes in {down.Count} run(s) - {string.Join(", ", down)} - and the exclamation is the two between the peak and the base");

        var bar = exclamation[0];
        var dot = exclamation[1];

        Assert.True(
            dot.Item1 - bar.Item2 >= 2,
            $"the bar and the dot are one blob: the bar runs to {bar.Item2}, the dot starts at {dot.Item1}");

        Assert.True(
            down[^1].Item1 - dot.Item2 >= 2,
            $"the dot stands on the triangle's base: the base starts at {down[^1].Item1}, the dot ends at {dot.Item2}");

        for (var y = bar.Item1; y <= bar.Item2; y++)
        {
            var across = RunsAcross(sheet, y);
            var centre = across.FirstOrDefault(run => run.Item1 <= middle && middle <= run.Item2);

            Assert.True(centre != default, $"row {y} of the exclamation holds no ink in the middle of the mark");

            foreach (var side in across)
            {
                if (side == centre)
                {
                    continue;
                }

                Assert.True(
                    side.Item2 + 2 <= centre.Item1 || side.Item1 - 2 >= centre.Item2,
                    $"the exclamation runs out through the triangle's side at row {y}: {side} then {centre}");
            }
        }
    }

    /// <summary>
    /// A warning asks a question, and the answer has to come from a person who read it. A dialog that opens with a
    /// button already holding the keyboard - its default button, however it got there - answers itself on the first
    /// Enter, or on a key pressed while the window was still being drawn: a room deleted, a chat stopped, a chat
    /// left. So nothing is chosen for the person: no default button, no button focused, and the pointer asked.
    /// <para>
    /// The safe answer is the one exception worth keeping on the keyboard, because saying no should never cost
    /// effort: the cancel button is still the dialog's Esc.
    /// </para>
    /// </summary>
    [Fact]
    public void AWarningOpensWithNothingChosenForThePerson()
    {
        Sta.Run(() =>
        {
            using var dialog = new ConfirmDialog(
                "Delete Room",
                "Delete room \"Lab 204\"? Anyone inside it will be removed, and this cannot be undone.",
                "Delete room",
                destructive: true);

            dialog.StartPosition = FormStartPosition.Manual;
            dialog.Location = new Point(60, 60);
            dialog.Show();

            Pump(8);

            Assert.True(
                dialog.AcceptButton is null,
                "the warning carries a default button, so Enter answers a question nobody has read yet");

            Assert.True(
                dialog.ActiveControl is not Button,
                $"the warning opens with '{dialog.ActiveControl?.Name}' holding the keyboard");

            // The safe answer keeps its place on the keyboard, and the dangerous one has none. What the keyboard is
            // left with is the window itself: Tab walks to a button when the person wants one, and Esc says no.
            // Nothing being chosen is not the same as nothing being reachable: the first Tab lands on a button.
            Post(dialog, WmKeyDown, Tab);
            Post(dialog, WmKeyUp, Tab);
            Pump(12);

            Assert.True(
                dialog.ActiveControl is Button,
                $"the keyboard cannot be moved onto a button at all (it sits at '{dialog.ActiveControl?.Name ?? "nothing"}')");

            Post(dialog, WmKeyDown, Escape);
            Post(dialog, WmKeyUp, Escape);
            Pump(12);

            Assert.True(
                dialog.DialogResult == DialogResult.Cancel,
                $"the safe answer is no longer on the keyboard: after Esc the dialog reports {dialog.DialogResult}");

            dialog.Dispose();
        });
    }

    /// <summary>
    /// The keystroke that used to be the fast way out. Enter now does nothing at all: the button that does the
    /// damage is only pressed by a pointer, or by a person who moved the keyboard to it deliberately.
    /// </summary>
    [Fact]
    public void EnterDoesNotAnswerAWarning()
    {
        Sta.Run(() =>
        {
            using var dialog = new ConfirmDialog(
                "Quit Server",
                "Stop the chat and go back? Everyone still connected will be told the host has gone.",
                "Quit server",
                destructive: true);

            dialog.StartPosition = FormStartPosition.Manual;
            dialog.Location = new Point(70, 70);
            dialog.Show();

            Pump(8);

            Post(dialog, WmKeyDown, Return);
            Post(dialog, WmKeyUp, Return);
            Pump(8);

            Assert.True(
                dialog.Visible && dialog.DialogResult == DialogResult.None,
                $"Enter answered the warning: the dialog reports {dialog.DialogResult} and is visible {dialog.Visible}");

            dialog.Dispose();
        });
    }

    private const int WmKeyDown = 0x0100;
    private const int WmKeyUp = 0x0101;

    private const int Return = 0x0D;
    private const int Escape = 0x1B;
    private const int Tab = 0x09;

    private static void Post(Form form, int message, int key)
        => PostMessage(form.Handle, message, (IntPtr)key, IntPtr.Zero);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    private static void Pump(int beats)
    {
        for (var beat = 0; beat < beats; beat++)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
    }

    private const int Badge = 44;

    private static Rectangle Outside(Bitmap sheet, Color color)
    {
        var left = sheet.Width;
        var top = sheet.Height;
        var right = -1;
        var bottom = -1;

        for (var y = 0; y < sheet.Height; y++)
        {
            for (var x = 0; x < sheet.Width; x++)
            {
                if (!Stands(sheet, x, y, color))
                {
                    continue;
                }

                left = Math.Min(left, x);
                right = Math.Max(right, x);
                top = Math.Min(top, y);
                bottom = Math.Max(bottom, y);
            }
        }

        return new Rectangle(left, top, right - left + 1, bottom - top + 1);
    }

    private static List<(int Start, int End)> RunsDown(Bitmap sheet, int x)
        => Runs(index => Stands(sheet, x, index, Palette.AccentInk));

    private static List<(int Start, int End)> RunsAcross(Bitmap sheet, int y)
        => Runs(index => Stands(sheet, index, y, Palette.AccentInk));

    private static List<(int Start, int End)> Runs(Func<int, bool> stands)
    {
        var runs = new List<(int Start, int End)>();
        var from = -1;

        for (var i = 0; i < Badge; i++)
        {
            if (stands(i) && from < 0)
            {
                from = i;
            }

            if (!stands(i) && from >= 0)
            {
                runs.Add((from, i - 1));
                from = -1;
            }
        }

        if (from >= 0)
        {
            runs.Add((from, Badge - 1));
        }

        return runs;
    }

    private static bool Stands(Bitmap sheet, int x, int y, Color color)
    {
        var here = sheet.GetPixel(x, y);

        return Math.Abs(here.R - color.R) + Math.Abs(here.G - color.G) + Math.Abs(here.B - color.B) <= 90;
    }

    [Fact]
    public void AQuestionThatBuildsSomethingWearsThePrimaryColour()
    {
        Sta.Run(() =>
        {
            using var dialog = new ConfirmDialog("Leave Room", "Leave room \"Lab 204\"?", "Leave room", destructive: false);
            dialog.Show();

            var action = (Button)Find(dialog, "btnOk");
            var cancel = (Button)Find(dialog, "btnCancel");

            Painting.AssertRound(action, Palette.Primary, action.Parent!.BackColor, "the button that leaves the room");
            Assert.Equal(Palette.PrimaryText, action.ForeColor);

            // Cancel is never the loud one: it is an outline on the same paper as everything else, and it is the
            // button Esc is mapped to.
            Assert.NotEqual(Palette.Primary, cancel.BackColor);
            Assert.NotEqual(Palette.Destructive, cancel.BackColor);
            Assert.Equal(Palette.OnOutline, cancel.ForeColor);

            // The question has no warning to draw, so nothing next to it is amber.
            Assert.False(Find(dialog, "pnlBadge").Visible, "a question that builds something is drawn as a warning");

            dialog.Dispose();
        });
    }

    /// <summary>
    /// Both dialogs keep their buttons in a footer band, under a hairline. The band is what the mockup uses to
    /// separate "the question" from "what you can do about it", and the buttons have to be inside it and
    /// pointable - which is the check the room rail failed.
    /// </summary>
    [Fact]
    public void TheButtonsOfADialogSitInAFooterBandAndCanBePointedAt()
    {
        foreach (var build in new Func<Form>[] { () => new NewRoomDialog(), () => new ConfirmDialog("Quit Server", "Stop the chat and go back?", "Quit server", destructive: true) })
        {
            Sta.Run(() =>
            {
                using var dialog = build();

                // Somewhere clear of the windows the rest of this run has opened. The pointer question is answered
                // inside the process now - see Pointer - but a control off the working area is unreachable whatever
                // its own hit test says, and a dialog opens in the middle of a screen other tests have already used.
                dialog.StartPosition = FormStartPosition.Manual;

                var work = Screen.PrimaryScreen!.WorkingArea;
                dialog.Location = new Point(work.Right - dialog.Width - 12, work.Top + 12);
                dialog.TopMost = true;
                dialog.Show();
                dialog.BringToFront();
                dialog.Activate();

                // A greyed button does nothing when it is pointed at, whatever owns the pixel, and this one is
                // greyed until the name in the box is worth something. So the test types a name first, the way a
                // person would, and then points.
                if (dialog is NewRoomDialog naming)
                {
                    naming.RoomNameText = "Lab 204";
                }

                for (var i = 0; i < 20; i++)
                {
                    Application.DoEvents();
                    Thread.Sleep(10);
                }

                var footer = Find(dialog, "pnlFooter");
                var onScreen = OnScreen(footer);

                foreach (var name in new[] { "btnOk", "btnCancel" })
                {
                    var button = Find(dialog, name);
                    var place = OnScreen(button);

                    Assert.True(button.Parent!.Name == "pnlFooter", $"{name} is not in the footer band of {dialog.Name}");
                    Assert.True(
                        place.Left >= onScreen.Left && place.Right <= onScreen.Right && place.Top >= onScreen.Top && place.Bottom <= onScreen.Bottom,
                        $"{name} of {dialog.Name} is outside its footer band: {place} against {onScreen}");

                    Pointer.AssertReachable(button);
                }

                // The hairline the mockup draws between question and buttons.
                using var shot = new Bitmap(footer.Width, 4);
                footer.DrawToBitmap(shot, new Rectangle(0, 0, footer.Width, 4));

                Assert.True(Count(shot, Palette.Hairline) >= footer.Width / 3, "nothing divides the question from its buttons");

                dialog.Dispose();
            });
        }
    }

    [Fact]
    public void ARoomNameFieldIsFramedAndSaysWhatItWants()
    {
        Sta.Run(() =>
        {
            using var dialog = new NewRoomDialog();
            dialog.Show();

            var field = (TextBox)Find(dialog, "txtRoomName");

            // The mockup draws the field with a blue edge. A WinForms text box cannot have a coloured border of
            // its own, so the edge is the panel behind it and the box is drawn without one - a frame that is one
            // pixel of the primary colour, which is what the mockup is asking for.
            Assert.Equal(Palette.Primary, field.Parent!.BackColor);
            Assert.Equal(BorderStyle.None, field.BorderStyle);
            Assert.Equal(1, field.Parent!.Padding.All);

            // The example the mockup prints inside an empty field, in the field itself rather than under it.
            Assert.Contains("Lab", field.PlaceholderText, StringComparison.Ordinal);

            // The line underneath: what a room made here is for. The mockup prints it in a light grey, and it
            // stays the body ink here - the sheet's quiet grey is 3.1 against white, and this is a sentence a
            // person has to read.
            var hint = Find(dialog, "lblHint");

            Assert.False(string.IsNullOrWhiteSpace(hint.Text), "the field says nothing about what the room is for");
            Assert.Equal(Palette.Body, hint.ForeColor);

            // And the field's own label is above it, not beside it, which is what lets the field be wide.
            var prompt = Find(dialog, "lblPrompt");

            Assert.True(prompt.Bottom <= field.Parent.Top + 2, "the label is not above the field it names");

            dialog.Dispose();
        });
    }

    /// <summary>The palette owns one warning ink. The reason a name is refused is written in it.</summary>
    /// <summary>
    /// A field a person types into should look as though the words belong in it. A text box whose height was set
    /// by hand keeps its line of text at the top of that height, which leaves the words sitting on the floor of the
    /// field with all the space above them - the field reads as two pixels too tall, and the window as sloppily
    /// built. So the words are measured where they land, not where they were asked to be.
    /// </summary>
    [Fact]
    public void TheWordsTypedIntoAFieldStandInTheMiddleOfIt()
    {
        Sta.Run(() =>
        {
            using var dialog = new NewRoomDialog();
            dialog.TopMost = true;
            dialog.StartPosition = FormStartPosition.Manual;
            dialog.Location = new Point(80, 80);
            dialog.Show();

            Pump(12);

            var field = (TextBox)Find(dialog, "txtRoomName");

            field.Focus();
            field.Text = "Lab 204";

            Pump(12);

            using var shot = Painting.Painted(field);

            var first = -1;
            var last = -1;

            for (var y = 0; y < shot.Height; y++)
            {
                var ink = 0;

                for (var x = 0; x < shot.Width; x++)
                {
                    var here = shot.GetPixel(x, y);

                    if (here.R + here.G + here.B < 420)
                    {
                        ink++;
                    }
                }

                if (ink == 0)
                {
                    continue;
                }

                if (first < 0)
                {
                    first = y;
                }

                last = y;
            }

            Assert.True(first >= 0, "the field shows no words at all");

            var middle = (first + last) / 2;
            var centre = (shot.Height - 1) / 2;

            Assert.True(
                Math.Abs(middle - centre) <= 2,
                $"the words run from {first} to {last} in a field {shot.Height} dots tall: their middle is {middle}, the field's is {centre}");

            dialog.Dispose();
        });
    }

    [Fact]
    public void TheReasonANameIsRefusedIsInThePalettesOwnWarningInk()
    {
        Sta.Run(() =>
        {
            using var dialog = new NewRoomDialog();
            dialog.Show();

            var error = Find(dialog, "lblError");

            Assert.Equal(Palette.Destructive, error.ForeColor);

            // It is still the reason, in words, that says no - the colour is not the message.
            dialog.RoomNameText = "  ";

            Assert.NotEmpty(error.Text);

            dialog.Dispose();
        });
    }

    // ------------------------------------------------------------------ helpers

    private static Rectangle OnScreen(Control control)
        => Pointer.OnScreen(control);

    private static int Count(Bitmap shot, Color wanted)
    {
        var matching = 0;

        for (var y = 0; y < shot.Height; y++)
        {
            for (var x = 0; x < shot.Width; x++)
            {
                if (Close(shot.GetPixel(x, y), wanted, 24))
                {
                    matching++;
                }
            }
        }

        return matching;
    }

    /// <summary>Pixels in the amber family: red the strongest channel, blue a long way behind.</summary>
    private static int Amberish(Bitmap shot)
    {
        var amber = 0;

        for (var y = 0; y < shot.Height; y++)
        {
            for (var x = 0; x < shot.Width; x++)
            {
                var pixel = shot.GetPixel(x, y);

                if (pixel.R > pixel.G && pixel.G > pixel.B && pixel.R - pixel.B > 60)
                {
                    amber++;
                }
            }
        }

        return amber;
    }

    private static int Dark(Bitmap shot)
    {
        var dark = 0;

        for (var y = 0; y < shot.Height; y++)
        {
            for (var x = 0; x < shot.Width; x++)
            {
                if (shot.GetPixel(x, y).GetBrightness() < 0.45f)
                {
                    dark++;
                }
            }
        }

        return dark;
    }

    private static bool Close(Color actual, Color wanted, int tolerance)
        => Math.Abs(actual.R - wanted.R) <= tolerance
            && Math.Abs(actual.G - wanted.G) <= tolerance
            && Math.Abs(actual.B - wanted.B) <= tolerance;

    private static Control Find(Control parent, string name)
        => Search(parent, name) ?? throw new Xunit.Sdk.XunitException($"nothing named {name} anywhere under {parent.Name}");

    private static Control? Search(Control parent, string name)
    {
        foreach (var child in parent.Controls)
        {
            if (child is not Control control)
            {
                continue;
            }

            if (control.Name == name)
            {
                return control;
            }

            if (Search(control, name) is { } deeper)
            {
                return deeper;
            }
        }

        return null;
    }
}
