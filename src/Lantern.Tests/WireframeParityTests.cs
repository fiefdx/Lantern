using Lantern.Core;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// T6.2: the wireframes are what the class was asked to build to, so the words on the window are pinned here.
/// A polish pass that is not written down is a polish pass that gets undone in the next task.
/// </summary>
public sealed class WireframeParityTests
{
    [Fact]
    public void TheWindowsAreTitledAsTheFiguresTitleThem()
    {
        Sta.Run(() =>
        {
            using var host = new Lantern.UI.HostForm(new FakeChatService("Haitao"));
            using var client = new Lantern.UI.ClientForm(new FakeChatService("Victory", isHost: false));

            // "Lantern - host" and "Lantern - client": the two figures, word for word. It matters more than it
            // looks - in a field test four laptops are open at once and the title bar is how you know which
            // one is the host before you click anything.
            // The figures write "Lantern - host" and "Lantern - client"; the window capitalises the role word,
            // because the two are otherwise one letter apart on a taskbar. The same word stands in amber in
            // the title band this program draws (TitleBar) - a caption it does not draw can be reworded but
            // not coloured one word at a time.
            Assert.Equal("Lantern - Host", host.Text);
            Assert.Equal("Lantern - Client", client.Text);
        });
    }

    [Fact]
    public void TheMenusAreTheFourInTheFigure()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));

            var menu = Assert.IsType<MenuStrip>(Find(form, "menuStrip"));

            // File, Edit, View, Help - in that order, as drawn. The strip carries one thing that is not a menu,
            // and it is the role the window plays, worn at the right end of the band (RoleChip); it is asked for by
            // name rather than left out of the count, so an item can arrive here uninvited.
            var menus = menu.Items.OfType<ToolStripMenuItem>().ToList();

            Assert.Equal(
                new[] { "&File", "&Edit", "&View", "&Help" },
                menus.Select(i => i.Text ?? string.Empty));

            // The role word used to stand at the right end of this strip. It belongs to the title band above
            // (TitleBar), and the claim is stricter for the change: four menus, and nothing else in the
            // strip - "four of the figure's four are here" would also have been true of four menus and a
            // fifth thing.
            Assert.True(
                menu.Items.Count == 4,
                $"the strip carries {menu.Items.Count} items where the figure draws four menus");

            // And the items the scenarios need are where the figure puts them.
            Assert.Contains("&Quit", Items(menu, "fileMenu"));
            Assert.Contains("&Rename room", Items(menu, "editMenu"));
            Assert.Contains("&Clear chat pane", Items(menu, "viewMenu"));
            Assert.Contains("&About", Items(menu, "helpMenu"));
        });
    }

    [Fact]
    public void TheWindowIsThreeColumnsWithTheChattingAreaInTheMiddle()
    {
        // Rooms on the left, members on the right, and the chatting area down the middle - which is also what the
        // proposal's figure says, and what a person reads off the window: two lists with the conversation between
        // them. The columns are columns of the same window and nothing more: no pane belongs to two of them.
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));

            form.Show();
            Pump();

            var table = (TableLayoutPanel)Find(form, "tableLayout");
            var rooms = Find(form, "pnlRooms");
            var chat = Find(form, "pnlChat");
            var members = Find(form, "pnlMembers");

            Assert.Equal(0, table.GetColumn(rooms));
            Assert.Equal(1, table.GetColumn(chat));
            Assert.Equal(2, table.GetColumn(members));

            // Said as geometry as well, because a column index is what the code believes and the screen is what
            // the person sees, and it is the screen that is wrong when the two disagree.
            Assert.True(rooms.Right <= chat.Left + 1, "the rooms are not to the left of the chatting area");
            Assert.True(chat.Right <= members.Left + 1, "the chatting area is not to the left of the members");

            // Each list lives in its own column under its own header, and nothing from one column reaches into
            // another: a strip of buttons running under the rooms list is buttons that look disabled.
            Assert.Same(rooms, Find(form, "pnlRoomHeader").Parent);
            Assert.Same(rooms, Find(form, "lstRooms").Parent);
            Assert.True(Find(form, "pnlRoomHeader").Bottom <= Find(form, "lstRooms").Top + 1);

            Assert.Same(members, Find(form, "pnlMembersHeader").Parent);
            Assert.Same(members, Find(form, "lstMembers").Parent);
            Assert.True(Find(form, "pnlMembersHeader").Bottom <= Find(form, "lstMembers").Top + 1);

            Assert.True(rooms.Height >= Find(form, "lstRooms").Height);
            Assert.True(members.Height >= Find(form, "lstMembers").Height);
        });
    }

    [Fact]
    public void TheChattingAreaIsTheTranscriptOverTheInputArea()
    {
        // Three rows in the middle column: what was said, the card the next message is written on, and the line
        // underneath it saying what the keys do. The transcript takes what is left, which is the only arrangement
        // that makes sense of a window that is dragged taller.
        //
        // v1.7 drew this as two rows. The v1.8 mockup puts the tools, the words and Send inside one card with a hint
        // under it, so the column has a third row - and the row that gives room is still the transcript.
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));

            form.Show();
            Pump();

            var chat = (TableLayoutPanel)Find(form, "pnlChat");
            var transcript = Find(form, "rtbChat");
            var input = Find(form, "pnlInput");

            Assert.Equal(3, chat.RowCount);
            Assert.Equal(0, chat.GetRow(transcript));
            Assert.Equal(1, chat.GetRow(input));
            Assert.Equal(2, chat.GetRow(Find(form, "lblComposerHint")));
            Assert.True(transcript.Bottom <= input.Top + 1, "the transcript is not above the input area");

            // The transcript is the row that gives, so making the window taller has to make the transcript taller
            // rather than padding out the two rows of the input area.
            var taller = new Size(form.Width, form.Height + 120);

            var before = transcript.Height;
            form.Size = taller;
            Pump();

            Assert.True(transcript.Height > before, "a taller window did not give the extra room to the transcript");
        });
    }

    [Fact]
    public void TheInputAreaIsItsToolbarOverItsBoxAndSend()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));

            form.Show();
            Pump();

            var input = (TableLayoutPanel)Find(form, "pnlInput");
            var strip = Find(form, "pnlFormat");
            var box = Find(form, "txtMessage");
            var send = Find(form, "btnSend");

            // Two rows: the tools across the top, and underneath them the box with Send beside it. Every function
            // that puts something into a message is on the strip, and Send is not, because Send is the thing that
            // ends the message rather than one of the ways of making it up.
            Assert.Equal(2, input.RowCount);
            Assert.Equal(2, input.ColumnCount);

            Assert.Equal(0, input.GetRow(strip));
            Assert.Equal(1, input.GetRow(box));
            Assert.Equal(1, input.GetRow(send));
            Assert.Equal(0, input.GetColumn(box));
            Assert.Equal(1, input.GetColumn(send));

            Assert.True(strip.Bottom <= box.Top + 1, "the tools are not above the box");
            Assert.True(box.Right <= send.Left + 1, "the send button is not beside the box");
            Assert.True(box.Top <= send.Bottom && send.Top <= box.Bottom, "the send button is not on the box's row");

            Assert.Equal(strip, Find(form, "btnBold").Parent);
            Assert.Equal(strip, Find(form, "btnItalic").Parent);
            Assert.Equal(strip, Find(form, "btnUnderline").Parent);
            Assert.Equal(strip, Find(form, "btnSize").Parent);
            Assert.Equal(strip, Find(form, "btnColor").Parent);
            Assert.Equal(strip, Find(form, "btnEmoji").Parent);
            Assert.Equal(strip, Find(form, "btnShare").Parent);
            Assert.NotEqual(strip, send.Parent);

            // And the whole of it belongs to the middle column. This is the flaw the layout was asked to fix: the
            // tool strip used to be laid across the window, so the half of it over the rooms list was a row of
            // tools with nothing under them.
            var chat = Find(form, "pnlChat");

            // Measured on the screen rather than in each panel's own coordinates, because these are not siblings -
            // and it is the screen that shows whether a strip of tools has wandered over the rooms list.
            var onChat = chat.RectangleToScreen(chat.ClientRectangle);
            var onInput = input.RectangleToScreen(input.ClientRectangle);
            var onStrip = strip.RectangleToScreen(strip.ClientRectangle);

            Assert.True(onInput.Left >= onChat.Left - 1 && onInput.Right <= onChat.Right + 1, "the input area is not inside the chatting area");
            Assert.True(onStrip.Right <= onChat.Right + 1, "the tools reach past the chatting area");
        });
    }

    /// <summary>
    /// The three columns finish on one line.
    /// </summary>
    /// <remarks>
    /// Reported as it is seen: <b>"the bottom border of input area has too much padding or margin making it a
    /// little higher than others."</b> Three pixels, which is nothing to describe and unmistakable on a screen,
    /// because the thing it lines up is two borders that were drawn to line up. The outer table gives all three
    /// columns the same bottom; a list spends its default three pixels of cell margin and finishes there; and the
    /// input area spent six - three below the input panel and three again below the box. What a person calls the
    /// bottom border of the window is really three panes ending together, so it is measured on the screen, in
    /// pixels, and not in the margins anybody set.
    /// </remarks>
    [Fact]
    public void TheThreeColumnsEndOnTheSameLine()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));

            form.Show();
            Pump();

            var rooms = Find(form, "lstRooms");
            var members = Find(form, "lstMembers");
            var hint = Find(form, "lblComposerHint");
            var card = Find(form, "pnlInput");

            // On the screen, and not in each control's own coordinates: these are not siblings, and a bottom is
            // measured in the parent - which is how "three pixels too high" first reads as 485.
            var roomsBottom = Bottom(rooms);
            var membersBottom = Bottom(members);
            var columnBottom = Bottom(hint);

            // Bottoms rather than heights. The columns hold different things and are different widths, but their
            // last line is one line, and that is what the eye checks when it decides a window is untidy.
            //
            // In v1.8 the middle column's last row is the line that explains the keys, not the message box: the box
            // stands inside a card, and the card stops short of the bottom so the sentence under it has room. The
            // columns are still expected to finish together; what finishes is now the hint.
            Assert.True(
                roomsBottom == columnBottom,
                $"the middle column finishes {roomsBottom - columnBottom} px above the rooms list, so the columns do not end together");

            Assert.True(
                membersBottom == columnBottom,
                $"the middle column finishes {membersBottom - columnBottom} px above the members list, so the columns do not end together");

            // The card no longer reaches the bottom line, and that is the design rather than an accident: the line
            // about the keys goes under it. Said here because the box used to be the thing that was level, and a
            // reader who remembers v1.7 will look for it.
            Assert.True(
                Bottom(card) < columnBottom,
                "the card reaches the bottom of the window, so the line about the keys has nowhere to stand");

            Assert.True(
                Bottom(hint) > Bottom(card),
                "the line about the keys is not under the card it explains");

            // And the transcript still takes whatever the window has over: shortening the input area is allowed to
            // give those pixels to the conversation, not to open a gap under it.
            var transcript = Find(form, "rtbChat");

            Assert.True(transcript.Bottom <= card.Top + 1, "a gap opened between the transcript and the input area");
        });
    }

    /// <summary>A control's outer rectangle on the screen, which is the only frame these panes share.</summary>
    private static Rectangle OnScreen(Control control)
        => control.Parent!.RectangleToScreen(control.Bounds);

    /// <summary>
    /// Where a control's bottom edge is on the screen.
    /// </summary>
    /// <remarks>
    /// Its <b>outer</b> edge, which is what a person means by a bottom border, and its <see cref="Control.Bounds"/>
    /// rather than its client area: a list and a rich text box are both drawn with a two-pixel frame and a button
    /// with a one-pixel one, so measured by client area Send would sit a pixel off whatever else was lined up.
    /// The bounds are in the parent's coordinates, so the parent is what maps them on to the screen - these four
    /// panes are not siblings, and a bottom measured in the parent is how "three pixels too high" first read as 485.
    /// </remarks>
    private static int Bottom(Control control)
        => OnScreen(control).Bottom;

    /// <summary>
    /// The input area is as wide as the conversation above it.
    /// </summary>
    /// <remarks>
    /// The same report, sideways: <b>"make input editor left and right borders align with the transcript area
    /// left/right borders - currently the input area has too much padding or margin making it a little narrow than
    /// others."</b> Two margins again, one under the input panel and one inside it, so the middle column's bottom
    /// row started three pixels in from the transcript on the left and ended three pixels short on the right. A
    /// transcript with a narrower box under it reads as a text box that has been indented for no reason, and a
    /// person notices that even when they cannot say what it is - which is why this is written down as geometry
    /// rather than left to be noticed again.
    /// </remarks>
    [Fact]
    public void TheInputAreaIsAsWideAsTheTranscript()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));

            form.Show();
            Pump();

            var transcript = Find(form, "rtbChat");
            var strip = Find(form, "pnlFormat");
            var box = Find(form, "txtMessage");
            var send = Find(form, "btnSend");

            var card = Find(form, "pnlInput");

            // v1.7 asked the box and Send to be flush with the transcript, because they were the column: nothing was
            // drawn around them. v1.8 draws a card, and it is the card that lines up with the conversation - its
            // outline is the edge the eye compares. Said rather than changed quietly, because this file is the record
            // of what the window is required to look like.
            Assert.True(
                OnScreen(card).Left == OnScreen(transcript).Left,
                $"the card starts {OnScreen(card).Left - OnScreen(transcript).Left} px in from the transcript");

            Assert.True(
                OnScreen(card).Right == OnScreen(transcript).Right,
                $"the card ends {OnScreen(transcript).Right - OnScreen(card).Right} px short of the transcript's right edge");

            // Everything else is inside the card and clear of its outline.
            foreach (var inner in new[] { strip, box, send })
            {
                var place = OnScreen(inner);

                Assert.True(
                    place.Left >= OnScreen(card).Left + 4 && place.Right <= OnScreen(card).Right - 4,
                    $"{inner.Name} is not inset inside the card: {place} against {OnScreen(card)}");
            }

            // Widening the box must not shove anything out or overlap the two that share its row.
            Assert.True(OnScreen(box).Right <= OnScreen(send).Left + 1, "the wider box has moved under Send");
        });
    }

    [Fact]
    public void TheToolsDoNotFallOnOneAnotherWhenTheWindowIsAtItsNarrowest()
    {
        // A strip of tools is a row of fixed-width buttons in a space that a person can drag smaller, which is
        // the shape of window where one button ends up on top of another, or off the end. Overlapping tools are
        // worse than a clipped one: the person clicks Bold and Emoji answers.
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));

            form.Show();
            Pump();

            form.Size = new Size(form.MinimumSize.Width, form.MinimumSize.Height);
            Pump();

            var strip = Find(form, "pnlFormat");
            var onStrip = strip.RectangleToScreen(strip.ClientRectangle);

            var tools = new[] { "btnBold", "btnItalic", "btnUnderline", "btnSize", "btnColor", "btnEmoji", "btnShare" }
                .Select(name => (name, onScreen: Find(form, name).RectangleToScreen(Find(form, name).ClientRectangle)))
                .ToList();

            foreach (var (name, onScreen) in tools)
            {
                Assert.True(onScreen.Left >= onStrip.Left - 1, $"{name} has fallen off the left end of the tool strip");
                Assert.True(onScreen.Right <= onStrip.Right + 1, $"{name} has fallen off the right end of the tool strip");
            }

            for (var one = 0; one < tools.Count; one++)
            {
                for (var other = one + 1; other < tools.Count; other++)
                {
                    Assert.False(
                        tools[one].onScreen.IntersectsWith(tools[other].onScreen),
                        $"{tools[one].name} and {tools[other].name} are on top of one another");
                }
            }
        });
    }

    [Fact]
    public void TheRoomButtonsStayInTheColumnTheyBelongTo()
    {
        // The host's New and Delete live in the rooms header. When the header was a cell of a flat grid they could
        // not escape it; now they are in a panel of their own with an anchored edge, which is exactly the arrangement
        // that puts a room button over the transcript.
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));

            form.Show();
            Pump();

            var rooms = Find(form, "pnlRooms");
            var onRooms = rooms.RectangleToScreen(rooms.ClientRectangle);

            var actions = Find(form, "pnlRoomActions");
            var onActions = actions.RectangleToScreen(actions.ClientRectangle);

            Assert.True(onActions.Width > 0, "the room management buttons are not in the header at all");
            Assert.True(onActions.Left >= onRooms.Left - 1 && onActions.Right <= onRooms.Right + 1, "the room buttons are outside the rooms column");
        });
    }

    [Fact]
    public void TheInputAreaSaysWhatItIsForAndSendSaysWhatItDoes()
    {
        Sta.Run(() =>
        {
            using var form = new Lantern.UI.HostForm(new FakeChatService("Haitao"));

            Assert.Equal("Send", ((Button)Find(form, "btnSend")).Text);

            // The hand-drawn figure has the words "emoji" and "share" on these two buttons, and they still say
            // those words - to the two people who cannot read them off a picture. The faces of the buttons are a
            // smile and a sheet of paper now, so the words live in the accessible name and the hover: the same
            // sentence, told in the one way each reader is able to hear it.
            Assert.Equal("Emoji", ((Button)Find(form, "btnEmoji")).AccessibleName);
            Assert.Contains("share", ((Button)Find(form, "btnShare")).AccessibleName, StringComparison.OrdinalIgnoreCase);

            // The drawn box says "message ...", which is what a placeholder is for: the box is empty and a person
            // still knows what goes in it. A RichTextBox has no PlaceholderText, so the box draws the word itself.
            var box = (Lantern.UI.MessageInput)Find(form, "txtMessage");

            Assert.Equal("Message", Lantern.UI.MessageInput.Hint, ignoreCase: true);
            Assert.True(box.ShowsHint);
        });
    }

    [Fact]
    public void ThePanesAreNamedWhatTheProposalCallsThem()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new Lantern.UI.HostForm(service);

            // The hand-drawn figure labels these "Groups" and "Users". The app says "Rooms" and "Members",
            // because that is the vocabulary of the proposal and of the feature list (room management, room
            // member list) and of the file on disk, rooms.json - and a marker reading the paper and using the
            // program should be reading the same words. The figure is a drawing of a layout, not a second
            // naming scheme, and this is the one place where the two differ.
            Assert.Equal("Rooms", ((Label)Find(form, "lblRoomsHeader")).Text);
            Assert.Equal("Members", ((Label)Find(form, "lblMembersHeader")).Text);

            // Once a room is in view the count joins the member header, as drawn: "Users (3)".
            ((ListBox)Find(form, "lstRooms")).SelectedIndex = 0;
            Application.DoEvents();

            Assert.Matches(@"^Members \(\d\)$", ((Label)Find(form, "lblMembersHeader")).Text);
        });
    }

    [Fact]
    public void TheJoinNoticeReadsAsTheFigureWritesIt()
    {
        // "User 2 - join this chat", from the transcript in the figure. The wording lives in the domain so the
        // server's frames and the transcript cannot drift apart.
        Assert.Equal("User 2 - join this chat", Lantern.Domain.SystemMessage.JoinBody("User 2"));
        Assert.Equal("User 2 - left this chat", Lantern.Domain.SystemMessage.LeaveBody("User 2"));
    }

    private static IEnumerable<string> Items(MenuStrip menu, string menuName)
        => ((ToolStripMenuItem)menu.Items[menuName]!).DropDownItems.Cast<ToolStripItem>().Select(i => i.Text ?? string.Empty);

    /// <summary>Lets the layout actually happen, which is the only way a geometry assertion means anything.</summary>
    private static void Pump()
    {
        for (var i = 0; i < 20; i++)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
    }

    private static Control Find(Control parent, string name)
        => parent.Controls.Find(name, searchAllChildren: true).FirstOrDefault()
            ?? throw new InvalidOperationException($"no control named {name}");
}
