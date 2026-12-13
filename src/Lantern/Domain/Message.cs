namespace Lantern.Domain;

/// <summary>
/// Base class for everything that shows up in a room's transcript (Figure 7).
/// Immutable value semantics: a message is created once and then only moved around.
/// </summary>
public abstract class Message
{
    /// <param name="sentAt">Defaults to now.</param>
    /// <param name="id">
    /// Defaults to a new Guid. The wire layer passes the id that arrived in the frame, so the
    /// message a receiver shows is the same message the sender sent — which is what makes a
    /// duplicate frame recognisable.
    /// </param>
    protected Message(string senderNickname, string roomName, MessageKind kind, DateTime? sentAt = null, Guid? id = null)
    {
        Id = id ?? Guid.NewGuid();
        SenderNickname = senderNickname ?? string.Empty;
        RoomName = roomName ?? string.Empty;
        Kind = kind;
        SentAt = sentAt ?? DateTime.Now;
    }

    /// <summary>Globally unique; also used to de-duplicate re-delivered frames.</summary>
    public Guid Id { get; }

    /// <summary>Who typed it. Empty for server-generated notices.</summary>
    public string SenderNickname { get; }

    /// <summary>
    /// Who typed it, by the identity of the connection they typed it on — which is what tells two people of the
    /// same name apart, where the nickname beside it cannot. Set by whoever <em>sends</em> the message, from the
    /// server's own view of the connection; read back out of the frame by whoever receives it.
    /// <para>
    /// Null means the message does not know, which is the ordinary answer for a notice, for a message built
    /// locally before it was sent, and for anything that arrived from a build older than v1.8. Everything that
    /// shows a sender works from the nickname and treats this as the extra it is: a window never needs it, it
    /// only reads better when it has it.
    /// </para>
    /// </summary>
    public string? SenderId { get; init; }

    /// <summary>
    /// What this person's host said they wear: degrees round the colour wheel, stamped by the host when it
    /// relays the line, beside <see cref="SenderId"/> and on the same terms - never taken from the frame that
    /// arrived, and null when nobody has said (a notice, a peer older than v1.8).
    /// <para>
    /// An entry is painted from this in preference to a colour looked up in the room, because the room may have
    /// stopped knowing: somebody who left is still the person who wrote the line, and the mark beside their
    /// words is what they were wearing when they wrote them. It is also what makes the same line the same colour
    /// in every window it arrives in, including windows that joined after it was written.
    /// </para>
    /// </summary>
    public double? SenderHue { get; init; }

    /// <summary>
    /// The same entry, attributed to this connection. A copy, like everything else that changes a message:
    /// a message that has been sent is a fact, and correcting who said it is not something the fact does to
    /// itself.
    /// </summary>
    /// <remarks>
    /// For the one place that needs it: a service that receives a line from a person and knows which
    /// connection they are on, where the line itself did not arrive saying so. It is not for deciding who said
    /// something on behalf of somebody who did not say it — which is why it is not offered for a notice, and
    /// why nothing calls it when the message already knows.
    /// </remarks>
    public virtual Message WithSenderId(string? senderId) => this;

    /// <summary>When it left the sender.</summary>
    public DateTime SentAt { get; }

    /// <summary>The room it belongs to; carried along so one frame is self-describing.</summary>
    public string RoomName { get; }

    /// <summary>Discriminator, so the wire layer can rebuild the right subclass.</summary>
    public MessageKind Kind { get; }

    /// <summary>Single-line text used for the transcript and for tests.</summary>
    public abstract string Preview { get; }

    public override string ToString() => $"{SentAt:HH:mm:ss} {SenderNickname}: {Preview}";
}
