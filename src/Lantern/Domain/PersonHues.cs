namespace Lantern.Domain;

/// <summary>
/// Which slice of the colour wheel a person is given, and how a room keeps two of its people from being
/// given the same slice.
/// <para>
/// <b>Why this lives in the domain.</b> A mark's colour used to be folded out of the person's id in each
/// window separately, on the argument that every window holding the same member list in the same order lands
/// on the same answer with nothing on the wire to agree it. That held only while every window held the same
/// list at the same moment, and they do not: a window's members change as people come and go, entries already
/// written above are pixels and cannot follow a re-draw, and a client that has just arrived has a different
/// idea of who shares a name with whom than the host does mid-join. Two windows could paint the same person
/// two colours, and the same window could paint its own member list one colour and the entries above it
/// another.
/// </para>
/// <para>
/// So the colour is <em>decided</em>, once, by the host — which is the one thing in the room that knows
/// everyone in it — and said to every window: as part of the member list, and again on each line a person
/// speaks, so that an entry is painted what its author was wearing whether or not that person is still here.
/// What is left here is the arithmetic of that decision, in degrees rather than colours, so that no part of
/// the room below the UI needs to know what a <see cref="System.Drawing.Color"/> is.
/// </para>
/// </summary>
public static class PersonHues
{
    /// <summary>The narrowest angle two people in one room are given each other.</summary>
    /// <remarks>
    /// Twenty-four degrees is roughly where two discs of the same lightness stop being “the same colour,
    /// slightly different” and become two colours — judged against the discs the window actually paints, which
    /// are twenty-two dots across with a letter standing on them.
    /// </remarks>
    public const double LeastSeparation = 24;

    /// <summary>
    /// Where a person's hue starts: somewhere on the wheel, folded out of their identity.
    /// </summary>
    /// <remarks>
    /// Folded with FNV-1a, the same fold <see cref="PersonTag"/> uses, because the two need to agree about
    /// nothing except that a small change of identity should move the answer a lot.
    /// </remarks>
    public static double HueOf(string identity)
    {
        var hash = 2166136261u;

        foreach (var character in identity ?? string.Empty)
        {
            hash = (hash ^ character) * 16777619u;
        }

        return hash % 360;
    }

    /// <summary>How far two hues are apart, measured round the shorter way.</summary>
    public static double Apart(double one, double other)
    {
        var gap = Math.Abs(((one - other) % 360 + 360) % 360);

        return gap > 180 ? 360 - gap : gap;
    }

    /// <summary>
    /// This hue, or the next one along the wheel that nobody in this room is wearing.
    /// </summary>
    /// <remarks>
    /// Stepping by the separation itself means the hues a room ends up with are spread evenly whatever the ids
    /// were, and that the person who was already there keeps the colour they had: only the one who arrived
    /// second, and landed on top of them, is the one who moves. Which is also what makes an assignment
    /// permanent — a colour given is never taken back because somebody else turned up.
    /// </remarks>
    public static double Freed(double hue, IReadOnlyCollection<double> taken)
    {
        for (var step = 0; step * LeastSeparation < 360; step++)
        {
            var candidate = (hue + (step * LeastSeparation)) % 360;

            if (taken.All(seen => Apart(candidate, seen) >= LeastSeparation))
            {
                return candidate;
            }
        }

        // More people than the wheel has room for at this separation. Half as much is asked of them, and the
        // first slot that clears that is taken; a room of thirty is already a crowd to be reading discs in.
        for (var step = 0; step * 12 < 360; step++)
        {
            var candidate = (hue + (step * 12)) % 360;

            if (taken.All(seen => Apart(candidate, seen) >= 12))
            {
                return candidate;
            }
        }

        return hue;
    }

    /// <summary>
    /// The hue to give a person arriving in a room where these people are already wearing these hues.
    /// </summary>
    /// <remarks>
    /// A confusion is only ever between two people who look alike, so only a namesake is moved out of the way
    /// of. Two people with different names wearing near-enough the same blue are not a confusion — their names
    /// are one look apart — and moving them to force an even spread would mean every disc in every window
    /// shifting hue each time anybody came or went, including in the entries already written above, which are
    /// pixels and cannot follow.
    /// </remarks>
    public static double ForNewcomer(
        string connectionId, string nickname, IEnumerable<(string Nickname, double Hue)> worn)
        => Freed(
            HueOf(connectionId),
            worn
                .Where(other => string.Equals(other.Nickname, nickname, StringComparison.OrdinalIgnoreCase))
                .Select(other => other.Hue)
                .ToList());
}
