using System.Reflection;
using System.Text;
using Lantern.Core;
using Lantern.Domain;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// T12.3: the message box becomes an editor. A strip of tools above it, room for two lines in it, and what was
/// formatted inside it arrives in the room formatted - while the sentence itself stays exactly what the box holds,
/// so the length rule, the caret and the wire all go on telling the same story.
/// </summary>
public class StyledComposerTests
{
    // ---------------------------------------------------------------------------- the strip and the box

    [Fact]
    public void TheToolsSitAboveTheBoxTheyFormat()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));

            var strip = Find(form, "pnlFormat")!;
            var box = Box(form);

            foreach (var name in new[] { "btnBold", "btnItalic", "btnUnderline", "btnSize", "btnColor" })
            {
                Assert.Same(strip, Find(form, name)!.Parent);
            }

            // Emoji and Share are tools of the input area too, so they belong on the strip rather than beside it.
            Assert.Same(strip, Find(form, "btnEmoji")!.Parent);
            Assert.Same(strip, Find(form, "btnShare")!.Parent);

            Assert.True(strip.Bottom <= box.Top + 1, "the strip is not above the box");
            Assert.True(strip.Bottom <= SendButton(form).Top + 1, "the send button is not below the strip");

            // Send is beside the box on the box's own row rather than up on the strip with the tools: it is what
            // ends a message, not one of the ways of making one up.
            Assert.Same(box.Parent, SendButton(form).Parent);
            Assert.True(box.Right <= SendButton(form).Left + 1, "the send button is not beside the box");
        });
    }

    [Fact]
    public void TheBoxIsTwoLinesTall()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            var box = Box(form);

            Assert.True(box.Multiline, "a message that wraps has nowhere to go");
            Assert.True(box.Height >= 2 * box.Font.Height,
                $"the box is {box.Height}px tall, which is under two lines of {box.Font.Height}px");
        });
    }

    [Fact]
    public void AnEmptyBoxSaysWhatGoesInIt()
    {
        // A RichTextBox has no PlaceholderText, so the word is drawn by the box itself. A box with nothing in it
        // and nothing saying what it is for reads as a broken window rather than an empty one.
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            var box = Box(form);

            Assert.True(box.ShowsHint, "an empty box says nothing about itself");

            box.Text = "something typed";

            Assert.False(box.ShowsHint);
        });
    }

    // ------------------------------------------------------------------------- typing it in and sending it

    [Fact]
    public void AWordMadeBoldArrivesBold()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new Lantern.UI.HostForm(service);
            var box = Box(form);

            Enter(form);
            box.Text = "shout now";
            box.Select(0, 5);
            Click(form, "btnBold");
            Send(form);

            var styles = Styles(service, "shout now");

            Assert.Equal(2, styles.Count);
            Assert.Equal(5, styles[0].Length);
            Assert.True(styles[0].Bold);
            Assert.Equal(4, styles[1].Length);
            Assert.False(styles[1].Bold);
        });
    }

    [Fact]
    public void APlainMessageSaysNothingAboutStyling()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new Lantern.UI.HostForm(service);
            var box = Box(form);

            Enter(form);
            box.Text = "nothing special";
            Send(form);

            // Not "one plain run": an unformatted line must put no style field on the wire at all, so an old peer
            // and a new one read exactly the same frame (T12.1).
            Assert.Empty(Styles(service, "nothing special"));
        });
    }

    [Fact]
    public void MakingALineBoldAndThenItalicKeepsBoth()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new Lantern.UI.HostForm(service);
            var box = Box(form);

            Enter(form);
            box.Text = "emphasis";
            box.Select(0, 4);
            Click(form, "btnBold");
            Click(form, "btnItalic");
            Click(form, "btnUnderline");
            Send(form);

            var styles = Styles(service, "emphasis");

            // The trap this is here for: handing the control a new Font for the second flag replaced the whole
            // style mask, and the bold quietly disappeared under the italic.
            Assert.True(styles[0].Bold, "the bold was lost when italic went over it");
            Assert.True(styles[0].Italic);
            Assert.True(styles[0].Underline);
            Assert.False(styles[^1].Bold);
            Assert.False(styles[^1].Italic);
        });
    }

    [Fact]
    public void BoldOnAndBoldOffLeavesNothingToSay()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new Lantern.UI.HostForm(service);
            var box = Box(form);

            Enter(form);
            box.Text = "indecisive";
            box.Select(0, 6);
            Click(form, "btnBold");
            Click(form, "btnBold");
            Send(form);

            Assert.Empty(Styles(service, "indecisive"));
        });
    }

    [Fact]
    public void AWordGivenAColorArrivesWithThatColor()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new Lantern.UI.HostForm(service);
            var box = Box(form);

            Enter(form);
            box.Text = "red letters";
            box.Select(0, 3);
            Pick(form, "btnColor", "Green");
            Send(form);

            var styles = Styles(service, "red letters");

            // Named by the name the menu shows, and checked as the hex the wire carries: the menu says Green, the
            // room hears #008000, and both have to be true of the same click.
            Assert.Equal(Palette()["Green"], styles[0].Color);
            Assert.Equal("#008000", styles[0].Color);
            Assert.Null(styles[^1].Color);
        });
    }

    [Fact]
    public void AWordMadeLargeArrivesLarge()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new Lantern.UI.HostForm(service);
            var box = Box(form);

            Enter(form);
            box.Text = "say it bigger";
            box.Select(0, 4);
            Pick(form, "btnSize", "Large");
            Send(form);

            var styles = Styles(service, "say it bigger");

            Assert.Equal(StyledRun.Large, styles[0].Size);
            Assert.Equal(StyledRun.Normal, styles[^1].Size);
        });
    }

    [Fact]
    public void EmphasisDoesNotOutliveTheMessageItWasTypedFor()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new Lantern.UI.HostForm(service);
            var box = Box(form);

            Enter(form);
            box.Text = "first";
            box.Select(0, 5);
            Click(form, "btnBold");
            Send(form);

            box.Text = "second";
            Send(form);

            // Style state that survives a send is how a chat window turns into a ransom note: every word from
            // there on in bold, with no idea how it started.
            Assert.All(Styles(service, "second"), style => Assert.False(style.Bold));
        });
    }

    [Fact]
    public void SpacesAroundAMessageDoNotKnockTheRunsOutOfStep()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new Lantern.UI.HostForm(service);
            var box = Box(form);

            Enter(form);
            box.Text = "   shout   ";
            box.Select(3, 5);
            Click(form, "btnBold");
            Send(form);

            // The body is trimmed before it is sent. Runs counted against the untrimmed text would describe a
            // longer sentence than the one travelling with them, and the whole annotation is then refused
            // (T12.1) - the words would arrive and the emphasis would not.
            var styles = Styles(service, "shout");

            Assert.Single(styles);
            Assert.Equal(5, styles[0].Length);
            Assert.True(styles[0].Bold);
        });
    }

    [Fact]
    public void MoreStyleChangesThanTheWireCarriesAreFoldedNotDropped()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new Lantern.UI.HostForm(service);
            var box = Box(form);

            Enter(form);

            // Two hundred characters alternating plain and bold: a hundred runs, which is more than the wire will
            // carry. The message has to arrive with its formatting rather than without any.
            var body = new StringBuilder();

            for (var i = 0; i < 100; i++)
            {
                body.Append(i % 2 == 0 ? "ab" : "CD");
            }

            box.Text = body.ToString();
            box.Select(0, body.Length);
            Click(form, "btnBold");

            for (var at = 0; at < body.Length; at += 4)
            {
                box.Select(at, 2);
                Click(form, "btnBold");
            }

            Send(form);

            var styles = Styles(service, body.ToString());

            Assert.NotEmpty(styles);
            Assert.True(styles.Count <= StyledRun.MaxRuns,
                $"the wire was handed {styles.Count} runs, which is more than it takes");
            Assert.Equal(body.Length, styles.Sum(s => s.Length));
        });
    }

    // ---------------------------------------------------------------------------- what the box lets you do

    [Fact]
    public void EnterSendsAndShiftEnterIsLeftToTheBox()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new Lantern.UI.HostForm(service);
            var box = Box(form);

            Enter(form);
            box.Text = "two lines";
            box.Select(box.TextLength, 0);

            var sent = Key(form, Keys.Enter, shift: false);

            Assert.True(sent.SuppressKeyPress, "Enter reached the box and put a line break where a send belonged");
            Assert.Equal(string.Empty, box.Text);
            Assert.Contains("two lines", service.Transcript.OfType<TextMessage>().Select(m => m.Body));

            box.Text = "one line";
            box.Select(box.TextLength, 0);

            var breakLine = Key(form, Keys.Enter, shift: true);

            // The line break is the control's own work; this window only has to keep out of its way.
            Assert.False(breakLine.SuppressKeyPress);
            Assert.False(breakLine.Handled);
            Assert.DoesNotContain("one line", service.Transcript.OfType<TextMessage>().Select(m => m.Body));
        });
    }

    [Fact]
    public void TheLimitCountsCharactersSomebodyCounts()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            var box = Box(form);

            // A face is one character and two UTF-16 units. A control counting units would refuse the five
            // hundredth face at the wrong moment, silently, and say nothing about it.
            box.Text = string.Concat(Enumerable.Repeat("\U0001F600", ValidationRules.MessageMaxLength));

            Assert.Equal(ValidationRules.MessageMaxLength, ValidationRules.Length(box.Text));

            box.AppendText(" one more");

            Assert.Equal(ValidationRules.MessageMaxLength, ValidationRules.Length(box.Text));
            Assert.Contains(ValidationRules.MessageMaxLength.ToString(), form.StatusText, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void WhatIsCutOffIsSaidOutOfLoud()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            var box = Box(form);

            box.Text = new string('x', ValidationRules.MessageMaxLength - 3);
            var said = form.StatusText;

            box.AppendText("abcde");

            Assert.Equal(ValidationRules.MessageMaxLength, ValidationRules.Length(box.Text));
            Assert.NotEqual(said, form.StatusText);
            Assert.False(string.IsNullOrWhiteSpace(form.StatusText), "the tail vanished without a word about it");
        });
    }

    [Fact]
    public void APasteArrivesAsTextAndNotAsSomebodyElsesFormatting()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            var box = Box(form);

            Enter(form);
            box.Text = "here comes: ";
            box.Select(box.TextLength, 0);

            Assert.True(Paste(form, () => "pasted words"));
            Assert.Equal("here comes: pasted words", box.Text);

            // Pasted rich text bringing its own bold would put formatting on screen that the person never asked
            // for - and the wire carries none of what Word thinks that sentence looks like.
            Assert.Equal(FontStyle.Regular, StyleAt(box, box.Text.IndexOf("pasted", StringComparison.Ordinal)));
        });
    }

    [Fact]
    public void APasteWithNothingToSaySaysSo()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            var box = Box(form);

            Enter(form);
            box.Text = "untouched";
            var said = form.StatusText;

            Assert.False(Paste(form, () => string.Empty));

            Assert.Equal("untouched", box.Text);
            Assert.NotEqual(said, form.StatusText);
        });
    }

    // --------------------------------------------------------------------------- the tools say where they are

    [Fact]
    public void AToolShowsThatItIsOn()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            var box = Box(form);

            Enter(form);
            box.Text = "hello";
            box.Select(0, 2);
            Click(form, "btnBold");

            Assert.Equal(ComposerStyle.ToolOnColor, Find(form, "btnBold")!.BackColor);

            Click(form, "btnBold");

            Assert.Equal(ComposerStyle.ToolOffColor, Find(form, "btnBold")!.BackColor);
        });
    }

    [Fact]
    public void MovingTheCaretIntoPlainTextShowsTheToolIsOff()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            var box = Box(form);

            Enter(form);
            box.Text = "bold plain";
            box.Select(0, 4);
            Click(form, "btnBold");

            Assert.Equal(ComposerStyle.ToolOnColor, Find(form, "btnBold")!.BackColor);

            box.Select(6, 0);

            Assert.Equal(ComposerStyle.ToolOffColor, Find(form, "btnBold")!.BackColor);
        });
    }

    /// <summary>
    /// The tool that says how big the next words will be has to say it before anybody has typed anything.
    /// <para>
    /// This used to be measured after a message had been entered, and it passed - while the window as first shown
    /// offered Large. The reason is the box rather than the tool: a RichEdit carries its own insertion ink, scaled
    /// by the screen, and until the window has been shown and its own font pushed down, an empty box reports
    /// thirteen points against its own nine. Anything read off the caret in that moment is a size nobody asked for.
    /// </para>
    /// </summary>
    [Fact]
    public void TheSizeToolOpensOnTheSizeTheNextWordsWillBe()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            form.Show();
            Pump();

            var box = Box(form);
            var size = Find(form, "btnSize")!;

            // The ink waiting at the caret, before anyone has touched it, is the size the box writes at.
            var pending = InputFormatting.FlagsHere(box);

            Assert.True(
                pending.Size == StyledRun.Normal,
                $"the box is set to type at {ComposerStyle.SizeName(pending.Size)} before anybody has asked for a size");

            Assert.Equal(box.Font.Size, size.Font.Size, 1);

            Assert.True(
                Menu(form, "btnSize").Items.Cast<ToolStripMenuItem>().Single(i => i.Checked).Text == "Normal",
                "the size menu opens ticked on something other than normal");

            // Choosing a size needs a room: until one is joined the box is disabled and every tool handler turns
            // around at the door. Which is also why the opening claims above are worth having - a person sees the
            // tools before any of them work.
            Enter(form);
            Pump();

            Pick(form, "btnSize", "Large");
            Pump();

            Assert.True(size.Font.Size > box.Font.Size, "the tool does not show the size it is offering");
        });
    }

    /// <summary>
    /// The tools have to reach the box before anybody has written a word in it.
    /// <para>
    /// Every earlier test of the three tools used a box that already had words in it, so nothing had ever asked what
    /// happens to the person who sets the size and the colour first and then types - which is the order the tools
    /// invite, since they are above the box. The word is put in with <see cref="RichTextBox.SelectedText"/>, because
    /// that is the insertion a keystroke performs; AppendText moves the caret first, and a caret moved is an ink
    /// re-chosen, so it would be measuring the wrong thing.
    /// </para>
    /// <para>
    /// A room is joined first, and not for tidiness: the box is disabled until one is, and every tool handler turns
    /// around at the door when it is. A test that clicked tools on a window nobody has joined would be measuring a
    /// locked door and calling the room empty.
    /// </para>
    /// </summary>
    [Fact]
    public void TheToolsReachABoxNobodyHasWrittenInYet()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            form.Show();
            Pump();

            Enter(form);
            Pump();

            var box = Box(form);

            Assert.True(box.Enabled, "the box is meant to be writable once a room is joined");
            Assert.True(box.TextLength == 0, "the box is meant to start empty");

            Click(form, "btnBold");
            Pick(form, "btnColor", "Green");
            Pick(form, "btnSize", "Large");

            Pump();

            var waiting = InputFormatting.FlagsHere(box);

            Assert.True(waiting.Bold, "the bold tool does not reach an empty box");
            Assert.True(
                waiting.Color == Palette()["Green"]!,
                $"the colour tool does not reach an empty box: {waiting.Color ?? "none"}");
            Assert.True(
                waiting.Size == StyledRun.Large,
                $"the size tool does not reach an empty box: {ComposerStyle.SizeName(waiting.Size)}");

            // And the words arrive in it, which is the part a person judges the feature by.
            box.SelectedText = "hello";
            Pump();

            var sent = InputFormatting.RunsOf(box, 0, box.TextLength);

            Assert.True(sent.Count == 1, $"one run was expected across the word, and {sent.Count} arrived");

            var run = sent[0];

            Assert.True(
                run.Bold && run.Color == Palette()["Green"]! && run.Size == StyledRun.Large,
                $"the first word came out {run.Bold}/{run.Color ?? "none"}/{ComposerStyle.SizeName(run.Size)}");
        });
    }

    /// <summary>
    /// The two tools that open a list take no more of the strip than the mark they show needs.
    /// <para>
    /// They used to be 58 dots apiece, which is what the size tool needed when its word was set to thirteen points
    /// with an arrow typed after it - and so the colour tool, whose word never changes size, carried thirteen dots of
    /// blank card on each side of an "A". The width of a tool is what a person reads as the tool, and a tool that is
    /// mostly empty card reads as something broken rather than as something narrow.
    /// </para>
    /// <para>
    /// Measured from the face of the button, not from its properties: the outline is skipped (it is the button's edge
    /// rather than what the button is showing) and what is left is the gap of card between that outline and the ink.
    /// The gap has to be there - words pressed against an outline look cut off - and has to be small.
    /// </para>
    /// </summary>
    [Fact]
    public void TheDropdownToolsAreNoWiderThanWhatTheyShow()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            form.Show();
            Pump();

            Enter(form);
            Pump();

            var size = Find(form, "btnSize")!;
            var color = Find(form, "btnColor")!;

            foreach (var (tool, showing) in new[] { (size, "normal"), (size, "large"), (color, "colour") })
            {
                if (showing == "large")
                {
                    Pick(form, "btnSize", "Large");
                    Pump();
                }

                var (left, right) = InkSpan(tool);

                Assert.True(left > Edge, $"{tool.Name} at {showing}: its mark is against the outline on the left");
                Assert.True(right < tool.Width - Edge, $"{tool.Name} at {showing}: its mark is cut off on the right");
                Assert.True(
                    left - Edge <= Room && tool.Width - Edge - right <= Room,
                    $"{tool.Name} at {showing} carries {left - Edge} and {tool.Width - Edge - right} dots of blank card beside its mark");
            }

            Assert.True(
                size.Width + color.Width <= 76,
                $"the two list tools take {size.Width} + {color.Width} of the strip between them");
        });
    }

    /// <summary>How many dots of outline to skip when photographing a tool, and how much card is allowed inside it.</summary>
    private const int Edge = 4;

    /// <summary>
    /// The most blank card allowed between a tool's outline and its mark. A dot more or less than this is not
    /// visible; a band of it is, and the colour tool used to carry thirteen on each side of one letter.
    /// </summary>
    private const int Room = 9;

    /// <summary>The leftmost and rightmost columns inside the outline that hold the tool's own ink.</summary>
    private static (int Left, int Right) InkSpan(Control tool)
    {
        using var shot = new Bitmap(tool.Width, tool.Height);
        tool.DrawToBitmap(shot, new Rectangle(0, 0, tool.Width, tool.Height));

        var left = -1;
        var right = -1;

        for (var x = Edge; x < tool.Width - Edge; x++)
        {
            for (var y = Edge / 2; y < tool.Height - Edge / 2; y++)
            {
                // Anything darker than the card the tool stands on: the word, the arrow, or a smear of neither.
                if (Painting.Distance(shot.GetPixel(x, y), Lantern.UI.Palette.Card) > 90)
                {
                    if (left < 0)
                    {
                        left = x;
                    }

                    right = x;

                    break;
                }
            }
        }

        return (left, right);
    }

    [Fact]
    public void TheColorToolWearsTheColorItIsAboutToGive()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));

            Enter(form);
            Pick(form, "btnColor", "Purple");

            Assert.Equal(Palette()["Purple"], Hex(Find(form, "btnColor")!.ForeColor));
        });
    }

    [Fact]
    public void TheSizeToolOpensAMenuOfTheThreeSizes()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            var menu = Menu(form, "btnSize");

            Assert.Equal(["Small", "Normal", "Large"], menu.Items.Cast<ToolStripMenuItem>().Select(i => i.Text));

            // The menu means what it says by being what it says: the Small row is set in the small font. Three words
            // of one size ask the person reading them to already know the answer.
            var points = menu.Items.Cast<ToolStripMenuItem>().Select(i => i.Font.SizeInPoints).ToList();

            Assert.True(points[0] < points[1] && points[1] < points[2],
                $"the size menu was set {string.Join(", ", points)} points, which does not get bigger going down");

            // And the menu is found from the button it belongs to, which is also how a right-click finds it.
            Assert.Same(menu, ((Button)Find(form, "btnSize")!).ContextMenuStrip);
            Assert.NotSame(menu, Menu(form, "btnColor"));
        });
    }

    [Fact]
    public void TheToolsStillFitWhatTheySayAtTheSizeTheyShow()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            var size = (Button)Find(form, "btnSize")!;
            var colour = (Button)Find(form, "btnColor")!;
            var box = Box(form);

            // A room first, and words to put the caret in: with nowhere to send the box is shut, the menu picks
            // nothing, and this test would measure the same 9-point button three times and think it had proved
            // something.
            Enter(form);
            box.Text = "measure me";
            box.Select(0, 6);

            // The size tool is drawn at the size it is about to give, which means its own word gets bigger every
            // time it is used - and a button whose word is cut off says "A" where it meant "Aa". Measured, not
            // eyeballed, because the widths depend on the machine's font as much as on these numbers.
            foreach (var name in new[] { "Small", "Normal", "Large" })
            {
                Pick(form, "btnSize", name);

                Assert.True(Fits(size),
                    $"at {size.Font.SizeInPoints} points the size tool's '{size.Text}' needs " +
                    $"{Needed(size)}px of the {size.ClientSize.Width}px it has");
            }

            Assert.True(Fits(colour),
                $"the colour tool's '{colour.Text}' needs {Needed(colour)}px of the {colour.ClientSize.Width}px it has");
        });
    }

    /// <summary>
    /// What says "this one opens a list" is the list, not an arrow typed into the word.
    /// <para>
    /// The two menu tools used to wear "Aa ▼" and "A ▼", and the arrow rather than the letter is what made them
    /// twice as wide as the buttons beside them: at the size the size tool demonstrates its word, the arrow cost
    /// more dots than the word did, and the colour tool ended up a single letter standing in a field of blank card.
    /// The arrow has gone, and what answers for it is what these tools have always also done - each is named for the
    /// thing it changes, and clicking it opens the list of choices the arrow was only advertising.
    /// </para>
    /// <para>
    /// The part about the font's glyph table goes with it. That claim was worth having while a code point was being
    /// typed into a word, because a family with no glyph for it draws .notdef: a box on a toolbar, meaning nothing,
    /// about the width of the arrow it was meant to be. Nothing wears that code point now.
    /// </para>
    /// </summary>
    [Fact]
    public void TheListToolsSayWhatTheyChangeWithoutAnArrow()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            var size = (Button)Find(form, "btnSize")!;
            var colour = (Button)Find(form, "btnColor")!;

            Assert.True(size.Text == "Aa" && colour.Text == "A", "one of the two list tools still wears a typed arrow");

            Assert.True(size.AccessibleName == "Font size", "the size tool no longer says which thing it changes");
            Assert.True(colour.AccessibleName == "Font colour", "the colour tool no longer says which thing it changes");

            // And the list itself, which is the whole of the affordance now: three sizes, and the palette.
            Assert.True(Menu(form, "btnSize").Items.Count == 3, "the size tool no longer opens the three sizes");
            Assert.True(Menu(form, "btnColor").Items.Count >= 6, "the colour tool no longer opens the palette");
        });
    }

    [Fact]
    public void TheColorToolOpensAMenuOfTheWholePalette()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            var items = Menu(form, "btnColor").Items.Cast<ToolStripMenuItem>().ToList();

            // Every colour the composer can put on the wire is offered, each in the colour it stands for: black
            // first, because it is what the box writes words in when nothing has been chosen. A menu offering
            // three of six leaves the rest to be found by cycling, which is what this replaced.
            Assert.Equal(["Black", "Red", "Orange", "Green", "Blue", "Purple", "Pink"],
                items.Select(i => i.Text));

            foreach (var item in items)
            {
                Assert.Equal(item.Text, Palette().Single(p => p.Value == Hex(item.ForeColor)).Key);
            }
        });
    }

    /// <summary>
    /// What the colour tool starts on. "Automatic" is a word about the machine, and a tool whose first offering is a
    /// word rather than a colour leaves a person to guess what their words will look like; the box writes unchosen
    /// words in black, so black is what it offers first and what its face wears.
    /// </summary>
    [Fact]
    public void TheColorToolOpensOnBlackRatherThanOnTheWordAutomatic()
    {
        var ink = ComposerStyle.Default;

        Assert.True(ink.Name == "Black", $"the colour tool's default is called \"{ink.Name}\"");

        Assert.True(
            // Compared by channels, not as Color structs: Color.Black carries a name and a state, and a colour made
            // from the same three numbers does not compare equal to it.
            ink.Color?.ToArgb() == Color.Black.ToArgb(),
            $"\"{ink.Name}\" is #{(ink.Color?.R ?? 0):X2}{(ink.Color?.G ?? 0):X2}{(ink.Color?.B ?? 0):X2}, not black");

        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            var button = (Button)Find(form, "btnColor")!;

            Assert.True(
                button.ForeColor.ToArgb() == Color.Black.ToArgb(),
                $"the colour tool's face wears #{button.ForeColor.R:X2}{button.ForeColor.G:X2}{button.ForeColor.B:X2} before anything is chosen");
        });
    }

    /// <summary>And the black it opens on is a colour that travels, not a word that means nothing.</summary>
    [Fact]
    public void ChoosingBlackPutsBlackOnTheWire()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new Lantern.UI.HostForm(service);
            var box = Box(form);

            Enter(form);
            box.Text = "ink on purpose";
            box.Select(0, box.TextLength);
            Pick(form, "btnColor", "Black");
            Send(form);

            var colours = Styles(service, "ink on purpose").Select(style => style.Color).ToList();

            Assert.True(
                colours.Count > 0 && colours.All(colour => colour == "#000000"),
                $"the words made black carried {string.Join(", ", colours.Select(colour => colour ?? "nothing"))} on the wire");
        });
    }

    /// <summary>
    /// The colour menu holds colours. It used to close with the word "Automatic", which is not a colour but a
    /// statement about the machine: choosing it put nothing on the wire, and what the words then looked like was
    /// settled by whichever window read them.
    /// <para>
    /// The absence itself is not withdrawn - a run that says nothing about colour is still what arrives from a peer
    /// that says nothing, and StyledTranscriptTests pins that such words are written in the reading window's own
    /// ink. What is withdrawn is the offer of it, in a menu where every other entry is a colour somebody can see.
    /// </para>
    /// </summary>
    [Fact]
    public void TheColorMenuOffersNothingThatIsNotAColor()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            var items = Menu(form, "btnColor").Items.Cast<ToolStripMenuItem>().ToList();

            Assert.True(
                items.All(item => item.Tag is Color),
                $"the colour menu offers {items.Count(i => i.Tag is not Color)} entries carrying no colour: {string.Join(", ", items.Where(i => i.Tag is not Color).Select(i => i.Text))}");

            Assert.True(
                items.All(item => !string.Equals(item.Text, "Automatic", StringComparison.OrdinalIgnoreCase)),
                "the colour menu still offers the word Automatic");
        });
    }

    /// <summary>
    /// The menu marks the ink the words are in, which for words nothing has been said about is this window's own
    /// black. The tool's face already wears black for that reason; a menu marking nothing would disagree with the
    /// button it opens from.
    /// </summary>
    /// <summary>
    /// The ink that hides a face is furniture. The box cannot draw a picture where a character is, so it paints the
    /// face over the character and inks the character with the control's background colour to keep its own glyph
    /// from showing through. Read back as a colour, that white is a colour nobody chose - and the colour tool then
    /// wears white words on a white card, which is a tool that has disappeared.
    /// </summary>
    [Fact]
    public void TheInkThatHidesAFaceIsNeverWornByTheColourTool()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new Lantern.UI.HostForm(service);
            var box = Box(form);
            var tool = (Button)Find(form, "btnColor")!;

            Enter(form);

            box.Text = "say " + Face;
            box.Select(box.TextLength, 0);

            Settle();

            Assert.True(
                tool.ForeColor.ToArgb() != tool.BackColor.ToArgb(),
                $"the colour tool wears #{tool.ForeColor.R:X2}{tool.ForeColor.G:X2}{tool.ForeColor.B:X2} on a card of #{tool.BackColor.R:X2}{tool.BackColor.G:X2}{tool.BackColor.B:X2}: a face beside the caret made the tool invisible");

            // Deleting it - a backspace with the caret after the face - must not leave the ink behind either. The
            // box carries the colour of the character to the left of the caret into whatever is typed next, which
            // is why the tool was still blank after the face had gone.
            box.Select(box.TextLength - 1, 1);
            box.SelectedText = string.Empty;

            Settle();

            Assert.True(
                tool.ForeColor.ToArgb() != tool.BackColor.ToArgb(),
                $"after the face was deleted the colour tool still wears #{tool.ForeColor.R:X2}{tool.ForeColor.G:X2}{tool.ForeColor.B:X2} on a card of #{tool.BackColor.R:X2}{tool.BackColor.G:X2}{tool.BackColor.B:X2}");
        });
    }

    private const string Face = "☺️";

    private static void Settle()
    {
        for (var beat = 0; beat < 12; beat++)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
    }

    [Fact]
    public void TheColorMenuMarksTheInkTheWordsAreIn()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            var box = Box(form);

            Enter(form);
            box.Text = "plain and coloured";
            box.Select(0, 5);

            Assert.True(
                Item(form, "btnColor", "Black").Checked,
                "words nobody has coloured are not marked black, which is the ink they stand in");

            box.Select(0, 5);
            Pick(form, "btnColor", "Blue");

            Assert.True(Item(form, "btnColor", "Blue").Checked, "the colour just chosen is not the one the menu marks");
            Assert.False(Item(form, "btnColor", "Black").Checked, "the menu marks black under words that are blue");

            box.Select(11, 8);
            Assert.True(Item(form, "btnColor", "Black").Checked, "the words left uncoloured lost their mark when the menu moved elsewhere");
        });
    }

    [Fact]
    public void TheMenuSaysWhichChoiceIsAlreadyMade()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            var box = Box(form);

            Enter(form);
            box.Text = "big and small";
            box.Select(0, 3);
            Pick(form, "btnSize", "Large");

            Assert.True(SizeItem(form, "Large").Checked, "the size was chosen and the menu still says otherwise");
            Assert.False(SizeItem(form, "Small").Checked);

            // The caret is what the menu reports, because the caret is what the next character gets.
            box.Select(10, 3);
            Assert.True(SizeItem(form, "Normal").Checked);
            box.Select(0, 3);
            Assert.True(SizeItem(form, "Large").Checked);
        });
    }

    [Fact]
    public void TheEmojiToolIsAFaceWithNothingBesideIt()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            var emoji = (Button)Find(form, "btnEmoji")!;

            // The face is the label. "Emoji" beside a face says it twice, and the second time in a language the face
            // does not need. The word still exists for the two people asking in other ways: one who cannot see the
            // screen, and one hovering over a button they have not clicked yet.
            Assert.Equal(string.Empty, emoji.Text);
            Assert.NotNull(emoji.Image);
            Assert.Equal("Emoji", emoji.AccessibleName);
            Assert.Contains("emoji", ToolTipOf(form, emoji), StringComparison.OrdinalIgnoreCase);
            AssertWhole(emoji);
        });
    }

    [Fact]
    public void TheShareToolIsAPageNotAWord()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            var share = (Button)Find(form, "btnShare")!;

            Assert.Equal(string.Empty, share.Text);
            Assert.NotNull(share.Image);
            Assert.Contains("share", share.AccessibleName, StringComparison.OrdinalIgnoreCase);
            AssertWhole(share);

            // A page says "a file", not "a picture or a file", so the hover has to finish what the icon starts.
            var tip = ToolTipOf(form, share);
            Assert.Contains("picture", tip, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("file", tip, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public void AFaceIsDrawnWholeWhereverItIsDrawn()
    {
        // Measured before this was fixed: in a cell of N pixels drawn at an em of N, the ink of a face reached the
        // last column and row at every size tried, and a flag ran off both sides besides. A COLR emoji's ink box is
        // not its em box, so no choice of baseline makes it fit. Whatever is clipped here is clipped in the toolbar,
        // in the picker and in the transcript at once, because one method draws all three.
        Assert.True(Lantern.UI.ColorEmoji.Available, "this machine has no emoji font to measure");

        foreach (var face in new[] { "🙂", "😀", "👍", "🎉", "🇻🇳", "🐧" })
        {
            foreach (var pixels in new[] { 16, 18, 22, 30 })
            {
                var glyph = Lantern.UI.ColorEmoji.Glyph(face, pixels);

                Assert.NotNull(glyph);
                var ink = InkBox(glyph, $"{face} at {pixels} was drawn with nothing inked in it");

                Assert.True(ink.Left >= 1 && ink.Top >= 1 && ink.Right <= pixels - 2 && ink.Bottom <= pixels - 2,
                    $"{face} at {pixels} was drawn from ({ink.Left},{ink.Top}) to ({ink.Right},{ink.Bottom}) in a " +
                    $"{pixels}x{pixels} cell, so part of it is outside the cell");

                // Square, because that is what an emoji is and what the line it sits on is sized by.
                Assert.Equal(pixels, glyph.Width);
                Assert.Equal(pixels, glyph.Height);
                glyph.Dispose();
            }
        }
    }

    [Fact]
    public void TheToolsAreGreyedOutWithTheBoxWhenThereIsNowhereToSend()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new Lantern.UI.HostForm(service);
            var box = Box(form);

            // Wherever the box cannot be typed in, a tool that still worked would be formatting a message that
            // cannot be sent.
            Assert.False(box.Enabled, "this is not the state the test is about");

            foreach (var name in new[] { "btnBold", "btnItalic", "btnUnderline", "btnSize", "btnColor" })
            {
                Assert.False(Find(form, name)!.Enabled, $"{name} works while the message box does not");
            }
        });
    }

    [Fact]
    public void CtrlVIsWhatPutsWordsInTheBox()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));

            form.Show();
            Enter(form);

            WithClipboard("copied from elsewhere", () =>
            {
                KeyDown(form, Keys.V | Keys.Control);

                Assert.Equal("copied from elsewhere", Box(form).Text);
            });
        });
    }

    [Fact]
    public void AWindowOpeningPastesNothing()
    {
        // The RichEdit window behind the message box is sent messages with the paste message number while it is
        // being created - before the form has finished showing, with nobody at the keyboard. A box that believed
        // those pasted whatever was sitting on the clipboard into a message the person had not started typing, and
        // said nothing about it. So opening a window is not a paste, whatever the message says it is.
        const string clipboard = "something from earlier";

        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));

            WithClipboard(clipboard, () =>
            {
                form.Show();
                Pump();
                Enter(form);
                Pump();

                Assert.Equal(string.Empty, Box(form).Text);
            });
        });
    }

    [Fact]
    public void APasteOnlyHappensWhenSomebodyHoldsAKey()
    {
        Assert.False(Lantern.UI.MessageInput.IsPasteGesture(Keys.None));
        Assert.True(Lantern.UI.MessageInput.IsPasteGesture(Keys.Control));
        Assert.True(Lantern.UI.MessageInput.IsPasteGesture(Keys.Shift));
    }

    // ------------------------------------------------------------------------------------------ the domain

    [Fact]
    public void TooManyRunsAreFoldedWithoutLosingTheSentence()
    {
        var runs = new List<StyledRun>();

        for (var i = 0; i < 300; i++)
        {
            runs.Add(i % 2 == 0 ? new StyledRun(1) : new StyledRun(1, Bold: true));
        }

        var folded = StyledRun.Fold(runs, StyledRun.MaxRuns);

        Assert.True(folded.Count <= StyledRun.MaxRuns);
        Assert.Equal(300, folded.Sum(r => r.Length));
        // Nothing invented: every run that comes out is a style that went in, whatever it ended up covering.
        Assert.All(folded, run => Assert.Contains(run with { Length = 0 }, runs.Select(r => r with { Length = 0 })));
    }

    [Fact]
    public void FoldingLeavesAloneWhatAlreadyFits()
    {
        var runs = new List<StyledRun> { new(3, Bold: true), new(4, Color: "#0000C0") };

        Assert.Equal(runs, StyledRun.Fold(runs, StyledRun.MaxRuns));
    }

    [Fact]
    public void AdjacentRunsWithTheSameStyleAreOneRun()
    {
        var folded = StyledRun.Fold(
            [new StyledRun(2, Bold: true), new StyledRun(3, Bold: true), new StyledRun(1)],
            StyledRun.MaxRuns);

        Assert.Equal(2, folded.Count);
        Assert.Equal(5, folded[0].Length);
    }

    // ------------------------------------------------------------------------------------------ helpers

    private static MessageInput Box(Control form) => (MessageInput)Find(form, "txtMessage")!;

    private static Button SendButton(Control form) => (Button)Find(form, "btnSend")!;

    private static Control? Find(Control root, string name)
    {
        if (root.Name == name)
        {
            return root;
        }

        foreach (Control child in root.Controls)
        {
            if (Find(child, name) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    private static void Enter(Control form) => ((ListBox)Find(form, "lstRooms")!).SelectedIndex = 0;

    /// <summary>Clicks the tool the way the mouse would: the handler its Click event is wired to.</summary>
    private static void Click(Control form, string tool) => Invoke(form, $"Btn{tool[3..]}_Click", Find(form, tool)!);

    private static void Send(Control form) => Invoke(form, "BtnSend_Click", SendButton(form));

    private static void Invoke(Control form, string handler, object argument)
        => typeof(Lantern.UI.ChatForm)
            .GetMethod(handler, BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(form, [argument, EventArgs.Empty]);

    /// <summary>Runs a body with this on the clipboard, then puts back whatever was there before.</summary>
    private static void WithClipboard(string words, Action body)
    {
        var was = Clipboard.ContainsText() ? Clipboard.GetText() : null;

        Clipboard.Clear();
        Clipboard.SetDataObject(words, copy: true);

        try
        {
            body();
        }
        finally
        {
            Clipboard.Clear();

            if (was is not null)
            {
                Clipboard.SetDataObject(was, copy: true);
            }
        }
    }

    /// <summary>Presses a key down in the message box, which is how the window's own key handling is reached.</summary>
    private static void KeyDown(Control form, Keys key)
        => typeof(Lantern.UI.ChatForm)
            .GetMethod("TxtMessage_KeyDown", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(form, [Box(form), new KeyEventArgs(key)]);

    private static void Pump()
    {
        for (var i = 0; i < 20; i++)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
    }

    private static bool Paste(Control form, Func<string> clipboardText)
        => (bool)typeof(Lantern.UI.ChatForm)
            .GetMethod("PastePlain", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(form, [clipboardText])!;

    private static KeyEventArgs Key(Control form, Keys key, bool shift)
    {
        var e = new KeyEventArgs(shift ? key | Keys.Shift : key);

        typeof(Lantern.UI.ChatForm)
            .GetMethod("TxtMessage_KeyDown", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(form, [Box(form), e]);

        return e;
    }

    private static FontStyle StyleAt(RichTextBox box, int index)
    {
        box.Select(index, 1);

        return box.SelectionFont?.Style ?? FontStyle.Regular;
    }

    /// <summary>The arrow on the two tools that open a menu (U+25BC, black down-pointing triangle).</summary>
    /// <summary>The word a tool draws, in the font it is drawn in, does it fit inside the tool?</summary>
    private static bool Fits(Button tool) => Needed(tool) <= tool.ClientSize.Width;

    private static int Needed(Button tool) =>
        TextRenderer.MeasureText(tool.Text, tool.Font, Size.Empty, TextFormatFlags.NoPadding).Width;

    /// <summary>Chooses one row of the menu a tool carries, the way a person does.</summary>
    private static void Pick(Control form, string tool, string item) => Item(form, tool, item).PerformClick();

    private static ToolStripMenuItem Item(Control form, string tool, string item) =>
        Menu(form, tool).Items.Cast<ToolStripMenuItem>().Single(i => i.Text == item);

    private static ToolStripMenuItem SizeItem(Control form, string item) => Item(form, "btnSize", item);

    /// <summary>The menu a tool button carries - found from the button, because that is where it belongs.</summary>
    private static ContextMenuStrip Menu(Control form, string tool)
    {
        var menu = ((Button)Find(form, tool)!).ContextMenuStrip;

        Assert.NotNull(menu);

        return menu!;
    }

    /// <summary>The palette as name to hex: what the menu shows, and what the wire carries.</summary>
    private static Dictionary<string, string?> Palette() =>
        ComposerStyle.Palette.ToDictionary(ink => ink.Name, ink => ink.Color is { } colour ? Hex(colour) : null);

    private static string Hex(Color colour) => $"#{colour.R:X2}{colour.G:X2}{colour.B:X2}";

    private static string ToolTipOf(Control form, Control target)
    {
        var field = typeof(Lantern.UI.ChatForm).GetField("toolTip", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var tip = (System.Windows.Forms.ToolTip)field.GetValue((Lantern.UI.ChatForm)form)!;

        return tip.GetToolTip(target) ?? string.Empty;
    }

    /// <summary>A button whose picture is no bigger than the room the button gives it, and is not blank.</summary>
    private static void AssertWhole(Button button)
    {
        Assert.NotNull(button.Image);
        Assert.True(button.Image!.Width <= button.ClientSize.Width && button.Image.Height <= button.ClientSize.Height,
            $"{button.Name} holds a {button.Image.Width}x{button.Image.Height} picture in a " +
            $"{button.ClientSize.Width}x{button.ClientSize.Height} space, and WinForms cuts the difference");

        // A picture with nothing inked in it looks exactly like a button whose icon failed to load.
        InkBox((Bitmap)button.Image!, $"{button.Name}'s picture is blank");
    }

    /// <summary>The rectangle some picture's ink covers, counting the last inked row and column as inside.</summary>
    private record struct InkBounds(int Left, int Top, int Right, int Bottom);

    /// <summary>
    /// The rectangle the non-transparent pixels of a picture cover, last inked row and column counted as inside.
    /// A picture with nothing inked in it is the failure the caller would otherwise have to think of, so it fails here.
    /// </summary>
    private static InkBounds InkBox(Bitmap bitmap, string because)
    {
        var left = bitmap.Width;
        var top = bitmap.Height;
        var right = -1;
        var bottom = -1;

        for (var y = 0; y < bitmap.Height; y++)
        {
            for (var x = 0; x < bitmap.Width; x++)
            {
                if (bitmap.GetPixel(x, y).A > 0)
                {
                    left = Math.Min(left, x);
                    top = Math.Min(top, y);
                    right = Math.Max(right, x);
                    bottom = Math.Max(bottom, y);
                }
            }
        }

        Assert.True(right >= 0, because);

        return new InkBounds(left, top, right, bottom);
    }

    /// <summary>The styling the room was told about for one line - and a complaint if the line never got there.</summary>
    private static IReadOnlyList<StyledRun> Styles(FakeChatService service, string body)
    {
        var message = service.Transcript.OfType<TextMessage>().LastOrDefault(m => m.Body == body);

        Assert.NotNull(message);

        return message!.Styles;
    }
}
