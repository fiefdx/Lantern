namespace Lantern.Domain;

/// <summary>
/// A server-generated notice, e.g. “Cara - join this chat” (F11).
/// </summary>
public sealed class SystemMessage : Message
{
    public const string JoinSuffix = "join this chat";
    public const string LeaveSuffix = "left this chat";
    public const string KickSuffix = "was removed from this chat";

    public SystemMessage(string roomName, string body, DateTime? sentAt = null, Guid? id = null)
        : base(string.Empty, roomName, MessageKind.JOIN_LEAVE_NOTICE, sentAt, id)
        => Body = body ?? string.Empty;

    public string Body { get; }

    public override string Preview => Body;

    /// <summary>“Cara - join this chat”, matching the wireframe wording.</summary>
    public static SystemMessage Join(string roomName, string nickname)
        => new(roomName, JoinBody(nickname));

    public static SystemMessage Leave(string roomName, string nickname)
        => new(roomName, LeaveBody(nickname));

    public static SystemMessage Kick(string roomName, string nickname)
        => new(roomName, KickBody(nickname));

    /// <summary>
    /// Said when somebody joins a room that already holds that name. Not a refusal - a nickname is chosen
    /// once, on the way in, and there is no way to change it from inside a room, so turning somebody away
    /// for it would leave them outside with nothing they could do. The room is told instead, because two
    /// lines from "Alex" mean two different people and only the room knows it.
    /// </summary>
    public static SystemMessage NameShared(string roomName, string nickname, int howMany)
        => new(roomName, NameSharedBody(nickname, howMany));

    // The wording is needed on its own as well: a SYSTEM_NOTICE frame carries the text, not an
    // object, and the server builds those frames straight from a member list.
    public static string JoinBody(string nickname) => $"{nickname} - {JoinSuffix}";

    public static string LeaveBody(string nickname) => $"{nickname} - {LeaveSuffix}";

    public static string KickBody(string nickname) => $"{nickname} - {KickSuffix}";

    public static string NameSharedBody(string nickname, int howMany)
        => NameSharedBody(nickname, howMany, null);

    /// <summary>
    /// The same sentence, with the tags the room will use to tell them apart written beside it — <c>cara - there
    /// are 2 people in this room called cara (3f9c, 9b10)</c>.
    /// </summary>
    /// <remarks>
    /// Without them the notice announces a problem and leaves the window to invent its own answer to it, so the
    /// sentence and the people column would be saying different things about the same two people. With them, the
    /// room is told in the same words it is about to see: the notice is where a person learns what the tag beside
    /// that name means.
    /// </remarks>
    /// <param name="tags">Each namesake's tag, in any order; nothing is said about tags when there are none.</param>
    public static string NameSharedBody(string nickname, int howMany, IEnumerable<string>? tags)
    {
        var which = tags?.Where(tag => !string.IsNullOrWhiteSpace(tag)).Distinct().OrderBy(tag => tag, StringComparer.Ordinal).ToList() is { Count: > 0 } list
            ? $" ({string.Join(", ", list)})"
            : string.Empty;

        return $"{nickname} - there are {howMany} people in this room called {nickname}{which}";
    }
}
