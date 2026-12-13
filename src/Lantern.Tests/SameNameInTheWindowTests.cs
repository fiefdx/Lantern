using System.Drawing;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Lantern.Core;
using Lantern.Domain;
using Lantern.Transport;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// Two people who chose the same nickname, seen from inside a window.
/// <para>
/// Letting them in was decided long ago (<c>docs/notes/T6.1-edge-case-pass.md</c>): a nickname is picked once, on
/// the way into the program, and there is no way to change it from inside a room, so refusing a second “Cara”
/// strands a person outside with nothing they can do. What that decision costs is legibility, and this file is about
/// paying the cost back. It asks three things of a window holding two Caras: that it says which row is yours about
/// one of them and not both, that the two of them are not drawn identically, and that what it writes beside their
/// names means the same thing as what it said in the room when the second of them arrived.
/// </para>
/// </summary>
[Collection("One window at a time")]
public class SameNameInTheWindowTests
{
    /// <summary>
    /// Two people of the host's own name, in the host's own window: one row says <c>(you)</c>, and it is the host's.
    /// </summary>
    /// <remarks>
    /// The window used to find itself in the member list by name, which is right until the room contains the name
    /// twice and then says <c>(you)</c> about both of them — two rows claiming to be the person reading the column.
    /// The same slip put a client under the word <c>Host</c> when it happened to be called what the host was called,
    /// in the one column whose job is saying who to ask when a file has stopped moving.
    /// </remarks>
    [Fact]
    public void TwoPeopleOfOneNameAreTwoRowsAndOnlyOneSaysYou()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);

            Show(form);
            Rooms(form).SelectedIndex = 0;
            Settle(form);

            // A second Haitao walks in. The room is allowed to hold them; the column is not allowed to be confused.
            service.Members.Add(new User("peer9", "Haitao"));
            Settle(form);

            var rows = Rows(form);

            var mine = rows.Where(row => row.IsSelf).ToList();

            Assert.True(
                mine.Count == 1,
                $"{mine.Count} rows of this column say they are the person using this window: " +
                $"[{string.Join(" | ", rows.Select(row => row.Label))}]");

            Assert.True(
                mine[0].ConnectionId == service.OwnConnectionId,
                $"the row marked as mine is filed under {mine[0].ConnectionId}, which is not this window's connection {service.OwnConnectionId}");

            var readings = Rows(form).Select(row => row.Label).ToList();

            Assert.True(
                readings.Count(label => label.Contains("(you)", StringComparison.Ordinal)) == 1,
                $"the column reads: [{string.Join(" | ", readings)}]");

            // And the guest is a client. Only one of them is running this chat, and it is not decided by name.
            var host = rows.First(row => row.IsSelf);
            var guest = rows.First(row => row.ConnectionId == "peer9");

            Assert.True(
                IndexOf(form, host) < IndexOf(form, guest),
                "the namesake of the host was listed above the word Clients, which is the column saying two people run this chat");
        });
    }

    /// <summary>
    /// Two people of one name are written the same way in the column - their own name, and nothing else - and are
    /// told apart by the mark each of them wears.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Digits after a name were tried, and they are the wrong shape of answer here: the column is a list of people,
    /// read by glancing at names, and a name written one way in the column and another way in the transcript is a
    /// name nobody can quote back to you. The disc is already the part of a row the eye comes to first, so it is the
    /// disc that carries the distinction - which is only allowed by <see cref="PersonColours"/> having settled the
    /// room's namesakes far apart from each other in the first place.
    /// </para>
    /// <para>
    /// The digits stay where the colour cannot follow: opening a transcript entry, where a mark scrolls past out of
    /// sight above, and in the room's notice, which is how a person learns what the digits mean.
    /// </para>
    /// </remarks>
    [Fact]
    public void TwoPeopleOfOneNameAreWrittenAlikeAndToldApartByTheirMarks()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);

            Show(form);
            Rooms(form).SelectedIndex = 0;
            Settle(form);

            service.Members.Add(new User("peer9", "Haitao"));
            Settle(form);

            var readings = Rows(form).Select(row => row.Label).ToList();

            Assert.True(
                string.Join(" | ", readings) == "Host | Haitao (you) | Clients | User 2 | User 3 | Haitao",
                $"the column reads: [{string.Join(" | ", readings)}]");

            Assert.True(
                readings.All(label => !HexRun.IsMatch(label)),
                $"the column is wearing digits again: [{string.Join(" | ", readings)}]");

            var namesakes = Rows(form).Where(row => row.Nickname == "Haitao").ToList();

            Assert.True(namesakes.Count == 2, $"the column holds {namesakes.Count} rows for the two Haitaos");

            // Nothing is painted after the guest's name, which is the half that says the digits are gone from the
            // screen rather than merely gone from the row's text.
            using var shot = Painting.Painted(MembersList(form));
            var list = MembersList(form);

            var guest = namesakes.First(row => !row.IsSelf);

            Assert.True(
                QuietInk(shot, list, guest) == 0,
                $"{guest.Label} is being shown {QuietInk(shot, list, guest)} dots of the ink a tag used to be written in");

            // ...and what does tell them apart is there in the paint: the two discs are two colours.
            var worn = namesakes.Select(row => DiscOf(shot, list, row)).ToList();

            Assert.True(
                Painting.Distance(worn[0], worn[1]) > 40,
                $"the two Haitaos wear {Painting.Html(worn[0])} and {Painting.Html(worn[1])}, and with nothing after " +
                "their names that is the column showing two people as one");
        });
    }

    /// <summary>
    /// The line you sent opens with the mark you are wearing in the column - the first time it is drawn, and again
    /// after you go away and come back.
    /// </summary>
    /// <remarks>
    /// <para>
    /// It did not. A window writes its own line into its own transcript itself, from the message it built before
    /// it was sent, and that message carried no sender id: every line any window sent arrived dressed as a stranger.
    /// With a namesake in the room there is not even a name left to guess from, which is why there is a second
    /// Haitao in this room before anything is typed.
    /// </para>
    /// <para>
    /// The second half is a different copy of the same line. What is drawn when you come back to a room is replayed
    /// from what the <em>service</em> stored, and the service was handed an unattributed message too - so a fix at
    /// the window alone gets the first drawing right and the second one wrong, and only the second one survives to
    /// be read next week.
    /// </para>
    /// </remarks>
    [Fact]
    public void ALineYouSentOpensWithYourOwnMark()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);

            Show(form);
            Rooms(form).SelectedIndex = 0;
            Settle(form);

            service.Members.Add(new User("peer9", "Haitao"));
            Settle(form);

            // Typed and sent the way a person does it, because a window writes its own line into its own
            // transcript itself - the service is not the thing that decides what this screen shows.
            Type(form, "said by me");
            Send(form);
            Settle(form);

            var chat = Chat(form);

            Assert.True(
                chat.Text.Contains("said by me", StringComparison.Ordinal),
                "the line this window sent never reached its own transcript");

            var colours = MarkColours(chat);

            Assert.True(colours.Count > 0, "this window's own line arrived without a mark");

            var mine = Rows(form).First(row => row.IsSelf);
            var own = Worn(form, mine);

            Assert.True(
                Painting.Distance(colours[^1], own) < 24,
                $"this window's own line opens with {Painting.Html(colours[^1])} while its own row in the column " +
                $"wears {Painting.Html(own)}");

            // Away and back, which redraws the whole transcript out of what the service kept.
            Rooms(form).SelectedIndex = 1;
            Settle(form);
            Rooms(form).SelectedIndex = 0;
            Settle(form);

            var replayed = MarkColours(Chat(form));

            Assert.True(
                replayed.Count > 0 && Painting.Distance(replayed[^1], Worn(form, Rows(form).First(row => row.IsSelf))) < 24,
                $"the same line, drawn again after coming back to the room, opens with " +
                $"{(replayed.Count > 0 ? Painting.Html(replayed[^1]) : "nothing")} while this window's row wears " +
                $"{Painting.Html(Worn(form, Rows(form).First(row => row.IsSelf)))} - the copy that was kept is not " +
                "the copy that was shown, and next week's transcript is made out of the kept one");
        });
    }

    /// <summary>
    /// A line from a build that gave no sender id still wears its author's colour, matched on the name it does say -
    /// when exactly one person in the room answers to it.
    /// </summary>
    [Fact]
    public void ALineThatGaveNoIdWearsTheColourOfTheOnePersonItsNameMatches()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);

            Show(form);
            Rooms(form).SelectedIndex = 0;
            Settle(form);

            // No SenderId, which is what every build sent until now, and what yesterday's transcripts hold.
            service.SimulateIncoming(new TextMessage("User 2", "Room 1", "nobody said who sent this"));
            Settle(form);

            var colours = MarkColours(Chat(form));

            Assert.True(colours.Count > 0, "a line with no sender id arrived without a mark at all");

            var author = Rows(form).First(row => row.Nickname == "User 2");

            using var shot = Painting.Painted(MembersList(form));

            Assert.True(
                Painting.Distance(colours[^1], DiscOf(shot, MembersList(form), author)) < 24,
                $"User 2's line opens with {Painting.Html(colours[^1])} while User 2's row wears " +
                $"{Painting.Html(DiscOf(shot, MembersList(form), author))} - the same person, dressed twice");
        });
    }

    /// <summary>
    /// And when two people do answer to the name, an unattributed line is not quietly made one of them: it takes a
    /// colour of its own, because wearing a person's colour is a claim about who spoke.
    /// </summary>
    [Fact]
    public void ALineThatCouldBeEitherOfTwoIsNotMadeEitherOfThem()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);

            Show(form);
            Rooms(form).SelectedIndex = 0;
            Settle(form);

            service.Members.Add(new User("peer9", "Haitao"));
            Settle(form);

            service.SimulateIncoming(new TextMessage("Haitao", "Room 1", "one of us, unidentified"));
            Settle(form);

            var colours = MarkColours(Chat(form));

            Assert.True(colours.Count > 0, "an unattributed line arrived without a mark");

            using var shot = Painting.Painted(MembersList(form));
            var list = MembersList(form);

            var both = Rows(form).Where(row => row.Nickname == "Haitao").Select(row => DiscOf(shot, list, row)).ToList();

            Assert.True(
                both.Count == 2,
                "the column lost one of its two Haitaos");

            Assert.True(
                Painting.Distance(colours[^1], both[0]) > 40 && Painting.Distance(colours[^1], both[1]) > 40,
                $"an unidentified line from a name the room holds twice opens with {Painting.Html(colours[^1])}, " +
                $"which is {Painting.Html(both[0])} or {Painting.Html(both[1])} - the line claiming to be one of " +
                "two people it cannot be told between");
        });
    }

    /// <summary>
    /// A room where every name is different gets no tags at all: the distinction is made when there is one to make,
    /// and not otherwise.
    /// </summary>
    [Fact]
    public void ARoomWhereEverybodyHasADifferentNameSaysNothingExtra()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);

            Show(form);
            Rooms(form).SelectedIndex = 0;
            Settle(form);

            var readings = Rows(form).Select(row => row.Label).ToList();

            Assert.True(
                string.Join(" | ", readings) == "Host | Haitao (you) | Clients | User 2 | User 3",
                $"the column reads: [{string.Join(" | ", readings)}] - a room of different names should be saying nothing extra");
        });
    }

    /// <summary>
    /// Two namesakes do not wear the same mark: the disc is the only difference between their two rows apart from
    /// the four digits, and a disc that matches is a row that matches.
    /// </summary>
    [Fact]
    public void TwoPeopleOfOneNameDoNotWearTheSameDisc()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Cara");
            using var form = new HostForm(service);

            Show(form);
            Rooms(form).SelectedIndex = 0;
            Settle(form);

            service.Members.Add(new User("peer9", "Cara"));
            Settle(form);

            var list = MembersList(form);
            var namesakes = Rows(form).Where(row => row.Nickname == "Cara").ToList();

            Assert.True(namesakes.Count == 2, "the window lost one of its two Caras");

            using var shot = Painting.Painted(list);

            var first = DiscOf(shot, list, namesakes[0]);
            var second = DiscOf(shot, list, namesakes[1]);

            Assert.True(
                Painting.Distance(first, second) > 40,
                $"the two Caras are wearing {Painting.Html(first)} and {Painting.Html(second)} - the marks are near enough identical that the rows look like the same person twice");
        });
    }

    /// <summary>
    /// Two entries in the transcript from two people of one name: each says which one spoke, in the same digits the
    /// column uses for them, and the two entries do not open with the same mark.
    /// </summary>
    [Fact]
    public void EachNamesakeEntrySaysWhichOneSpoke()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);

            Show(form);
            Rooms(form).SelectedIndex = 0;
            Settle(form);

            service.Members.Add(new User("peer9", "Cara"));
            service.Members.Add(new User("peer10", "Cara"));
            Settle(form);

            var tags = PersonTag.SharedBy(service.Members);

            Assert.True(
                tags.Count == 2 && tags["peer9"] != tags["peer10"],
                $"the room's two Caras were tagged [{string.Join(", ", tags.Select(pair => $"{pair.Key}:{pair.Value}"))}]");

            // Each line arrives saying who sent it, the way a frame from a host that knows does.
            service.SimulateIncoming(new TextMessage("Cara", "Room 1", "this one") { SenderId = "peer9" });
            service.SimulateIncoming(new TextMessage("Cara", "Room 1", "and this one") { SenderId = "peer10" });
            Settle(form);

            var chat = Chat(form);
            var words = chat.Text;

            Assert.True(
                words.Contains($"Cara {tags["peer9"]}", StringComparison.Ordinal),
                $"the first Cara's entry does not say which Cara it was; the transcript reads: {Collapse(words)}");

            Assert.True(
                words.Contains($"Cara {tags["peer10"]}", StringComparison.Ordinal),
                $"the second Cara's entry does not say which Cara it was; the transcript reads: {Collapse(words)}");

            // And their marks are two colours, because the digit is a small thing to be reading for and the disc is
            // the part of an entry the eye comes to first. The last two marks in the transcript are these two
            // entries; whatever the sample room was seeded with was written above them.
            var colours = MarkColours(chat);

            Assert.True(
                colours.Count >= 2,
                $"two entries arrived and the transcript holds {colours.Count} marks to read them apart by");

            Assert.True(
                Painting.Distance(colours[^2], colours[^1]) > 40,
                $"the two Caras' entries open with {Painting.Html(colours[^2])} and {Painting.Html(colours[^1])}: " +
                "the four digits are a small thing to be reading for, and the disc is what the eye comes to first");

            // And it is the same colour the same person is wearing in the column at the side, which is the whole
            // reason the room's marks are settled once for the room rather than folded per line: an entry that
            // dressed its author differently from the row listing them is a third person nobody introduced.
            var worn = new Dictionary<string, Color>(StringComparer.Ordinal);

            using (var shot = Painting.Painted(MembersList(form)))
            {
                foreach (var row in Rows(form).Where(row => row.ConnectionId is not null))
                {
                    worn[row.ConnectionId!] = DiscOf(shot, MembersList(form), row);
                }
            }

            foreach (var (id, mark) in new[] { ("peer9", colours[^2]), ("peer10", colours[^1]) })
            {
                Assert.True(
                    Painting.Distance(worn[id], mark) < 24,
                    $"{id} wears {Painting.Html(worn[id])} in the people column and opens their entry with " +
                    $"{Painting.Html(mark)} - the same person, dressed twice");
            }
        });
    }

    /// <summary>
    /// A line from somebody who is not in the room at all — read out of a transcript from yesterday, or sent by a
    /// build that gave no id — still arrives as a line, and is still dressed.
    /// </summary>
    [Fact]
    public void ALineThatSaysNobodyInParticularIsStillALine()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);

            Show(form);
            Rooms(form).SelectedIndex = 0;
            Settle(form);

            service.SimulateIncoming(new TextMessage("Otto", "Room 1", "no id with this one"));
            Settle(form);

            var chat = Chat(form);

            Assert.True(
                chat.Text.Contains("Otto", StringComparison.Ordinal),
                $"a line carrying no sender id did not reach the transcript: {Collapse(chat.Text)}");

            Assert.True(
                MarkColours(chat).Count > 0,
                "a line carrying no sender id arrived without its mark, which is a line arriving undressed");
        });
    }

    /// <summary>
    /// The service these windows are driven by knows which of two people of one name it is itself.
    /// </summary>
    /// <remarks>
    /// <see cref="FakeChatService"/> stood in for the chat engine in every test above, and it used to pick its own
    /// row out of a room by name - which is the same fault one layer down, and the more damaging one, because a
    /// double that cannot tell who it is teaches every window test built on top of it to agree with the confusion.
    /// Concretely: join a room that already holds somebody of your own name, and the service hands <c>Me(room)</c>
    /// back as <em>them</em>, declines to add anybody, and reports the room as holding a person who never joined.
    /// </remarks>
    [Fact]
    public async Task TheServiceDrivingTheWindowsKnowsWhichOfTwoNamesakesItIs()
    {
        var service = new FakeChatService("Cara");
        var waiting = service.Rooms[1];

        // Somebody already in the room this side is about to walk into, answering to the same name.
        Assert.True(waiting.AddMember(new User("peer9", "Cara")));

        await service.JoinRoomAsync(waiting.Id);

        Assert.True(
            waiting.Members.Any(member => member.ConnectionId == service.OwnConnectionId),
            "this side joined a room holding somebody of its own name and its own row is not among that room's " +
            "members - the service took whoever answered to the name to be itself");

        Assert.True(
            waiting.Members.Any(member => member.ConnectionId == "peer9"),
            "the Cara who was already in the room was the one moved out of it");

        // And going away takes this side and only this side.
        await service.JoinRoomAsync(null);

        Assert.True(
            !waiting.Members.Any(member => member.ConnectionId == service.OwnConnectionId),
            "this side left the room and its own row is still in it");

        Assert.True(
            waiting.Members.Any(member => member.ConnectionId == "peer9"),
            "leaving removed the other Cara, who never went anywhere");
    }

    /// <summary>
    /// The same two people, in a window that is <em>not</em> the host's - which is the half where the window cannot
    /// know anything directly and has to be told.
    /// </summary>
    /// <remarks>
    /// A host window knows its own connection without asking anybody, so a test that only ever drives a
    /// <see cref="HostForm"/> proves the easy half. Here the id arrives over a socket, in the greeting, from a
    /// program that decided it a moment ago - and if it does not arrive, the window falls back to the name and says
    /// <c>(you)</c> about two rows again, politely and wrongly.
    /// </remarks>
    [Fact]
    public async Task TwoNamesakesInAWindowOnTheEndOfSomebodyElsesRadio() => await Sta.RunAsync(async () =>
    {
        await using var server = new ChatServer(new BtLoopbackServer("Test Host"), "Test Host");
        await server.StartAsync();

        var hosty = new LocalParticipant("Hosty");
        Assert.True(server.Register(hosty));
        server.JoinByName(hosty, "Room 1");

        // The other Cara is already in there, on a connection of her own.
        await using var other = new ChatClient("Cara");
        await other.ConnectAsync(server.Endpoint);
        await other.JoinByNameWhenShownAsync("Room 1");

        await using var me = new ChatClient("Cara");

        // Connected before the window is built, so that the window opens onto a room list rather than onto the
        // wait for one.
        await me.ConnectAsync(server.Endpoint);

        await Watch.UntilAsync(() => me.Rooms.Count > 0, "the rooms to be listed to this side");

        using var form = new ClientForm(me);

        Show(form);

        var rooms = Rooms(form);

        await Watch.UntilAsync(() => rooms.Items.Count > 0, "the room list to reach the window");

        // Joining through the window, because that is where a person does it, and because the window is then the
        // thing that has to go and find out what the host calls this connection.
        rooms.SelectedIndex = RoomAt(form, "Room 1");

        await Watch.UntilAsync(
            () => Rows(form).Count(row => row.Nickname == "Cara") == 2,
            "both Caras in the people column of a client window");

        var rows = Rows(form);
        var mine = rows.Where(row => row.IsSelf).ToList();

        Assert.True(
            mine.Count == 1,
            $"{mine.Count} rows of a client's column say they are the person reading it: [{string.Join(" | ", rows.Select(row => row.Label))}]");

        Assert.True(
            mine[0].ConnectionId == me.OwnConnectionId,
            $"the row this window calls its own is filed under {mine[0].ConnectionId}, and the host told this side " +
            $"it is {me.OwnConnectionId} - so the greeting said nothing and the window has fallen back to matching names");

        Assert.True(
            rows.Any(row => row.Nickname == "Cara" && row.IsSelf) && rows.Count(row => row.Nickname == "Cara") == 2,
            $"the column reads: [{string.Join(" | ", rows.Select(row => row.Label))}]");

        Assert.True(
            rows.All(row => !HexRun.IsMatch(row.Label)),
            $"a client's column is wearing digits: [{string.Join(" | ", rows.Select(row => row.Label))}]");

        // And the line this window sends opens with the mark this window is wearing - which is the case that has to
        // be checked on a client rather than on a host, because a client is the side that had nothing to put on its
        // own outgoing lines: the host stamps its own view of the sender on the copy it relays, and never sends a
        // window's own copy back to it.
        Type(form, "mine, from a client");
        Send(form);

        await Watch.UntilAsync(
            () => Chat(form).Text.Contains("mine, from a client", StringComparison.Ordinal),
            "this window's own line in its own transcript");

        var colours = MarkColours(Chat(form));

        Assert.True(colours.Count > 0, "the client's own line arrived without a mark");

        using var shot = Painting.Painted(MembersList(form));

        Assert.True(
            Painting.Distance(colours[^1], DiscOf(shot, MembersList(form), mine[0])) < 24,
            $"a client's own line opens with {Painting.Html(colours[^1])} while its own row wears " +
            $"{Painting.Html(DiscOf(shot, MembersList(form), mine[0]))}");
    });

    // ------------------------------------------------------------------ helpers

    /// <summary>Words in the message box, as a person would type them.</summary>
    private static void Type(Form form, string words)
    {
        var box = Painting.Require(form, "txtMessage");

        box.Text = words;
        Pump(4);
    }

    /// <summary>The Enter key's other route: the Send button, clicked.</summary>
    private static void Send(Form form)
    {
        ((Button)Painting.Require(form, "btnSend")).PerformClick();
        Pump(10);
    }

    private static int RoomAt(Form form, string name)
    {
        var rooms = Rooms(form);

        var at = Enumerable.Range(0, rooms.Items.Count).FirstOrDefault(i => rooms.Items[i]?.ToString() == name, -1);

        Assert.True(at >= 0, $"the window's room list holds no {name}: [{string.Join(" | ", rooms.Items.Cast<object>())}]");

        return at;
    }

    private static List<MemberGroups.Row> Rows(Form form)
        => MembersList(form).Items.Cast<object>().OfType<MemberGroups.Row>().ToList();

    private static ListBox MembersList(Form form) => (ListBox)Painting.Require(form, "lstMembers");

    private static RichTextBox Chat(Form form) => (RichTextBox)Painting.Require(form, "rtbChat");

    private static ListBox Rooms(Form form) => (ListBox)Painting.Require(form, "lstRooms");

    private static int IndexOf(Form form, MemberGroups.Row row)
        => MembersList(form).Items.IndexOf(row);

    /// <summary>
    /// How much of the quiet ink a tag is written in is painted in a row. Tight tolerance on purpose: the grey an
    /// antialiased name edge makes is not a tag, and a wider band would count it as one.
    /// </summary>
    private static int QuietInk(Bitmap shot, ListBox list, MemberGroups.Row row)
    {
        var index = list.Items.IndexOf(row);

        Assert.True(index >= 0, $"the row for {row.Label} is no longer in the column");

        var area = new Rectangle(40, index * list.ItemHeight, list.Width - 40, list.ItemHeight);
        var found = 0;

        for (var y = area.Top; y < Math.Min(area.Bottom, shot.Height); y++)
        {
            for (var x = area.Left; x < Math.Min(area.Right, shot.Width); x++)
            {
                var pixel = shot.GetPixel(x, y);

                if (Math.Abs(pixel.R - Palette.Quiet.R) <= 6
                    && Math.Abs(pixel.G - Palette.Quiet.G) <= 6
                    && Math.Abs(pixel.B - Palette.Quiet.B) <= 6)
                {
                    found++;
                }
            }
        }

        return found;
    }

    /// <summary>
    /// The colour of each sender's mark, in the order the entries were written, read out of the pictures the
    /// control is holding.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A mark is a picture like a face or a thumbnail is, and the control does not remember what colour it was - so
    /// the bytes have to be lifted out of the rich text and looked at. The control rewrites a picture it is asked
    /// for RTF of: the group comes back with a <c>\*\picprop</c> inside it and the PNG written as plain hex after
    /// the size words, wrapped over lines, which is what the shape below is matched to.
    /// </para>
    /// <para>
    /// The marks are told from the other pictures by their own pixels - <see cref="TranscriptPictures.IsMark"/> -
    /// which works because a mark is 22 dots whatever screen it is drawn on, and neither a face nor a card is.
    /// </para>
    /// </remarks>
    private static List<Color> MarkColours(RichTextBox chat)
    {
        var rtf = chat.Rtf ?? string.Empty;
        var colours = new List<Color>();

        // The control writes each picture's bytes as hex straight after the box it is drawn in, wrapped over
        // lines. The box is what tells a mark from a face or a card, so this walks the boxes and reads what follows
        // each one, stopping at the first character that cannot belong to the blob.
        foreach (Match box in Regex.Matches(rtf, @"pichgoal(?<twips>\d+)").Cast<Match>().Where(box => box.Groups["twips"].Value == MarkBox))
        {
            var digits = new StringBuilder();

            for (var at = box.Index + box.Length; at < rtf.Length; at++)
            {
                var character = rtf[at];

                if (Uri.IsHexDigit(character))
                {
                    digits.Append(character);
                }
                else if (!char.IsWhiteSpace(character))
                {
                    break;
                }
            }

            if (digits.Length < 200 || digits.Length % 2 != 0)
            {
                continue;
            }

            try
            {
                using var image = Image.FromStream(new MemoryStream(Convert.FromHexString(digits.ToString())));

                if (!TranscriptPictures.IsMark(image))
                {
                    continue;
                }

                using var bitmap = new Bitmap(image);

                // Near the left edge of the disc, where the initial cannot be.
                colours.Add(bitmap.GetPixel(3, bitmap.Height / 2));
            }
            catch (ArgumentException)
            {
                // A picture the control wrote that GDI+ will not read back. There is nothing to say about its
                // colour, and a test that threw here would be about the decoder rather than about the mark.
            }
        }

        return colours;
    }

    /// <summary>A run of four hex digits, which is what a namesake's tag looks like and what must not be in a name.</summary>
    private static readonly Regex HexRun = new(@"[0-9a-fA-F]{4}", RegexOptions.Compiled);

    /// <summary>What a row's disc is painted in, from a fresh shot of the column.</summary>
    private static Color Worn(Form form, MemberGroups.Row row)
    {
        using var shot = Painting.Painted(MembersList(form));

        return DiscOf(shot, MembersList(form), row);
    }

    /// <summary>The mark's box, in the unit the control lays pictures out in: 22 dots at 96 to the inch.</summary>
    private static string MarkBox { get; } = (PersonMark.Size * 15).ToString(CultureInfo.InvariantCulture);

    /// <summary>The colour of a row's disc, sampled at its left edge where no letter can be.</summary>
    private static Color DiscOf(Bitmap shot, ListBox list, MemberGroups.Row row)
    {
        var index = list.Items.IndexOf(row);

        Assert.True(index >= 0, $"the row for {row.Label} is no longer in the column");

        var top = index * list.ItemHeight;

        return shot.GetPixel(8 + 3, top + (list.ItemHeight / 2));
    }

    private static string Collapse(string text)
        => text.ReplaceLineEndings(" / ").Trim();

    private static void Show(Form form)
    {
        form.TopMost = true;
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(60, 40);
        form.Show();
        form.BringToFront();
        form.Activate();

        Pump(12);
    }

    private static void Settle(Form form) => Pump(12);

    private static void Pump(int beats)
    {
        for (var i = 0; i < beats; i++)
        {
            Application.DoEvents();
            Thread.Sleep(15);
        }
    }
}
