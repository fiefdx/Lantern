using Lantern.Core;
using Lantern.Domain;
using Lantern.Transport;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// Two people of one name, told apart on the link itself.
/// <para>
/// The room has always known the difference — every member carries the identity of their connection, and the
/// session tables have never once confused two people — and has never once <em>said</em> it about anything anybody
/// said. A chat line arrived with a nickname on it, which is a fine way to identify a speaker until the room holds
/// two of them, at which point the transcript has two lines from one name and no way of saying which of the two
/// people spoke.
/// </para>
/// <para>
/// So a content frame now carries the sender's connection id beside the nickname, and a greeting carries the id of
/// the connection it is answering. Both are optional fields, which is the only way this project adds anything to the
/// wire: an older build ignores what it does not know and still gets the whole line, exactly as it did with the
/// formatting that arrived in v1.7.
/// </para>
/// </summary>
public sealed class NamesakesOnTheWireTests
{
    /// <summary>
    /// A line says who said it, by the identity of the connection they said it on, and keeps saying it all the way
    /// through becoming a message again.
    /// </summary>
    [Theory]
    [InlineData("peer-1")]
    [InlineData("host-local")]
    [InlineData("6f9c1e0b4a7d4e8fa1c25d0e7b3a9c44")]
    public void AFrameSaysWhoSaidIt(string senderId)
    {
        var room = new Room("Study");

        var text = Frame.Text(Guid.NewGuid(), room, "Cara", "one of us said this", DateTime.Now, senderId: senderId);

        Assert.Equal(senderId, text.Header.SenderId);

        var frame = new Frame(FrameHeader.FromJson(text.JsonHeader));
        var message = frame.ToMessage();

        Assert.Equal(senderId, message!.SenderId);
        Assert.Equal("Cara", message.SenderNickname);
        Assert.Equal("one of us said this", ((TextMessage)message).Body);
    }

    /// <summary>A picture and a file announcement carry it too: the same two people, the same problem.</summary>
    [Fact]
    public void APictureAndAFileSayWhoSentThem()
    {
        var room = new Room("Study");
        var id = Guid.NewGuid();

        var picture = Frame.Picture(id, room, "Cara", "photo.jpg", [1, 2, 3], DateTime.Now, senderId: "peer-2");

        Assert.Equal("peer-2", picture.ToMessage()!.SenderId);

        var file = Frame.FileMeta(Guid.NewGuid(), Guid.NewGuid(), room.Id, room.Name, "Cara", "notes.txt", 4096, senderId: "peer-2");

        Assert.Equal("peer-2", file.ToMessage()!.SenderId);
    }

    /// <summary>
    /// A frame that says nothing about who sent it — which is every frame any build sent until now — is still a
    /// whole line, and the window reading it has nothing to complain about.
    /// </summary>
    [Fact]
    public void AFrameThatSaysNothingAboutWhoSaidItIsStillAWholeLine()
    {
        var read = FrameHeader.FromJson("""{"t":"TEXT","id":"e2f0a2a4-6a53-4d9c-9d4c-9d1b2a7c3f11","room":"Study","nick":"Cara","text":"from an older build"}""");

        Assert.Null(read.SenderId);
        Assert.Equal("Cara", read.Nickname);
        Assert.Equal("from an older build", read.Text);

        var message = new Frame(read).ToMessage();

        Assert.True(
            message is TextMessage { Body: "from an older build" },
            "a line from before sender ids existed did not arrive as a line");

        Assert.Null(message!.SenderId);
    }

    /// <summary>
    /// A window is told, on the way in, what its own connection is called — the one thing it cannot work out for
    /// itself, and the thing it needs in order to know which row of the people column is its own.
    /// </summary>
    [Fact]
    public async Task TheGreetingSaysWhatThisConnectionIsCalled()
    {
        await using var server = await StartAsync();
        await HostJoinsAsync(server);

        await using var client = new ChatClient("Amira");

        Assert.Null(client.OwnConnectionId);

        await client.ConnectAsync(server.Endpoint);

        var own = client.OwnConnectionId;

        Assert.True(
            !string.IsNullOrWhiteSpace(own),
            "the greeting came back without telling this side what its connection is called");

        // And it is said in the same words the member list uses, or it is a fact about nothing: the window is being
        // handed an id it will never see again, and it still cannot pick its own row out of the column.
        await client.JoinByNameWhenShownAsync("Room 1");
        await Watch.UntilAsync(() => client.Members.Count == 2, "the member list with this client in it");

        var me = client.Members.SingleOrDefault(member => member.Nickname == "Amira");

        Assert.True(
            me is not null && me.ConnectionId == own,
            $"this side was told it is {own}, and the room lists Amira as {me?.ConnectionId ?? "nobody"}");
    }

