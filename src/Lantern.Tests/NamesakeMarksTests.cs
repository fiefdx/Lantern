using Lantern.Domain;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// The two ways a window says which of two people of one name it means: the tag after the name, and the colour of
/// the mark before it.
/// <para>
/// Both have to be worth the name. A tag that repeats is worse than no tag, because it says it distinguishes them;
/// a mark too light to read its own letter is a smudge with a claim on it; and colours that move when nobody's name
/// is in question are colours that contradict the entries already written above them. These ask those things of the
/// two mechanisms directly, without a window in the way — the window is asked in
/// <see cref="SameNameInTheWindowTests"/>, and the wire in <see cref="NamesakesOnTheWireTests"/>.
/// </para>
/// </summary>
public sealed class NamesakeMarksTests
{
    /// <summary>Two people of one name get tags, and the tags are not the same tag.</summary>
    [Fact]
    public void TwoPeopleOfOneNameGetTagsAndTheyAreNotTheSameTag()
    {
        var members = new[]
        {
            new User("AC86A3294B28", "Cara"),
            new User("34885DBDCC02", "Cara"),
            new User("0f9c1e0b4a7d4e8f", "Dov"),
        };

        var tags = PersonTag.SharedBy(members);

        Assert.True(
            tags.Count == 2,
            $"the room tagged {tags.Count} of its members, and only two of them share a name");

        Assert.True(
            tags["AC86A3294B28"] != tags["34885DBDCC02"],
            $"both Caras were tagged {tags["AC86A3294B28"]}");

        Assert.True(
            !tags.ContainsKey("0f9c1e0b4a7d4e8f"),
            "Dov, who is nobody's namesake, was given a namesake's tag");
    }

    /// <summary>
    /// Two ids that begin the same way do not tag the same way — the trap the obvious implementation falls into.
    /// </summary>
    /// <remarks>
    /// Ids are not all GUIDs. The host's own window is <c>host-local</c> and a test's peers are <c>peer1</c>,
    /// <c>peer2</c>, <c>peer3</c>: the first four characters of two of those are the same four characters, so a tag
    /// taken by slicing would say that those two people are the same person in the one place the window is claiming
    /// to tell them apart.
    /// </remarks>
    [Fact]
    public void IdsThatBeginTheSameWayDoNotTagTheSameWay()
    {
        var peers = new[] { "peer1", "peer2", "peer3", "peer4", "host-local", "self" };

        var tags = peers.Select(PersonTag.For).ToList();

        Assert.True(
            tags.Distinct(StringComparer.Ordinal).Count() == peers.Length,
            $"six different connections folded to {tags.Distinct(StringComparer.Ordinal).Count()} tags: [{string.Join(", ", tags)}]");

        Assert.True(
            tags.All(tag => tag.Length == 4 && tag.All(Uri.IsHexDigit)),
            $"a tag is not four hex digits: [{string.Join(", ", tags)}]");
    }

    /// <summary>A tag belongs to its connection and to nobody else, and does not move between asks.</summary>
    [Fact]
    public void ATagIsItsOwnConnectionsWithoutMoving()
    {
        Assert.Equal(PersonTag.For("AC86A3294B28"), PersonTag.For("AC86A3294B28"));

        Assert.True(
            PersonTag.For("AC86A3294B28") != PersonTag.For("AC86A3294B29"),
            "two ids one character apart folded to the same tag");
    }

    /// <summary>A room where every name is different is not tagged at all: the distinction is made when it exists.</summary>
    [Fact]
    public void ARoomOfDifferentNamesIsTaggedNowhere()
    {
        var members = new[]
        {
            new User("a", "Amira"),
            new User("b", "Bao"),
            new User("c", "Cara"),
            new User("d", "Dov"),
        };

        Assert.Empty(PersonTag.SharedBy(members));
    }

    /// <summary>
    /// A crowd of namesakes grows its tags rather than repeating them.
    /// </summary>
    /// <remarks>
    /// Four hex digits is 65,536 possibilities and a room of two Caras wants two of them, which is comfortable —
    /// but comfort is not a promise, and the failure mode of a repeated tag is the exact confusion the tag exists to
    /// prevent. So the digits lengthen until the room's namesakes are their own, which is checked here with a crowd
    /// no Bluetooth chat is ever going to hold, because that is the only way to find out whether the lengthening
    /// happens.
    /// </remarks>
    [Fact]
    public void ACrowdOfNamesakesGrowsItsTagsRatherThanRepeatingThem()
    {
        var crowd = Enumerable.Range(0, 400).Select(i => new User($"connection-{i}", "Cara")).ToList();

        var tags = PersonTag.SharedBy(crowd);

        Assert.True(
            tags.Count == crowd.Count,
            $"{tags.Count} of {crowd.Count} namesakes were tagged");

        Assert.True(
            tags.Values.Distinct(StringComparer.Ordinal).Count() == tags.Count,
            $"a crowd of 400 Caras came out with {tags.Values.Distinct(StringComparer.Ordinal).Count()} distinct tags");
    }

