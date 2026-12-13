using System.Drawing;
using Lantern.Domain;

namespace Lantern.UI;

/// <summary>
/// What each person in a room is shown wearing, worked out once per room and kept for as long as the room
/// is on screen.
/// </summary>
/// <remarks>
/// <b>Where the colour comes from.</b> The host decides it — <see cref="Room.AddMember"/> settles a hue for
/// every person who joins, and the room says it in the member list and again on every line that person
/// speaks. Every window is therefore told, and a window that is told does not also have an opinion: the
/// colours here are the ones that arrived, and the two people wearing them cannot fail to match across
/// windows because there is nothing left here to differ over.
/// <para>
/// <b>What happens when nobody says.</b> A peer older than v1.8 sends a member list with no colour in it, and
/// a room that has never assigned one hands back nulls. Then, and only then, is a colour folded out of the
/// connection id here — which is how every window did it before the host took over, and it still gives the
/// same answer in every window that holds the same list. The fallback is per person rather than per room, so
/// a room half-told by a peer that has not been updated is half-told and half-folded, and the folded ones are
/// moved clear of the told ones under them rather than landing on top of them.
/// </para>
/// <para>
/// <b>Why only namesakes are moved out of the way of.</b> A confusion is only ever between two people who look
/// alike, so only they need separating: two people with different names wearing near-enough the same blue are
/// not a confusion — their names are one look apart. Moving the rest to force an even spread would mean every
/// disc in the column changing hue each time anybody came or went, including in the entries already written
/// above, which are pixels and cannot follow. See <see cref="PersonHues"/>.
/// </para>
/// </remarks>
public static class PersonColours
{
    /// <summary>The narrowest angle two people in one room are given each other. See <see cref="PersonHues"/>.</summary>
    public const double LeastSeparation = PersonHues.LeastSeparation;

    /// <summary>
    /// The ink for each connection id in <paramref name="members"/>.
    /// </summary>
    /// <remarks>
    /// Keyed by id and not by name, because two people answering to one name need two entries, and because a
    /// window's own lines have to be dressed the same colour as its own row — which needs looking up by which
    /// one is ours.
    /// </remarks>
    public static IReadOnlyDictionary<string, Color> For(IEnumerable<User> members)
    {
        var ink = new Dictionary<string, Color>(StringComparer.Ordinal);

        foreach (var group in members.GroupBy(m => m.Nickname, StringComparer.OrdinalIgnoreCase))
        {
            // Ordered by id rather than by arrival, so that a window that walked into a room already full
            // settles on the same colours the windows in it settled on when it was empty - the argument for
            // deriving it locally, which the host now does instead so that windows disagreeing is not even a
            // thing that can happen. The order still matters for the ones nobody told us about.
            var worn = new List<double>();

            foreach (var member in group.OrderBy(m => m.ConnectionId, StringComparer.Ordinal))
            {
                var hue = member.Hue ?? PersonHues.Freed(PersonHues.HueOf(member.ConnectionId), worn);

                worn.Add(hue);
                ink[member.ConnectionId] = PersonMark.InkOf(hue);
            }
        }

        return ink;
    }

    /// <summary>
    /// What somebody with no identity attached is shown wearing: a name nobody in the room answers to, and a
    /// notice about them rather than from them.
    /// </summary>
    /// <remarks>
    /// Not moved out of anybody's way, because there is no second of them to tell apart.
    /// </remarks>
    public static Color Of(string? identity, string name)
        => PersonMark.InkOf(PersonHues.HueOf(string.IsNullOrEmpty(identity) ? name : identity));
}
