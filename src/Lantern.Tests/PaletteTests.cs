using System.Drawing;
using System.Windows.Forms;
using Lantern.Core;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// The colours the new style names, and what each one is allowed to do.
/// </summary>
/// <remarks>
/// <b>Where these numbers come from.</b> <c>docs/ui-design/Color palette@1x.png</c> is a sheet a person can
/// hold up and ask about: three core colours, five supporting ones, the proportion they are used in, and the
/// rules written next to them - "never as text on white" under the amber, "Amber for text, 6.2:1" under the
/// darker amber, "use Signal Blue for connected, Ember for a pending transfer and Graphite for offline" under
/// status. A sheet like that is only worth having if the code follows it, so the hexes are asserted here as
/// written, and the rules are asserted as arithmetic rather than as good intentions.
/// <para>
/// The contrast figures are WCAG's, the same arithmetic the transcript tests have used since F13: (lighter +
/// 0.05) over (darker + 0.05) with each channel on a linear scale. The sheet states its own ratios - 17.5:1,
/// 5.8:1, 6.2:1 - and they are checked against those figures loosely (a sheet rounds), so what is really being
/// pinned is the ordering and the prohibitions: the amber is a surface, never an ink on white; there is a
/// darker amber whose whole reason for existing is that it can be an ink.
/// </para>
/// </remarks>
public class PaletteTests
{
    // ------------------------------------------------------------ the sheet, hex by hex

    /// <summary>
    /// The eight colours exactly as the sheet prints them. Asserted as hexes rather than as "readable or not"
    /// because the sheet is a document somebody can hold up and ask about: if the code drifts away from it, the
    /// drift should be named by a failing test rather than noticed as a window that looks slightly wrong.
    /// </summary>
    [Fact]
    public void ThePaletteIsTheSheet()
    {
        Hex("#0E1A2B", Palette.Midnight, "Midnight");
        Hex("#F4A62A", Palette.LanternAmber, "Lantern Amber");
        Hex("#1F5ED6", Palette.SignalBlue, "Signal Blue");
        Hex("#22385A", Palette.Harbor, "Harbor");
        Hex("#8F5200", Palette.Ember, "Ember");
        Hex("#4A5568", Palette.Graphite, "Graphite");
        Hex("#DDE3EA", Palette.Mist, "Mist");
        Hex("#F6F7F9", Palette.Paper, "Paper");
        Hex("#FFFFFF", Palette.White, "White");
    }

    private static void Hex(string expected, Color actual, string what)
    {
        var hex = $"#{actual.ToArgb() & 0xFFFFFF:X6}";

        Assert.True(expected == hex, $"{what} is {hex}; the sheet says {expected}");
    }

    // ------------------------------------------------------------ the rules written on the sheet
    [Fact]
    public void MidnightIsTheDarkSurfaceAndTheHeadingInk()
    {
        // "17.5:1 on white". It is the ink of headings and the paint of dark surfaces, so it has to be readable
        // everywhere it can appear, and this is the figure the sheet quotes for it.
        var ratio = Palette.Contrast(Palette.Midnight, Palette.White);

        Assert.True(ratio > 16.5, $"Midnight on white is {ratio:F1}:1; the sheet says 17.5:1");
    }

    [Fact]
    public void SignalBlueCarriesTheInterface()
    {
        // "5.8:1 on white" - buttons, links, focus, selection. Anything drawn in it is meant to be read, so it
        // clears the ordinary bar for text a person has to read at arm's length.
        var ratio = Palette.Contrast(Palette.SignalBlue, Palette.White);

        Assert.True(ratio is > 5.2 and < 6.4, $"Signal Blue on white is {ratio:F1}:1; the sheet says 5.8:1");
        Assert.True(ratio >= 4.5, $"Signal Blue on white is {ratio:F1}:1, under the 4.5:1 it needs as button text");
    }

    [Fact]
    public void LanternAmberIsASurfaceAndNeverAnInkOnWhite()
    {
        // "never as text on white" - the sheet's own warning, next to a colour a person can barely read on
        // white. This is the rule most likely to be broken by accident six months from now, because the amber is
        // the friendliest colour in the set.
        var ratio = Palette.Contrast(Palette.LanternAmber, Palette.White);

        Assert.True(
            ratio < 3.0,
            $"Lantern Amber on white is {ratio:F1}:1; if it were readable the sheet's warning would be pointless");

        // And it is a surface: the flame, an occasional highlight, and the badge on a dark chip.
        Assert.True(
            Palette.Contrast(Palette.LanternAmber, Palette.Midnight) > 7.0,
            "amber on Midnight has to be able to carry a word, or the badge cannot say anything");
    }

