using System.Text.Json;
using System.Text.Json.Serialization;

namespace Lantern.Transport;

/// <summary>
/// The JSON half of a frame: everything about a message except its bulk bytes, which live in
/// <see cref="Frame.Body"/>. Every field is optional because one record covers all twelve frame
/// types — <see cref="Frame"/> factories decide which ones get set, and nothing is ever written
/// when it is null, so a chat line stays tiny.
/// </summary>
public sealed record FrameHeader
{
    /// <summary>Options shared by the codec and the tests.</summary>
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>Which factory methods apply and which fields must be present.</summary>
    [JsonPropertyName("t")]
    public FrameType Type { get; init; }

    /// <summary>
    /// Message id, so a re-delivered frame can be told from a new one. Also the join key between a
    /// FILE_META and the transcript line it announced.
    /// </summary>
    [JsonPropertyName("id")]
    public Guid? Id { get; init; }

    /// <summary>
    /// Which room the frame is about, by identity. This is the field to trust when deciding what a frame
    /// refers to.
    /// </summary>
    [JsonPropertyName("roomId")]
    public Guid? RoomId { get; init; }

    /// <summary>
    /// The room's name as this frame's author knew it, which changes the instant the host renames the room.
    /// Content rather than identity: it travels with messages so a transcript line says where it was
    /// written, and with lists so a packet trace is readable. Absent for frames that precede any room (HELLO).
    /// </summary>
    [JsonPropertyName("room")]
    public string? Room { get; init; }

    /// <summary>Who sent it, or whose nickname is being offered in HELLO.</summary>
    [JsonPropertyName("nick")]
    public string? Nickname { get; init; }

    /// <summary>
    /// Who sent this, by the identity of their connection — the one thing about two people called the same
    /// thing that is not the same. Present on the frames that carry something somebody said
    /// (<c>TEXT</c>, <c>PICTURE</c>, <c>FILE_META</c>), and stamped by the host out of its own view of the
    /// connection, exactly as the nickname beside it is: what a peer writes in this field about itself is
    /// ignored, because a field a sender fills in about itself is a claim and not a fact.
    /// <para>
    /// Absent means the frame came from a build that does not send it, and everything still works: the line
    /// is shown by name, which is what every build did until v1.8. It is decoration on top of the nickname,
    /// never a replacement for it, so no build is ever unable to read a newer one's message.
    /// </para>
    /// </summary>
    [JsonPropertyName("sender")]
    public string? SenderId { get; init; }

    /// <summary>
    /// On the lines a person speaks (<c>TEXT</c>, <c>PICTURE</c>, <c>FILE_META</c>): what that person's host
    /// said they wear, in degrees round the colour wheel, stamped by the host out of the room's own colour table
    /// beside <see cref="SenderId"/> and never read from what arrived.
    /// <para>
    /// Sent because a window that colours an entry has to ask the room, and the room may have stopped knowing:
    /// a person who left is still the person who wrote the line. With the hue on the line, the same entry is the
    /// same colour in every window, including one that arrived after it was written. Absent means an older build
    /// said nothing, and the window folds a colour out of the id as it always did.
    /// </para>
    /// </summary>
    [JsonPropertyName("hue")]
    public double? SenderHue { get; init; }

    /// <summary>
    /// On <c>HELLO_ACK</c>: the id the host has given this connection, which is the id the member lists will
    /// carry it under. Only the host can say this, and a window needs it for one thing — telling which row of
    /// the people column is its own when somebody else in the room answers to the same name.
    /// </summary>
    [JsonPropertyName("you")]
    public string? OwnId { get; init; }

    /// <summary>
    /// What the host prefers to be called, echoed in HELLO_ACK. Discovery hands a client an address;
    /// this is what turns <c>127.0.0.1:43797</c> into a name in the status bar.
    /// </summary>
    [JsonPropertyName("server")]
    public string? ServerName { get; init; }

    /// <summary>Text of a TEXT frame, or of a SYSTEM_NOTICE.</summary>
    [JsonPropertyName("text")]
    public string? Text { get; init; }

    /// <summary>
    /// How <see cref="Text"/> is formatted, run by run (T12.1, v1.7). Absent means plain text, which is what
    /// every message sent before v1.7 is and what an older peer will keep sending; a build that does not know
    /// what this field is ignores it and still gets the whole sentence, which is the entire design.
    /// </summary>
    /// <remarks>
    /// An annotation beside the sentence and never part of it. There is no version of this field that
    /// restates, replaces, or re-encodes <see cref="Text"/>, and no version of <see cref="Text"/> that
    /// carries markup for a receiver to strip.
    /// </remarks>
    [JsonPropertyName("styles")]
    public List<StyleDto>? Styles { get; init; }