    /// <summary>
    /// The host decides who spoke from the connection the words arrived on, and ignores what the frame says about
    /// itself. A field a sender fills in about itself is a claim, and a room cannot be built on claims about who
    /// said what — which is why the nickname has always been read the same way (T2.4).
    /// </summary>
    [Fact]
    public async Task TheHostSaysWhoSpokeAndNotWhatTheFrameClaimed()
    {
        await using var server = await StartAsync();
        await HostJoinsAsync(server);

        await using var cara = new ChatClient("Cara");
        await using var dov = new ChatClient("Dov");
        await JoinAllAsync(server, [cara, dov]);

        var heard = WatchMessages(dov);

        // A line that arrives claiming to have come from somebody else entirely.
        await cara.SendAsync(new TextMessage("Cara", "Room 1", "claimed otherwise") { SenderId = "somebody-else" });

        var arrived = (TextMessage)await heard.ItemAsync(m => m is TextMessage, "the line at Dov");

        Assert.True(
            arrived.SenderId is not null && arrived.SenderId != "somebody-else",
            $"the room was told this came from {arrived.SenderId}, because the frame said so");

        var asTheRoomKnowsHer = server.RoomNamed("Room 1")!.Members.Single(member => member.Nickname == "Cara");

        Assert.Equal(asTheRoomKnowsHer.ConnectionId, arrived.SenderId);
    }

    /// <summary>
    /// Two people called Cara, both talking: each line arrives saying which of the two it came from. This is the
    /// whole reason for the field.
    /// </summary>
    [Fact]
    public async Task EachOfTwoNamesakesSaysWhichOneSpoke()
    {
        await using var server = await StartAsync();
        await HostJoinsAsync(server);

        await using var first = new ChatClient("Cara");
        await using var second = new ChatClient("Cara");
        await using var dov = new ChatClient("Dov");
        await JoinAllAsync(server, [first, second, dov]);

        Assert.True(
            first.OwnConnectionId != second.OwnConnectionId,
            $"both Caras were told they are {first.OwnConnectionId}: the greeting is the one place a window learns " +
            "what its own connection is called, and if it says the same thing twice then nothing in either window can tell them apart");

        // Dov, who is neither of them, hears both lines. A client keeps what it sent itself and is not sent it
        // back, so the only witness to two messages from one name is somebody else in the room.
        var heard = WatchMessages(dov);

        await first.SendAsync(new TextMessage("Cara", "Room 1", "this one"));
        await second.SendAsync(new TextMessage("Cara", "Room 1", "and this one"));

        var both = new List<TextMessage>();

        await Watch.UntilAsync(
            () =>
            {
                both.Clear();
                both.AddRange(heard.Items.OfType<TextMessage>().Where(message => message.SenderNickname == "Cara"));
                return both.Count == 2;
            },
            "both Caras' lines at Dov");

        Assert.True(
            both[0].SenderId != both[1].SenderId,
            $"both Caras' lines arrived attributed to {both[0].SenderId}: the room cannot tell them apart");

        // And the ids said are the ids the room lists them under - not two invented ones, which would be a
        // distinction that matches nothing, and in particular not the ids of the two windows themselves.
        var asTheRoomKnowsThem = server.RoomNamed("Room 1")!.Members
            .Where(member => member.Nickname == "Cara")
            .Select(member => member.ConnectionId)
            .ToList();

        Assert.Equal(
            asTheRoomKnowsThem.OrderBy(id => id, StringComparer.Ordinal),
            both.Select(message => message.SenderId!).OrderBy(id => id, StringComparer.Ordinal));

        Assert.Equal(first.OwnConnectionId, both.First(message => message.Body == "this one").SenderId);
        Assert.Equal(second.OwnConnectionId, both.First(message => message.Body == "and this one").SenderId);
    }

    /// <summary>
    /// What the room is told when a namesake arrives is the same distinction the windows will draw, in the same
    /// digits — because both come from the one place that works them out, and a notice describing the two people
    /// differently from the column underneath it is a second problem rather than an answer to the first.
    /// </summary>
    [Fact]
    public async Task TheRoomIsToldWhichIsWhichInTheWordsTheWindowsUse()
    {
        await using var server = await StartAsync();
        await HostJoinsAsync(server);

        await using var first = new ChatClient("Cara");
        await JoinAllAsync(server, [first]);

        var heard = WatchMessages(first);

        await using var second = new ChatClient("Cara");
        await JoinAllAsync(server, [second]);

        var notice = (SystemMessage)await heard.ItemAsync(
            message => message is SystemMessage s && s.Body.Contains("called cara", StringComparison.OrdinalIgnoreCase),
            "the room to hear about the second Cara");

        var members = server.RoomNamed("Room 1")!.Members;
        var tags = PersonTag.SharedBy(members.Where(member => member.Nickname == "Cara"));

        Assert.True(tags.Count == 2, $"the two Caras were tagged [{string.Join(", ", tags.Select(pair => pair.Value))}]");

        foreach (var tag in tags.Values)
        {
            Assert.True(
                notice.Body.Contains(tag, StringComparison.Ordinal),
                $"the room was told '{notice.Body}', which does not mention {tag} - the tag the people column will be showing");
        }
    }