    [Fact]
    public void EmberIsTheAmberThatIsAllowedToBeText()
    {
        // "Amber for text, 6.2:1". The sheet gives the accent two ambers on purpose: the bright one for
        // surfaces, this one for words - which includes the destructive button, where a red would fight the
        // brand and a bright amber would be unreadable.
        var ratio = Palette.Contrast(Palette.Ember, Palette.White);

        Assert.True(ratio is > 5.7 and < 6.7, $"Ember on white is {ratio:F1}:1; the sheet says 6.2:1");
        Assert.True(Palette.Contrast(Palette.White, Palette.Ember) > 5.5, "Ember has to carry white button text");
    }

    [Fact]
    public void TheWashThatMeansChosenIsNotTheWashThatMeansWarned()
    {
        // Both are pale washes and both are in the palette now: the accent's goes behind a destructive question's
        // badge, the other behind the row somebody has picked in a list. Painted the same, an ordinary choice looks
        // like a warning - which is how the first drawing of the new start window came out, and why the difference
        // is kept here in numbers as well as in words.
        Assert.False(
            Palette.SelectedWash == Palette.AccentWash,
            "the chosen row and the warning badge are painted with the same wash");

        var ratio = Palette.Contrast(Palette.Body, Palette.SelectedWash);

        Assert.True(
            ratio >= 4.5,
            $"a name on the chosen row reads at {ratio:F1}:1; the sheet asks for 4.5:1 for body text");
    }

    [Fact]
    public void TheGroundOfAChosenRowHasToBeSeenOrItMightNotHaveHappened()
    {
        // Two grounds, both blue, both in the palette, and the difference between them is whether anything is
        // standing on them. SelectedWash is a square under a mark - the file card's tile, measured off the mock -
        // and a pale tint is exactly right for that, because the rune on it is what the eye reads. Painted across a
        // whole list row as the only sign of a choice, the same tint is 1.17:1 against the card, and the window got
        // the report that clicking a chat did nothing: the choice was being made and nobody could see it being made.
        var againstTheCard = Palette.Contrast(Palette.Card, Palette.ChosenRow);

        Assert.True(
            againstTheCard >= 1.5,
            $"the ground a chosen row is painted with is {againstTheCard:F2}:1 against the card it sits on; a state change has to be seen to be a state change");

        Assert.True(
            Palette.ChosenRow != Palette.SelectedWash,
            "the row a person has chosen is painted with the tile ground, which is too pale to carry a choice alone");

        // And the name on the chosen row has not been made harder to read on the way, since the louder ground is
        // behind it. The chosen row's words are the heading ink; 7:1 is what this window asks of a heading.
        var name = Palette.Contrast(Palette.Heading, Palette.ChosenRow);

        Assert.True(name >= 7, $"a chosen chat's name reads at {name:F1}:1 on its own ground");
    }

    [Fact]
    public void TheNeutralsAreForReadingAndTheAccentsAreForLooking()
    {
        // "Neutrals 60%, Midnight 25%, Blue 10%" and "Amber is about 5%: the flame and an occasional highlight.
        // Keep it rare so it stays distinctive." A test cannot count the pixels of a screen that has not been
        // drawn; what it can say is which colours are permitted as ink on paper, because that is what decides
        // how much of the window ends up in ink at all.
        foreach (var (ink, what) in new[]
                 {
                     (Palette.Midnight, "headings, and what somebody typed"),
                     (Palette.Graphite, "body and secondary text"),
                     (Palette.SignalBlue, "a link, a selected word, a status that means connected"),
                     (Palette.Ember, "a pending transfer, and the one word in the palette allowed to be amber"),
                 })
        {
            var ratio = Palette.Contrast(ink, Palette.Paper);

            Assert.True(ratio >= 4.5, $"{what} in {Name(ink)} on Paper is {ratio:F1}:1");
        }

        // The two ambers are not interchangeable: one is a surface, one is an ink. If they ever get mixed up the
        // accent stops meaning anything, so the pair is pinned apart.
        Assert.NotEqual(Palette.LanternAmber.ToArgb(), Palette.Ember.ToArgb());
    }