    /// <summary>
    /// Every mark can carry the letter standing on it, whatever hue its person's identity folds to.
    /// </summary>
    /// <remarks>
    /// The window owns a contrast rule (<see cref="Palette.Contrast"/>) and the disc is small type on a small
    /// shape, which is not where a colour scheme gets to be relaxed. Hues near yellow are bright at any lightness
    /// the blues tolerate, so a fixed lightness cannot serve the wheel and the mark darkens itself until the letter
    /// clears the bar. This is the measurement that says so, over more identities than a hundred rooms would hold.
    /// </remarks>
    [Fact]
    public void EveryMarkCarriesItsLetter()
    {
        var worst = double.MaxValue;
        var worstIdentity = string.Empty;

        foreach (var identity in Identities(600))
        {
            var ratio = Palette.Contrast(Palette.OnDark, PersonMark.Of(identity));

            if (ratio < worst)
            {
                worst = ratio;
                worstIdentity = identity;
            }
        }

        Assert.True(
            worst >= PersonMark.LeastLetterContrast,
            $"{worstIdentity}'s mark is {Painting.Html(PersonMark.Of(worstIdentity))}, which carries its letter at {worst:0.00}:1");
    }

    /// <summary>Two people of one name are not wearing the same colour to the window that has them both.</summary>
    [Fact]
    public void NamesakesInARoomWearDifferentMarks()
    {
        var members = new[]
        {
            new User("connection-1", "Cara"),
            new User("connection-2", "Cara"),
            new User("connection-3", "Cara"),
        };

        var marks = PersonColours.For(members);

        foreach (var (first, second) in Pairs(members.Select(member => member.ConnectionId)))
        {
            Assert.True(
                Painting.Distance(marks[first], marks[second]) > 40,
                $"{first} and {second} are both Cara and both wear {Painting.Html(marks[first])}");
        }
    }

    /// <summary>
    /// A person's mark does not change because somebody else came or went — unless the somebody else is the person
    /// they were being confused with.
    /// </summary>
    /// <remarks>
    /// This is why the room's marks are settled a name at a time rather than all together. Settling the whole room
    /// at once spreads the hues more evenly and costs everybody their colour every time a chair is moved, including
    /// the marks already painted into the entries scrolled up the transcript, which cannot follow. A confusion only
    /// ever exists between two people who look alike, so only they are moved out of each other's way.
    /// </remarks>
    [Fact]
    public void NobodyRecoloursBecauseSomebodyElseArrived()
    {
        var alone = new[] { new User("a", "Amira") };
        var joined = new[] { new User("a", "Amira"), new User("b", "Bao"), new User("c", "Cara") };
        var left = new[] { new User("a", "Amira"), new User("c", "Cara") };

        Assert.Equal(PersonColours.For(alone)["a"], PersonColours.For(joined)["a"]);
        Assert.Equal(PersonColours.For(joined)["c"], PersonColours.For(left)["c"]);
    }

    /// <summary>The names of the colours a room can hand out, for the sheet: how the marks look in one place.</summary>
    [Fact]
    public void ARoomsMarksAreInksAndNotAPaintChart()
    {
        // Something to look at rather than a claim: every hue the wheel can be asked for, at the lightness the disc
        // settles to. A mark has to read as an ink from the same family as the window's other inks, whatever hue the
        // fold landed on, and this is where somebody will look when it does not.
        var inks = Enumerable.Range(0, 24).Select(step => PersonMark.InkOf(step * 15d)).ToList();

        Assert.True(
            inks.All(ink => Palette.Contrast(Palette.OnDark, ink) >= PersonMark.LeastLetterContrast),
            $"one of the wheel's hues cannot carry the letter: {string.Join(", ", inks.Select(Painting.Html))}");

        Assert.True(
            inks.All(ink => ink.GetBrightness() < 0.55f),
            $"a mark came out brighter than the window's inks: {string.Join(", ", inks.Select(Painting.Html))}");
    }

    // ------------------------------------------------------------------ helpers

    /// <summary>Identities the shape of real ones: GUID-without-dashes, and the shorter ids the windows build against.</summary>
    private static IEnumerable<string> Identities(int howMany)
    {
        for (var i = 0; i < howMany; i++)
        {
            yield return (i % 3) switch
            {
                0 => Guid.NewGuid().ToString("N"),
                1 => $"peer{i}",
                _ => $"connection-{i:x}",
            };
        }
    }

    private static IEnumerable<(string First, string Second)> Pairs(IEnumerable<string> identities)
    {
        var all = identities.ToList();

        for (var i = 0; i < all.Count; i++)
        {
            for (var j = i + 1; j < all.Count; j++)
            {
                yield return (all[i], all[j]);
            }
        }
    }
}
