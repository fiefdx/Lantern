namespace Lantern.Domain;

/// <summary>
/// A connected person (Figure 7). <paramref name="ConnectionId"/> identifies the socket, so the
/// session tables never confuse two people even for a moment. It is not what a room reads, though: a
/// transcript and a member list say who spoke by nickname alone, which is why the room is told when a
/// second of a name joins rather than being left to work out afterwards which one was meant.
/// </summary>
public sealed class User : IEquatable<User>
{
    public User(string connectionId, string nickname, double? hue = null)
    {
        ConnectionId = string.IsNullOrWhiteSpace(connectionId)
            ? throw new ArgumentException("Connection id is required.", nameof(connectionId))
            : connectionId.Trim();

        Nickname = ValidationRules.Normalize(nickname);
        if (Nickname.Length == 0)
        {
            throw new ArgumentException("Nickname is required.", nameof(nickname));
        }

        Hue = hue;
    }

    /// <summary>Stable id of the connection, not of the person.</summary>
    public string ConnectionId { get; }

    public string Nickname { get; }

    /// <summary>
    /// Which slice of the colour wheel this room's host gave them, in degrees. Null means nobody has said -
    /// which is what a peer older than v1.8 leaves, and what every window then falls back to folding out of the
    /// connection id itself.
    /// <para>
    /// The host decides it and everyone is told, because a colour each window worked out for themselves is a
    /// colour each window could get wrong in its own way: windows see the room's membership at different moments,
    /// and an entry already written into a transcript is pixels that cannot follow a re-draw. Told rather than
    /// derived, the disc in the people column and the mark beside the same person's lines are the same colour in
    /// every window, for as long as the room lasts.
    /// </para>
    /// </summary>
    /// <remarks>
    /// Deliberately not part of <see cref="Equals"/>: who a person is does not change because the room gave them
    /// a colour, and <see cref="Room.RemoveMember"/> is handed a <see cref="User"/> that may well not know it.
    /// </remarks>
    public double? Hue { get; }

    /// <summary>The same person, wearing what the room says they are wearing.</summary>
    public User WithHue(double? hue) => new(ConnectionId, Nickname, hue);

    public bool Equals(User? other)
        => other is not null && ConnectionId == other.ConnectionId && Nickname == other.Nickname;

    public override bool Equals(object? obj) => Equals(obj as User);

    public override int GetHashCode() => HashCode.Combine(ConnectionId, Nickname);

    public override string ToString() => Nickname;
}