    /// <summary>When the message left its author — the transcript shows this, not arrival time.</summary>
    [JsonPropertyName("at")]
    public DateTime? SentAt { get; init; }

    /// <summary>The rooms for ROOM_LIST: each one by identity, with the name it answers to.</summary>
    [JsonPropertyName("rooms")]
    public IReadOnlyList<FrameRoom>? Rooms { get; init; }

    /// <summary>Members for MEMBER_LIST.</summary>
    [JsonPropertyName("members")]
    public IReadOnlyList<FrameMember>? Members { get; init; }

    /// <summary>File name for FILE_META — a name, never a path.</summary>
    [JsonPropertyName("file")]
    public string? FileName { get; init; }

    /// <summary>Total byte count for FILE_META, so the receiver can size a progress bar.</summary>
    [JsonPropertyName("size")]
    public long? SizeBytes { get; init; }

    /// <summary>Ties FILE_META, FILE_CHUNK and FILE_DONE to one another.</summary>
    [JsonPropertyName("transfer")]
    public Guid? TransferId { get; init; }

    /// <summary>Chunk number, starting at zero; lets the receiver notice a gap.</summary>
    [JsonPropertyName("seq")]
    public int? Sequence { get; init; }

    /// <summary>Reason for an ERROR frame.</summary>
    [JsonPropertyName("error")]
    public string? Error { get; init; }

    public string ToJson() => JsonSerializer.Serialize(this, JsonOptions);

    public static FrameHeader FromJson(string json)
        => JsonSerializer.Deserialize<FrameHeader>(json, JsonOptions)
           ?? throw new FrameException("Frame header was empty.");
}

/// <summary>
/// One run of formatting on the wire (T12.1, v1.7): a length, and what that stretch of the sentence looks
/// like. Bold, italic, underline, size and colour are additive fields — each says one thing about the run
/// and none of them rewrites another — and an unknown key inside a run is ignored by leaving the run alone,
/// so a later round can add strike-through without this round throwing away the bold beside it.
/// <para>
/// Keys are one letter because this is a per-message record over a radio. Lengths and not offsets, so no
/// receiver can be handed overlapping spans, gaps, or a list whose order matters. Only what is asked for is
/// sent: a plain run is <c>{"n":10}</c> and nothing else.
/// </para>
/// </summary>
public sealed record StyleDto
{
    /// <summary>Characters this run covers, counted the way the message itself is counted.</summary>
    [JsonPropertyName("n")]
    public int Length { get; init; }

    /// <summary>The stretch is bold. Absent means it is not; the three flags are independent, not a font style.</summary>
    [JsonPropertyName("b")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Bold { get; init; }

    /// <summary>The stretch is italic. Absent means it is not.</summary>
    [JsonPropertyName("i")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Italic { get; init; }

    /// <summary>The stretch is underlined. Absent means it is not.</summary>
    [JsonPropertyName("u")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Underline { get; init; }

    /// <summary><c>#RRGGBB</c>, or absent for "the colour this window already uses".</summary>
    [JsonPropertyName("c")]
    public string? Color { get; init; }

    /// <summary>0 small, 2 large. Absent means normal, so a plain run says nothing about size.</summary>
    [JsonPropertyName("s")]
    public int? Size { get; init; }
}

/// <summary>One entry of a MEMBER_LIST frame.</summary>
/// <summary>
/// One room in a ROOM_LIST: what it is, and what it is called. Both, because this frame is how a side learns
/// the name of a room whose identity it already has - so a rename arrives as the same identity answering to a
/// different name, which is the difference between a room being renamed and a room being replaced.
/// </summary>
public sealed record FrameRoom(Guid Id, string Name);

/// <summary>
/// One member of a MEMBER_LIST: who they are, what they are called, and what the host gave them to wear.
/// The hue travels with the list because the list is where a window learns who is in the room, and a window
/// that learns the two separately paints the room in two colours until the second half arrives. Absent means
/// this host has not said, and the window folds a colour out of the id as it always did.
/// </summary>
public sealed record FrameMember(
    [property: JsonPropertyName("id")] string ConnectionId,
    [property: JsonPropertyName("nick")] string Nickname,
    [property: JsonPropertyName("hue")] double? Hue = null);
