using Lantern.Core;
using Lantern.Domain;

namespace Lantern.UI;

/// <summary>
/// The members column divided into the person hosting the room and everybody else, the way
/// <c>docs/ui-design/Chat window — redesign@1x.png</c> writes it: a quiet <c>Host</c> over one row and a quiet
/// <c>Clients</c> over the rest.
/// </summary>
/// <remarks>
/// <b>How a window knows who is hosting.</b> The host holds a connection to its own chat, and that connection is
/// named - <see cref="LocalParticipant.Id"/> is "the id reserved for the host's own window" - and member lists
/// travel with those ids in them. So a client window can tell without being told anything new, and no field had to
/// be added to the wire. On the host's own window the same fact is known directly, which is the second reading
/// allowed below; it is not the same test as the nickname match, because two people in a room can be called the
/// same thing and the room was told so (see <see cref="User"/>).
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

    /// <summary>One row of the column: a group label, or a person.</summary>
    /// <param name="Label">What the row says, which is what a screen reader reads.</param>
    /// <param name="Nickname">The person's name, or <see langword="null"/> for a group label.</param>
    /// <param name="IsGroup">Whether this row is a label rather than a person.</param>
    /// <param name="IsSelf">Whether this row is the person using this window.</param>
    public sealed record Row(string Label, string? Nickname, bool IsGroup, bool IsSelf)
    {
        public override string ToString() => Label;
    }

    /// <summary>Whether a row of the column is one of the two words rather than a person.</summary>
    public static bool IsGroup(object? item) => item is Row { IsGroup: true };

    /// <summary>The rows that are people.</summary>
    public static IReadOnlyList<object> People(IReadOnlyList<object> rows) => rows.Where(row => !IsGroup(row)).ToList();

    /// <summary>The rows that are words.</summary>
    public static IReadOnlyList<object> Labels(IReadOnlyList<object> rows) => rows.Where(IsGroup).ToList();

    /// <summary>Who this window takes to be hosting the room it is looking at.</summary>
    public static bool HostsTheRoom(User member, string localNickname, bool localIsHost)
        => member.ConnectionId == LocalParticipant.Id
        || (localIsHost && member.Nickname == localNickname);

    /// <summary>The rows to put in the column, in the order they are read: the host, then everybody else.</summary>
    public static IReadOnlyList<Row> RowsOf(IChatService service)
    {
        ArgumentNullException.ThrowIfNull(service);

        var members = service.Members;

        var hosting = members.Where(member => HostsTheRoom(member, service.Nickname, service.IsHost)).ToList();
        var clients = members.Where(member => !HostsTheRoom(member, service.Nickname, service.IsHost)).ToList();

        var rows = new List<Row>();

        // A word only over people there are rows for. A "Clients" heading with nothing under it would be the column
        // saying something that is not true, which is worse than not saying it.
        if (hosting.Count > 0)
        {
            rows.Add(new Row(HostLabel, null, IsGroup: true, IsSelf: false));
            rows.AddRange(hosting.Select(member => PersonFor(member, service.Nickname)));
        }

        if (clients.Count > 0)
        {
            rows.Add(new Row(ClientLabel, null, IsGroup: true, IsSelf: false));
            rows.AddRange(clients.Select(member => PersonFor(member, service.Nickname)));
        }

        return rows;
    }

    private static Row PersonFor(User member, string localNickname)
    {
        var self = member.Nickname == localNickname;

        return new Row(self ? $"{member.Nickname} (you)" : member.Nickname, member.Nickname, IsGroup: false, IsSelf: self);
    }
}
