namespace Lantern.Domain;

/// <summary>
/// A short mark that tells two people of the same name apart.
/// </summary>
/// <remarks>
/// <para>
/// A shared name is allowed on purpose (see <c>docs/notes/T6.1-edge-case-pass.md</c>): a nickname is chosen once,
/// outside the room, and refusing a second “Cara” would strand a person outside a room they wanted with nothing they
/// can do about it. What the clash costs is legibility, and this pays part of it back: a tag folded out of the one
/// thing about the two of them that <em>does</em> differ — the identity of their connection — which every window in
/// the room already holds for every member.
/// </para>
/// <para>
/// <b>Why a fold of the id and not a number.</b> “Cara 1” and “Cara 2” are friendlier to say out loud, and they are
/// a lie about two seconds later: when one of them leaves, the other becomes “Cara 1”, and a transcript that was
/// settled about who said what stops being. A fold of the connection id cannot move while the connection lasts, is
/// the same in every window without anyone negotiating it, and is what the window will still be showing beside the
/// name when the room has emptied and refilled.
/// </para>
/// <para>
/// Four hex digits is six thousand odd possibilities, which is more separation than a room of people needs but is
/// not a promise; <see cref="SharedBy"/> therefore lengthens the digits until the tags of one room's namesakes are
/// their own, working from the same set of ids in every window so that every window lengthens them together.
/// </para>
/// </remarks>
public static class PersonTag
{
    /// <summary>How many hex digits a tag starts with.</summary>
    private const int Digits = 4;

    /// <summary>
    /// The tag of one connection: four lowercase hex digits folded out of its id.
    /// </summary>
    /// <remarks>
    /// Folded rather than sliced, because ids are not all the same shape. A real connection is a GUID with no
    /// dashes, where any four characters would do; the ids the windows are built against are not
    /// (<c>HostChatService</c> reserves <c>host-local</c>, a test's peers are <c>peer1</c> and <c>peer2</c>), and
    /// the first four of those are <c>host</c>, <c>peer</c> and <c>peer</c> — a tag that repeats is worse than no
    /// tag, because it says it distinguishes them.
    /// </remarks>
    public static string For(string connectionId) => For(connectionId, Digits);

    private static string For(string connectionId, int digits)
    {
        var fold = Fold(connectionId);

        // The top digits, which are the ones a fold changes most when the input changes by one character.
        return ((fold >>> (32 - (digits * 4))) & ((1 << (digits * 4)) - 1)).ToString($"x{digits}");
    }

    /// <summary>
    /// Which members of a room cannot be told apart by name alone, and what each of them is tagged with.
    /// </summary>
    /// <remarks>
    /// Grouped case-insensitively, which is how the room already counts namesakes: the notice a room sends when a
    /// second Cara arrives says <c>there are 2 people in this room called cara</c>, and <c>Cara</c> reads the same
    /// as <c>cara</c> to anybody looking at a column of names. A room where every name is different gets an empty
    /// answer, and every window in it looks exactly as it always did.
    /// </remarks>
    /// <returns>Connection id to tag, for the members who need one.</returns>
    public static IReadOnlyDictionary<string, string> SharedBy(IEnumerable<User> members)
    {
        ArgumentNullException.ThrowIfNull(members);

        var answer = new Dictionary<string, string>(StringComparer.Ordinal);

        var clashing = members
            .GroupBy(member => member.Nickname, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.ToList())
            .ToList();

        foreach (var namesakes in clashing)
        {
            // Ordered by id so that every window walks the same names in the same order and lands on the same
            // answer. The order is not what the tag is made from - each tag depends only on its own id - but it is
            // what decides who gets to keep a contested tag and who has to grow longer.
            var ordered = namesakes
                .Select(member => member.ConnectionId)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(id => id, StringComparer.Ordinal)
                .ToList();

            var digits = Digits;

            while (digits < 8)
            {
                var tags = ordered.Select(id => For(id, digits)).ToList();

                if (tags.Distinct(StringComparer.Ordinal).Count() == tags.Count)
                {
                    break;
                }

                digits += 2;
            }

            for (var i = 0; i < ordered.Count; i++)
            {
                answer[ordered[i]] = For(ordered[i], digits);
            }
        }

        return answer;
    }

    /// <summary>
    /// Whether two people in this set of members already share a name — the question a window asks before it says
    /// anything about namesakes, so that it never announces a clash it cannot see two of.
    /// </summary>
    public static bool AnySharedName(IEnumerable<User> members)
        => members
            .GroupBy(member => member.Nickname, StringComparer.OrdinalIgnoreCase)
            .Any(group => group.Count() > 1);

    /// <summary>FNV-1a over the id: cheap, stable across runs and machines, and well spread.</summary>
    private static uint Fold(string text)
    {
        var hash = 2166136261u;

        foreach (var character in text ?? string.Empty)
        {
            hash = (hash ^ character) * 16777619u;
        }

        return hash == 0 ? 1u : hash;
    }
}