    // ---------------------------------------------------------------- colour, said rather than guessed

    /// <summary>
    /// A line carries what its author wears, beside who said it, and keeps it all the way through becoming a
    /// message again - which is how an entry gets painted the colour of its author's row in a window where that
    /// person has no row, and in one that was opened after they spoke.
    /// </summary>
    [Theory]
    [InlineData(0.0)]
    [InlineData(137.5)]
    [InlineData(359.9)]
    public void AFrameSaysWhatItsAuthorWears(double hue)
    {
        var room = new Room("Study");

        var text = Frame.Text(Guid.NewGuid(), room, "Cara", "wearing something", DateTime.Now, senderId: "peer-1", senderHue: hue);

        Assert.Equal(hue, text.Header.SenderHue);

        var message = new Frame(FrameHeader.FromJson(text.JsonHeader)).ToMessage();

        Assert.Equal(hue, message!.SenderHue);
    }

    /// <summary>A picture and a file announcement carry the colour too - the same two people, the same disc.</summary>
    [Fact]
    public void APictureAndAFileSayWhatTheirAuthorWears()
    {
        var room = new Room("Study");

        var picture = Frame.Picture(Guid.NewGuid(), room, "Cara", "photo.jpg", [1, 2, 3], DateTime.Now, "peer-2", 210);
        var file = Frame.FileMeta(Guid.NewGuid(), Guid.NewGuid(), room.Id, room.Name, "Cara", "notes.txt", 4096, "peer-2", 210);

        Assert.Multiple(() =>
        {
            Assert.Equal(210, picture.ToMessage()!.SenderHue);
            Assert.Equal(210, file.ToMessage()!.SenderHue);
        });
    }

    /// <summary>
    /// The people column is told the same thing at the same time it is told who is in the room. A list that
    /// arrived with names and colours in two goes would have the column drawn in two colours until the second
    /// one came in - which is the same bug wearing a different hat.
    /// </summary>
    [Fact]
    public void AMemberListSaysWhatEachPersonWears()
    {
        var room = new Room("Study");
        room.AddMember(new User("peer-1", "Cara"));
        room.AddMember(new User("peer-2", "Dov"));

        var frame = Frame.MemberList(room.Id, room.Name, room.Members);
        var read = FrameHeader.FromJson(frame.JsonHeader);

        Assert.Equal(2, read.Members?.Count);

        Assert.Equal(
            room.Members.Select(member => member.Hue).OrderBy(hue => hue).ToList(),
            read.Members!.Select(member => member.Hue).OrderBy(hue => hue).ToList());

        Assert.True(
            read.Members!.First(member => member.ConnectionId == "peer-1").Hue is not null,
            "a member list with nobody's colour in it is a member list from before the host decided them");
    }

    /// <summary>
    /// A build that says nothing about colour is a build everything still works for: the field is absent, the
    /// message reads as knowing nothing, and a window folds a colour out of the id exactly as it always did.
    /// </summary>
    [Fact]
    public void AFrameThatSaysNothingAboutColourArrivesSayingNothing()
    {
        var read = FrameHeader.FromJson(
            """{"t":"TEXT","id":"e2f0a2a4-6a53-4d9c-9d4c-9d1b2a7c3f11","room":"Study","nick":"Cara","text":"older build","sender":"peer-1"}""");

        Assert.Equal("peer-1", read.SenderId);

        Assert.True(read.SenderHue is null, "nothing is invented for a colour the frame did not send");

        Assert.True(new Frame(read).ToMessage()!.SenderHue is null);
    }

