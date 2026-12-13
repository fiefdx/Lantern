using System.Drawing;
using Lantern.Domain;

namespace Lantern.UI;

/// <summary>
/// The marks of the people in one room, chosen so that they are not the same colour as each other.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="PersonMark.Of"/> gives a person a colour of their own from their identity, and a colour of their own
/// is not the same as a colour nobody else in the room is wearing: two connections fold to somewhere on the wheel,
/// and somewhere can be near somewhere. Where names differ that hardly matters — the name is doing the work, and two
/// similar discs are a curiosity rather than a confusion. Where two people are called the same thing it is the whole
/// question, because the disc is then the only difference their two rows have besides four digits.
/// </para>
/// <para>
/// So the room is asked, once, for its members, and each <em>name</em>'s people are settled together: the first of
/// them wears the hue their own id folds to, and any of them who lands near a namesake moves along the wheel to the
/// next hue that is at least <see cref="LeastSeparation"/> degrees clear. Every window holding this room walks the
/// same list in the same order and lands on the same answer, with nothing new on the wire to agree it — which is the
/// whole reason this is folded out of the ids rather than dealt out by the host as people join.
/// </para>
/// <para>
/// <b>Settled a name at a time, not a room at a time</b>, which is the part worth defending. Moving people out of
/// each other's way across the whole room would give a prettier spread and cost every disc in the window its colour
/// each time somebody came or went — including the marks already written into the entries above, which are pixels
/// and cannot follow. A confusion is only ever between two people who look alike, so only they are moved.
/// </para>
/// <para>
/// <b>The one thing this cannot promise</b> is that a crowd of namesakes all get distinct hues: the wheel holds
/// fifteen at this separation, and the sixteenth takes the nearest thing free. That is the honest limit of a colour
/// — it breaks a repetition, and the name and its tag do the identifying.
/// </para>
/// </remarks>
public static class PersonColours
{
    /// <summary>The narrowest angle two discs in one room are given each other.</summary>
    /// <remarks>
    /// Twenty-four degrees is roughly the point where two discs of the same lightness stop being “the same colour,
    /// slightly different” and become two colours — measured against the discs the window actually paints, which
    /// are twenty-two dots across and have a letter standing on them.
    /// </remarks>
    public const double LeastSeparation = 24;

    /// <summary>
    /// The colour of every member's mark, keyed by connection id.
    /// </summary>
    /// <remarks>
    /// Settled a <em>name</em> at a time rather than across the whole room, which is the part worth defending. The
    /// disc is not a colour wheel and not a sort key; its job is to make two things that would otherwise look alike
    /// look different. Two people with different names wearing near-enough the same blue are not a confusion - their
    /// names are one look apart - and moving them to force an even spread would mean every disc in the window
    /// shifting hue each time somebody came or went, including in the entries already written above. So only a
    /// person who has a namesake in the room is moved, and only out of the way of that namesake.
    /// </remarks>
    public static IReadOnlyDictionary<string, Color> For(IEnumerable<User> members)
    {
        ArgumentNullException.ThrowIfNull(members);

        var map = new Dictionary<string, Color>(StringComparer.Ordinal);

        foreach (var sharing in members.GroupBy(member => member.Nickname, StringComparer.OrdinalIgnoreCase))
        {
            var taken = new List<double>();

            // Ordered by id rather than by the order people joined, so that every window holding this room walks
            // the namesakes in the same order and lands on the same answer.
            foreach (var identity in sharing
                         .Select(member => member.ConnectionId)
                         .Distinct(StringComparer.Ordinal)
                         .OrderBy(identity => identity, StringComparer.Ordinal))
            {
                var hue = Freed(PersonMark.HueOf(identity), taken);

                taken.Add(hue);
                map[identity] = PersonMark.InkOf(hue);
            }
        }

        return map;
    }

    /// <summary>
    /// This hue, or the next one along the wheel that nobody in this room is wearing.
    /// </summary>
    /// <remarks>
    /// Stepping by the separation itself means the hues a room ends up with are spread evenly whatever the ids were,
    /// and that the person who was already there keeps the colour they had: only the one who arrived second, and
    /// landed on top of them, is the one who moves.
    /// </remarks>
    private static double Freed(double hue, List<double> taken)
    {
        for (var step = 0; step * LeastSeparation < 360; step++)
        {
            var candidate = (hue + (step * LeastSeparation)) % 360;

            if (taken.All(seen => PersonMark.Apart(candidate, seen) >= LeastSeparation))
            {
                return candidate;
            }
        }

        // More people than the wheel has room for at this separation. Half as much is asked of them, and the first
        // slot that clears that is taken; a room of thirty is already a crowd to be reading discs in.
        for (var step = 0; step * 12 < 360; step++)
        {
            var candidate = (hue + (step * 12)) % 360;

            if (taken.All(seen => PersonMark.Apart(candidate, seen) >= 12))
            {
                return candidate;
            }
        }

        return hue;
    }

    /// <summary>
    /// A mark's colour for one person the window cannot place among the room's members — the author of an old
    /// transcript entry, say, or a line from a build that sends no sender id at all.
    /// </summary>
    /// <remarks>
    /// Nobody to be confused with, so nothing to be moved away from: the colour their own identity folds to. When
    /// even that is missing, the name stands in, which is what it always did.
    /// </remarks>
    public static Color Of(string? identity, string nickname)
        => PersonMark.Of(string.IsNullOrEmpty(identity) ? nickname : identity);
}