    [Fact]
    public void StatusColoursAreTheThreeTheSheetNames()
    {
        // "Use Signal Blue for connected, Ember for a pending transfer and Graphite for offline. Always pair a
        // colour with a label or icon." The last half of that sentence is a rule about drawing, and it is tested
        // where the drawing happens (StatusStripTests); what is pinned here is that the three states exist, are
        // distinguishable from one another, and are the colours the sheet points at.
        Assert.Equal(Palette.SignalBlue.ToArgb(), Palette.StatusConnected.ToArgb());
        Assert.Equal(Palette.Ember.ToArgb(), Palette.StatusPending.ToArgb());
        Assert.Equal(Palette.Graphite.ToArgb(), Palette.StatusOffline.ToArgb());

        Assert.NotEqual(Palette.StatusConnected.ToArgb(), Palette.StatusOffline.ToArgb());
        Assert.NotEqual(Palette.StatusPending.ToArgb(), Palette.StatusOffline.ToArgb());
    }

    [Fact]
    public void PaperIsTheRoomAndWhiteIsTheCard()
    {
        // Two near-whites, deliberately: "App background" against "Cards, message bubbles". A window that is one
        // flat white has nowhere to put a card, and the new style is built out of cards.
        Assert.NotEqual(Palette.Paper.ToArgb(), Palette.White.ToArgb());
        Assert.True(Palette.Contrast(Palette.Paper, Palette.White) < 1.15, "the two whites must be nearly the same, or the card is a colour block");

        // And the hairline that separates them has to be visible on both without being a stroke of ink.
        var onPaper = Palette.Contrast(Palette.Mist, Palette.Paper);
        var onWhite = Palette.Contrast(Palette.Mist, Palette.White);

        Assert.True(onPaper is > 1.0 and < 1.6, $"Mist on Paper is {onPaper:F2}:1 - a divider, not a wall");
        Assert.True(onWhite is > 1.0 and < 1.6, $"Mist on White is {onWhite:F2}:1");
    }

    [Fact]
    public void TheOneToneTheSheetDoesNotNameIsStillTiedToIt()
    {
        // A placeholder, a disabled control, a secondary line on a dark surface: all three need an ink lighter
        // than body text, and the sheet does not list one. So it is derived from Graphite rather than picked, and
        // pinned between "still legible" and "still clearly not the body".
        var haze = Palette.Haze;

        var onWhite = Palette.Contrast(haze, Palette.White);
        var body = Palette.Contrast(Palette.Graphite, Palette.White);

        Assert.True(onWhite >= 2.5, $"a placeholder at {onWhite:F1}:1 is not a hint, it is a smudge");
        Assert.True(onWhite < body, "a placeholder has to be visibly quieter than what it is standing in for");
        Assert.True(Palette.Contrast(haze, Palette.Midnight) > 4.5, "the same tone is used for secondary lines on Midnight");
    }