    /// <summary>
    /// Every window is told the same colour for the same person, which is the whole point of moving the
    /// decision to the host: two windows that are each computing nothing cannot disagree.
    /// </summary>
    [Fact]
    public async Task EveryWindowIsToldTheSameColourForTheSamePerson()
    {
        await using var server = await StartAsync();
        await HostJoinsAsync(server);

        await using var cara = new ChatClient("Cara");
        await using var dov = new ChatClient("Dov");
        await JoinAllAsync(server, [cara, dov]);

        var room = server.RoomNamed("Room 1")!;

        // A member list is a frame like any other, and a window that has had its join answered has not
        // necessarily been told who is in the room yet. Reading the list at that moment is reading whatever has
        // arrived so far, which is a thing that happens to pass on a busy machine and fail on a quiet one.
        await Watch.UntilAsync(
            () => new[] { cara.Members, dov.Members }.All(listing =>
                room.Members.All(member => listing.Any(other => other.ConnectionId == member.ConnectionId))),
            "both windows to be told who is in the room");

        // Each window was handed the room's own table. Asking the windows what they would have folded is
        // asking them to mark their own homework; asking them what they were told is the question.
        foreach (var member in room.Members)
        {
            var told = room.HueOf(member.ConnectionId);

            Assert.True(told is not null, $"the room never settled what {member.Nickname} wears");

            foreach (var (window, listing) in new[] { ("Cara", cara.Members), ("Dov", dov.Members) })
            {
                var seen = listing.Single(other => other.ConnectionId == member.ConnectionId).Hue;

                Assert.True(
                    seen == told,
                    $"{window} was told {member.Nickname} wears {seen?.ToString("0.#") ?? "nothing"}, and the room "
                    + $"settled on {told!.Value:0.#} - a window that folds its own colour is a window that disagrees");
            }
        }
    }

    /// <summary>
    /// Two people of one name are separated by the host before anybody draws them, and the separation arrives
    /// on the list rather than being worked out afterwards in four windows at once - which is how it used to
    /// happen, and how it used to come out differently depending on who had heard about the second one yet.
    /// </summary>
    [Fact]
    public async Task TwoNamesakesAreToldApartByColourOnTheListItself()
    {
        await using var server = await StartAsync();
        await HostJoinsAsync(server);

        await using var first = new ChatClient("Cara");
        await JoinAllAsync(server, [first]);

        await using var second = new ChatClient("Cara");
        await JoinAllAsync(server, [second]);

        await Watch.UntilAsync(
            () => first.Members.Count(member => member.Nickname == "Cara") == 2,
            "both Caras in the first Cara's people column");

        var worn = first.Members
            .Where(member => member.Nickname == "Cara")
            .Select(member => member.Hue)
            .ToList();

        Assert.True(
            worn.All(hue => hue is not null),
            "a list that separated the two Caras by colour nowhere is a list of two identical discs");

        Assert.True(
            PersonHues.Apart(worn[0]!.Value, worn[1]!.Value) >= PersonHues.LeastSeparation,
            $"the two Caras arrived wearing {worn[0]!.Value:0.#} and {worn[1]!.Value:0.#} degrees");
    }

    /// <summary>
    /// The colour is the host's to say, and a line that arrives claiming what its author wears is overruled
    /// exactly as a line claiming to be from somebody else is: a field a peer fills in about another person is
    /// a claim, not a fact.
    /// </summary>
    [Fact]
    public async Task TheHostSaysWhatTheAuthorWearsAndNotWhatTheFrameClaimed()
    {
        await using var server = await StartAsync();
        await HostJoinsAsync(server);

        await using var cara = new ChatClient("Cara");
        await using var dov = new ChatClient("Dov");
        await JoinAllAsync(server, [cara, dov]);

        var heard = WatchMessages(dov);

        // A line from Cara saying, on its own authority, what she is wearing. Somewhere near her own colour is
        // not the point: the point is that the number which arrives at Dov is the one the room settled.
        await cara.SendAsync(new TextMessage("Cara", "Room 1", "this is what I wear") { SenderHue = 1.0 });

        var arrived = (TextMessage)await heard.ItemAsync(message => message is TextMessage, "Cara's line at Dov");

        var settled = server.RoomNamed("Room 1")!.HueOf(cara.OwnConnectionId!);

        Assert.True(
            arrived.SenderHue == settled && settled is not null,
            $"Dov was told Cara wears {arrived.SenderHue?.ToString("0.#") ?? "nothing"}, and the room settled on "
            + $"{settled?.ToString("0.#") ?? "nothing"} - whatever the frame said about itself");
    }

    // ---------------------------------------------------------------- plumbing

    private static async Task<ChatServer> StartAsync()
    {
        var server = new ChatServer(new BtLoopbackServer("Test Host"), "Test Host");
        await server.StartAsync();
        return server;
    }

    private static async Task HostJoinsAsync(ChatServer server)
    {
        var local = new LocalParticipant("Hosty");
        Assert.True(server.Register(local));
        server.JoinByName(local, "Room 1");
        await Task.CompletedTask;
    }

    private static async Task JoinAllAsync(ChatServer server, IEnumerable<ChatClient> clients)
    {
        foreach (var client in clients)
        {
            await client.ConnectAsync(server.Endpoint);
            await client.JoinByNameWhenShownAsync("Room 1");
        }

        await Watch.UntilAsync(
            () => clients.All(c => c.CurrentRoomName == "Room 1"),
            "the joins to reach Room 1");
    }

    private static Watch<Message> WatchMessages(ChatClient client)
    {
        var watch = new Watch<Message>();
        client.MessageReceived += (_, message) => watch.Add(message);
        return watch;
    }
}
