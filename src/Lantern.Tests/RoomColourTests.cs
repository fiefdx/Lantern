using Lantern.Domain;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// The room as the thing that decides what each of its people is shown wearing.
/// </summary>
/// <remarks>
/// <b>Why this moved.</b> A mark's colour used to be folded out of the connection id in whichever window was
/// drawing it, on the theory that every window holding the same member list in the same order lands on the
/// same answer with nothing on the wire to agree it. The lists are not held at the same moment: a person joins
/// the host's room before the list reaches a client, a window that has just arrived sees a room nobody is in
/// yet, and an entry already written into a transcript is pixels that cannot follow a re-draw. Two windows
/// could dress one person two colours, and one window could dress its people column one colour and that
/// person's lines above it another.
/// <para>
/// So the decision moved to the one thing in the room that knows everyone in it, and these tests are of the
/// decision rather than of a window's reading of it - which is the only way to test that two windows agree
/// without asking either of them.
/// </para>
/// </remarks>
public class RoomColourTests
{
    [Fact]
    public void APersonIsGivenSomethingToWearTheMomentTheyAreLetIn()
    {
        var room = new Room("Common");

        room.AddMember(new User("peer1", "Cara"));

        Assert.True(room.HueOf("peer1") is not null, "the room is the one that decides, so the room must know");

        Assert.True(
            room.HueOf("peer1") == room.Members.Single().Hue,
            "the member handed to every window carries what it decided, rather than arriving and being worked "
            + "out again at the other end");
    }

    [Fact]
    public void TwoPeopleOfOneNameAreGivenColoursFarEnoughApartToSee()
    {
        var room = new Room("Common");
        room.AddMember(new User("peer1", "Cara"));
        room.AddMember(new User("peer2", "Cara"));

        var first = room.HueOf("peer1")!.Value;
        var second = room.HueOf("peer2")!.Value;

        Assert.True(
            PersonHues.Apart(first, second) >= PersonHues.LeastSeparation,
            $"two Caras were given {first:0.#} and {second:0.#} degrees, which is one colour worn twice");
    }

    [Fact]
    public void AColourGivenIsATakeBack()
    {
        var room = new Room("Common");
        room.AddMember(new User("peer1", "Cara"));
        var worn = room.HueOf("peer1");

        // A second Cara and a crowd besides. Whoever moves is the one who arrived second: this person is
        // already wearing that colour in every other window, and in every entry they have already written,
        // and none of those things can follow a decision made twice.
        room.AddMember(new User("peer2", "Cara"));
        room.AddMember(new User("peer3", "Bob"));
        room.AddMember(new User("peer4", "Bob"));
        room.AddMember(new User("peer5", "Devi"));

        Assert.True(worn == room.HueOf("peer1"), "the person who arrived first was moved by the ones who came after");
    }

    [Fact]
    public void SomebodyWhosLeftIsStillWearingWhatTheyWore()
    {
        var room = new Room("Common");
        var cara = new User("peer1", "Cara");
        room.AddMember(cara);
        var worn = room.HueOf("peer1");

        room.RemoveMember(cara);

        Assert.True(
            worn == room.HueOf("peer1"),
            "the room stops showing them, but the lines they wrote are still wearing that colour, and a window "
            + "painting an entry has to be able to ask what it was");

        room.AddMember(new User("peer1", "Cara"));

        Assert.True(
            worn == room.HueOf("peer1"),
            "coming back is putting the same colour on the same person, not drawing a fresh one");
    }

    /// <summary>
    /// A room rebuilt under a new name - which is how a rename happens, since <c>Room</c> is immutable about its
    /// name and the server builds the new one out of the old one's people - carries their colours with them.
    /// </summary>
    [Fact]
    public void ARoomRenamedIsTheSameRoomWearingTheSameColours()
    {
        var room = new Room("Common");
        room.AddMember(new User("peer1", "Cara"));
        room.AddMember(new User("peer2", "Cara"));
        var before = new[] { room.HueOf("peer1")!.Value, room.HueOf("peer2")!.Value };

        var renamed = new Room(room.Id, "Front Room");

        foreach (var member in room.Members)
        {
            renamed.AddMember(member);
        }

        var after = new[] { renamed.HueOf("peer1")!.Value, renamed.HueOf("peer2")!.Value };

        Assert.Equal(before, after);

        Assert.True(
            PersonHues.Apart(after[0], after[1]) >= PersonHues.LeastSeparation,
            "the rename also lost the separation between the two of them, which was the whole point");
    }

    [Fact]
    public void OnlyANamesakeIsMovedOutOfTheWayOf()
    {
        var room = new Room("Common");
        room.AddMember(new User("peer1", "Cara"));
        var cara = room.HueOf("peer1")!.Value;

        // Somebody who is not a second Cara is not moved out of anybody's way. Their name is one look from
        // "Cara", so there is nothing to confuse; and shifting them would recolour a disc every window has
        // already drawn, for a distinction the names already carry.
        room.AddMember(new User("peer2", "Devi"));

        Assert.True(cara == room.HueOf("peer1"), "a person was moved by somebody who is not their namesake");

        Assert.True(
            PersonHues.HueOf("peer2") == room.HueOf("peer2"),
            "the newcomer was shifted out of the way of somebody they are not named like");
    }

    [Fact]
    public void ARoomToldWhatSomebodyWearsDoesNotOverruleIt()
    {
        var room = new Room("Common");

        // A room being rebuilt under a new name arrives carrying its people and what they were already
        // wearing. A host with an opinion of its own at that moment would repaint a person mid-conversation.
        room.AddMember(new User("peer1", "Cara", 120));

        Assert.True(room.HueOf("peer1") == 120, $"the room overruled a colour it was handed: {room.HueOf("peer1")}");
    }

    [Fact]
    public void NobodyIsAskedWhatTheyWearBeforeAnyoneSaid()
    {
        var room = new Room("Common");

        Assert.True(
            room.HueOf("stranger") is null,
            "nothing is invented: a colour nobody settled reads as nobody having settled one");
    }

    // ------------------------------------------------------------------ the wheel itself

    [Fact]
    public void TheWheelHasRoomForACrowd()
    {
        // Thirty people sharing one name is more than the wheel holds at the full separation. The room is
        // expected to spread them as well as it can rather than hand one colour out thirty times.
        var worn = new List<double>();

        for (var n = 0; n < 30; n++)
        {
            worn.Add(PersonHues.Freed(PersonHues.HueOf($"peer{n}"), worn));
        }

        Assert.Equal(30, worn.Distinct().Count());

        Assert.True(
            worn.All(hue => hue is >= 0 and < 360),
            $"a hue off the wheel was handed out: {string.Join(", ", worn.Where(h => h is < 0 or >= 360))}");
    }

    [Fact]
    public void AfoldMovesALotWhenTheIdentityMoves()
    {
        // Two connections are two people as far as the wheel is concerned, and it would be a poor fold that
        // gave a person and the machine next to them the same disc.
        Assert.True(
            PersonHues.Apart(PersonHues.HueOf("peer1"), PersonHues.HueOf("peer2")) > 6,
            "two neighbouring ids folded to nearly the same colour");
    }
}
