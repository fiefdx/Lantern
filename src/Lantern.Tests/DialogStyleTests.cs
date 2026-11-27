using System.Drawing;
using System.Runtime.InteropServices;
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

            Assert.Equal(Palette.Destructive, action.BackColor);
            Assert.Equal(Palette.DestructiveText, action.ForeColor);
            Assert.True(Palette.Contrast(Palette.DestructiveText, Palette.Destructive) >= 4.5, "the destructive button cannot be read");

            dialog.Dispose();
        });
    }

    /// <summary>Making a room is not a warning, so it is not allowed to borrow the warning's colour.</summary>
    [Fact]
    public void AQuestionThatBuildsSomethingWearsThePrimaryColour()
    {
        Sta.Run(() =>
        {
            using var dialog = new ConfirmDialog("Leave Room", "Leave room \"Lab 204\"?", "Leave room", destructive: false);
            dialog.Show();

            var action = (Button)Find(dialog, "btnOk");
            var cancel = (Button)Find(dialog, "btnCancel");

            Assert.Equal(Palette.Primary, action.BackColor);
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

                // Put the box somewhere the rest of the desktop is not. Dialogs open in the middle of the screen,
                // and a hit test in the middle of the screen is a contest with whatever else is up there:
                // WindowFromPoint does not know which window the test cares about, only which one is on top. The top
                // right corner is the quietest part of this machine's screen - the lower left, it turns out, belongs
                // to a console window that has been there the whole time.
                dialog.StartPosition = FormStartPosition.Manual;

                var work = Screen.PrimaryScreen!.WorkingArea;
                dialog.Location = new Point(work.Right - dialog.Width - 12, work.Top + 12);
                dialog.TopMost = true;
                dialog.Show();
                dialog.BringToFront();
                dialog.Activate();

                // A greyed button cannot be pointed at - WindowFromPoint hands the click to its parent - and this
                // one is greyed until the name in the box is worth something. So the test types a name first, the
                // way a person would, and then points.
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

                    var centre = new Point((place.Left + place.Right) / 2, (place.Top + place.Bottom) / 2);
                    var hit = WindowFromPoint(new POINT(centre.X, centre.Y));

                    Assert.True(button.Handle == hit, $"a click at {centre} for {name} of {dialog.Name}: bounds={button.Bounds} enabled={button.Enabled} screen={place} handle={button.Handle} hit={hit} footerHandle={footer.Handle}");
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
        => control.Parent!.RectangleToScreen(control.Bounds);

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

    [DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(POINT pt);

    [StructLayout(LayoutKind.Sequential)]
    private readonly struct POINT(int x, int y)
    {
        private readonly int x = x;

        private readonly int y = y;
    }
}