    // ------------------------------------------------------------ and the window that wears them
    [Fact]
    public void TheChatWindowWearsTheNewStyle()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));
            form.Show();

            // The window is Paper and the conversation is a white card on it: that is the whole difference
            // between the old grey box and the new layout, and it is what lets a card be a card.
            AssertSame(Palette.Paper, form.BackColor, "the window");

            AssertSame(Palette.White, Ink(form, "rtbChat").Back, "the conversation is a card");
            AssertSame(Palette.White, Ink(form, "txtMessage").Back, "the box you type in is a card");
            // The control's own ink is the ink of what somebody typed, not the ink of a hint: a run that forgets
            // to name a colour has to stay readable, and a transcript with nothing in it is rarer than a run
            // that forgets.
            AssertSame(Palette.Heading, Ink(form, "rtbChat").Fore, "the ink a run falls back to");

            // The header of each column is secondary text, not a heading: the room's own name is the heading and
            // it lives above the conversation. The two are different colours because they sit on different
            // surfaces - the Rooms header is over the Midnight rail, the Members header over the window's paper.
            AssertSame(Palette.Quiet, Ink(form, "lblRoomsHeader").Fore, "the Rooms header, on a dark rail");
            AssertSame(Palette.Graphite, Ink(form, "lblMembersHeader").Fore, "the Members header, on paper");
            AssertSame(Palette.Graphite, Ink(form, "lblStatus").Fore, "the status line");

            // One primary action per window, and it is the one that sends: Signal Blue with white words.
            //
            // Measured with a room entered, because an asleep button is drawn pale on purpose and the colour
            // of a button that cannot be pressed is not the colour of the window's primary action.
            ((ListBox)Painting.Require(form, "lstRooms")).SelectedIndex = 0;

            for (var settle = 0; settle < 10; settle++)
            {
                Application.DoEvents();
                Thread.Sleep(10);
            }

            var send = Ink(form, "btnSend");

            // The button's shape is painted rather than cut, so its own background is the card it stands on
            // and the primary colour is in the pixels instead of in the property.
            AssertSame(Palette.Card, send.Back, "the surface the primary button stands on");
            Assert.True(
                Painting.Same(Painting.DominantInterior(Painting.Require(form, "btnSend")), Palette.Primary),
                $"the one primary button is painted {Painting.Html(Painting.DominantInterior(Painting.Require(form, "btnSend")))}, not the primary colour");
            AssertSame(Palette.PrimaryText, send.Fore, "what is written on it");

            form.Dispose();
        });
    }

    [Fact]
    public void EverythingWrittenInTheTranscriptCanStillBeReadOnIt()
    {
        // The new inks are the sheet's, and this is the test that keeps them honest against the new paper. The
        // bar is the same 4.5:1 the F13 tests used: a lab, a projector, a person at arm's length.
        var card = TranscriptStyle.BackgroundColor;

        foreach (var (ink, what) in new[]
                 {
                     (TranscriptStyle.ContentColor, "what somebody typed"),
                     (TranscriptStyle.HeadlineColor, "who said it, and when"),
                     (TranscriptStyle.NoticeContentColor, "a join or leave notice"),
                     (TranscriptStyle.NoticeHeadlineColor, "the time of a notice"),
                 })
        {
            var ratio = Palette.Contrast(ink, card);

            Assert.True(ratio >= 4.5, $"{what} in {Name(ink)} on the card is {ratio:F1}:1; 4.5:1 is what reading costs");
        }

        // The scaffolding still recedes: the line saying who and when is not the message.
        Assert.True(
            Palette.Contrast(TranscriptStyle.HeadlineColor, card) < Palette.Contrast(TranscriptStyle.ContentColor, card),
            "the headline must be quieter than the message, or the transcript is one grey block again");
    }

    private static void AssertSame(Color expected, Color actual, string what)
        => Assert.True(
            expected.ToArgb() == actual.ToArgb(),
            $"{what} is #{actual.ToArgb() & 0xFFFFFF:X6}, the new style says #{expected.ToArgb() & 0xFFFFFF:X6}");

    private static string Name(Color colour)
        => $"#{colour.ToArgb() & 0xFFFFFF:X6}";

    /// <summary>
    /// The two colours of the thing with this name - its surface and its ink - looked up wherever it lives.
    /// </summary>
    /// <remarks>
    /// Two things worth saying. A status bar's labels are <see cref="ToolStripItem"/>s rather than
    /// <see cref="Control"/>s, so they sit in no <c>Controls</c> collection: a finder that answers "the parent"
    /// when it finds nothing ends up asserting the window's colour instead of the status line's, which is exactly
    /// the sort of green that means nothing - and that is how this test passed while the status line was still
    /// black. So the strip is searched too, and a name that is not in the window is a failure rather than a
    /// default.
    /// </remarks>
    private static Paint Ink(Control parent, string name)
    {
        foreach (var child in parent.Controls)
        {
            if (child is not Control control)
            {
                continue;
            }

            if (control is StatusStrip strip)
            {
                foreach (ToolStripItem item in strip.Items)
                {
                    if (item.Name == name)
                    {
                        return new Paint(item.BackColor, item.ForeColor);
                    }
                }
            }

            if (control.Name == name)
            {
                return new Paint(control.BackColor, control.ForeColor);
            }

            var deeper = SomewhereIn(control, name);

            if (deeper is not null)
            {
                return deeper.Value;
            }
        }

        throw new Xunit.Sdk.XunitException($"nothing named {name} in a window called {parent.Name}");
    }

    /// <summary>The same search one level down, answering null instead of throwing, so the caller can keep looking.</summary>
    private static Paint? SomewhereIn(Control parent, string name)
    {
        try
        {
            return Ink(parent, name);
        }
        catch (Xunit.Sdk.XunitException)
        {
            return null;
        }
    }

    /// <summary>What a thing is painted with: the surface, and the ink on it. A pair, because a colour is only safe against the other.</summary>
    private readonly record struct Paint(Color Back, Color Fore);

}
