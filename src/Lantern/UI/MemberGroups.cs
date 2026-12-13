using Lantern.Core;
using Lantern.Domain;

namespace Lantern.UI;

/// <summary>
/// The members column divided into the person hosting the room and everybody else, the way
/// <c>docs/ui-design/Chat window — redesign@1x.png</c> writes it: a quiet <c>Host</c> over one row and a quiet
/// <c>Clients</c> over the rest.
/// </summary>
/// <remarks>
/// <para>
/// <b>How a window knows who is hosting.</b> The host holds a connection to its own chat, and that connection is
/// named - <see cref="LocalParticipant.Id"/> is "the id reserved for the host's own window" - and member lists
/// travel with those ids in them. So a client window can tell without being told anything new, and no field had to
/// be added to the wire. On the host's own window the same fact is known directly, which is the second reading
/// allowed below.
/// </para>
/// <para>
/// <b>Nothing in here goes by name.</b> It used to, and a room with two people of one name is allowed on purpose
/// (see <c>docs/notes/T6.1-edge-case-pass.md</c>), so going by name meant a room with two Caras was shown with two
/// rows marked <c>(you)</c> and - when the host was one of them - a client standing under the word
/// <c>Host</c>. Every judgement here is made on the identity of the connection, which is the thing about two people
/// of one name that is not the same. A window that does not know its own id yet, because it has not finished
/// connecting or because its host is older than v1.8, falls back to the name; that is the old behaviour, and it is
/// wrong in exactly the case this is about.
/// </para>
/// <para>
/// The column is drawn by hand, so the group labels live in the list itself as rows of their own. That is what lets
/// the grouping be read by a screen reader (the list says "Host", "Haitao (you)", "Clients", ...) as well as seen,
/// and it means one list, one scroll bar and one measure of a row.
/// </para>
/// </remarks>
public static class MemberGroups
{
    /// <summary>The word over the person running the chat.</summary>
    public const string HostLabel = "Host";

    /// <summary>The word over everybody else in the room.</summary>
    public const string ClientLabel = "Clients";

    /// <summary>
    /// One row of the column: a group label, or a person.
    /// </summary>
    /// <param name="Label">What the row says, which is what a screen reader reads.</param>
    /// <param name="Nickname">The person's name, or <see langword="null"/> for a group label.</param>
    /// <param name="IsGroup">Whether this row is a label rather than a person.</param>
    /// <param name="IsSelf">Whether this row is the person using this window.</param>
    /// <param name="ConnectionId">
    /// Which connection this row is, which is what the row's mark is coloured from and what decides
    /// <paramref name="IsSelf"/>. Null for a group label, which is nobody.
    /// </param>
    /// <param name="Tag">
    /// The short mark this person is told apart from their namesakes by, or <see langword="null"/> when their name
    /// is their own. See <see cref="PersonTag"/>.
    /// </param>
    public sealed record Row(string Label, string? Nickname, bool IsGroup, bool IsSelf, string? ConnectionId = null, string? Tag = null)
    {
        public override string ToString() => Label;
    }

    /// <summary>Whether a row of the column is one of the two words rather than a person.</summary>
    public static bool IsGroup(object? item) => item is Row { IsGroup: true };

    /// <summary>The people, named as the column names them: namesakes first, in the order their tags fall.</summary>
    public static IReadOnlyList<object> People(IReadOnlyList<object> rows) => rows.Where(row => !IsGroup(row)).ToList();

    /// <summary>The rows that are words.</summary>
    public static IReadOnlyList<object> Labels(IReadOnlyList<object> rows) => rows.Where(IsGroup).ToList();

    /// <summary>Who this window takes to be hosting the room it is looking at.</summary>
    /// <param name="ownConnectionId">
    /// What this side's own connection is called, from <see cref="IChatService.OwnConnectionId"/>. Only used to
    /// recognise the host's own row on the host's own window, which is the one window that could be forgiven for
    /// knowing it some other way.
    /// </param>
    public static bool HostsTheRoom(User member, string? ownConnectionId, bool localIsHost)
        => member.ConnectionId == LocalParticipant.Id
        || (localIsHost && ownConnectionId is not null && member.ConnectionId == ownConnectionId);

    /// <summary>The rows to put in the column, in the order they are read: the host, then everybody else.</summary>
    public static IReadOnlyList<Row> RowsOf(IChatService service)
    {
        ArgumentNullException.ThrowIfNull(service);

        var members = service.Members;

        var hosting = members.Where(member => HostsTheRoom(member, service.OwnConnectionId, service.IsHost)).ToList();
        var clients = members.Where(member => !HostsTheRoom(member, service.OwnConnectionId, service.IsHost)).ToList();

        // The namesakes of this room, and the tag each of them will be shown with. Computed once for the whole
        // column so that the two Caras cannot end up with the same tag, or with one tag between them and none
        // for the other.
        var tags = PersonTag.SharedBy(members);

        var rows = new List<Row>();

        // A word only over people there are rows for. A "Clients" heading with nothing under it would be the column
        // saying something that is not true, which is worse than not saying it.
        if (hosting.Count > 0)
        {
            rows.Add(new Row(HostLabel, null, IsGroup: true, IsSelf: false));
            rows.AddRange(hosting.Select(member => PersonFor(member, service, tags)));
        }

        if (clients.Count > 0)
        {
            rows.Add(new Row(ClientLabel, null, IsGroup: true, IsSelf: false));
            rows.AddRange(clients.Select(member => PersonFor(member, service, tags)));
        }

        return rows;
    }

    private static Row PersonFor(User member, IChatService service, IReadOnlyDictionary<string, string> tags)
    {
        var self = RecognisedAsMe(member, service);

        // The tag goes after the name and before "(you)", because it belongs to which of them this is and
        // "(you)" is a comment on the whole of that.
        var words = tags.TryGetValue(member.ConnectionId, out var tag) ? $"{member.Nickname} {tag}" : member.Nickname;

        return new Row(
            self ? $"{words} (you)" : words,
            member.Nickname,
            IsGroup: false,
            IsSelf: self,
            member.ConnectionId,
            tag);
    }

    /// <summary>
    /// Whether this row is the person using this window: by connection id when the window knows its own, and by
    /// name when it does not - which is the old answer, and the one that says two rows are yours when two people
    /// share a name.
    /// </summary>
    private static bool RecognisedAsMe(User member, IChatService service)
        => service.OwnConnectionId is { Length: > 0 } own
            ? member.ConnectionId == own
            : string.Equals(member.Nickname, service.Nickname, StringComparison.Ordinal);
}
