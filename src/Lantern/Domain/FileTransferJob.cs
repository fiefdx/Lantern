namespace Lantern.Domain;

/// <summary>
/// One in-flight file transfer (Figure 7). Drives FILE_META / FILE_CHUNK / FILE_CHUNK frames
/// and reports progress to the UI (F8).
/// </summary>
public sealed class FileTransferJob
{
    private long bytesDone;
    private readonly TaskCompletionSource<bool> finished = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public FileTransferJob(string fileName, long sizeBytes, Guid? id = null, string? senderNickname = null, string? roomName = null, Guid? messageId = null, Guid roomId = default, string? senderId = null, double? senderHue = null)
    {
        FileName = Path.GetFileName(string.IsNullOrWhiteSpace(fileName)
            ? throw new ArgumentException("File name is required.", nameof(fileName))
            : fileName);

        if (sizeBytes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sizeBytes));
        }

        SizeBytes = sizeBytes;
        Id = id ?? Guid.NewGuid();

        // FILE_META carries two ids: one for the transfer and one for the line in the transcript. They are
        // different things - the line is what a person sees, the transfer is the bytes behind it - and every
        // window in the room has to agree on both, so the sender mints them once and the frame carries them.
        MessageId = messageId ?? Guid.NewGuid();
        SenderNickname = senderNickname ?? string.Empty;
        SenderId = senderId;
        SenderHue = senderHue;
        RoomName = roomName ?? string.Empty;
        RoomId = roomId;
        Cancel = new CancellationTokenSource();
    }

    public Guid Id { get; }

    /// <summary>Id of the transcript entry this transfer announces, as it appears in every window (F8).</summary>
    public Guid MessageId { get; }

    /// <summary>File name only — never a full path from the peer.</summary>
    public string FileName { get; }

    public long SizeBytes { get; }

    public string SenderNickname { get; }

    /// <summary>
    /// Which connection the file is coming in on, when this side was told: the sender's own id on the way out,
    /// and what the host said it was on the way in - never a guess from the name beside it, which is the one thing
    /// about a sender that two people can share. Null says nobody claimed it, which is what a build older than
    /// v1.8 leaves every card.
    /// </summary>
    public string? SenderId { get; }

    /// <summary>
    /// What the sender's host said they wear, in degrees, arriving beside <see cref="SenderId"/> on the
    /// announcement. The card is painted that colour rather than a colour looked up in the room, because a file
    /// can be announced about somebody the room no longer contains.
    /// </summary>
    public double? SenderHue { get; }

    public string RoomName { get; }

    /// <summary>
    /// Which room this file is being sent to, by identity - which is what the wire has to say, because the
    /// name only says what the room is called at the moment. Zero when the job describes a file arriving from
    /// elsewhere, where the room it belongs to is whatever this side is standing in.
    /// </summary>
    public Guid RoomId { get; }

    /// <summary>Set by the owner so progress can be marshaled to the UI thread.</summary>
    public IProgress<double>? Progress { get; set; }

    public CancellationTokenSource Cancel { get; }

    public CancellationToken CancellationToken => Cancel.Token;

    public long BytesDone
    {
        get => Interlocked.Read(ref bytesDone);
        private set => Interlocked.Exchange(ref bytesDone, value);
    }

    /// <summary>0..1; always 1 for a zero-length file, which is complete before it starts.</summary>
    public double Fraction
        => SizeBytes == 0 ? 1 : Math.Clamp((double)BytesDone / SizeBytes, 0, 1);

    public bool IsComplete => BytesDone >= SizeBytes;

    /// <summary>
    /// Completes when the transfer is over, however it ended - whole, stopped, or refused. Whoever is
    /// moving the bytes calls <see cref="Finish"/>; everybody else waits on this rather than guessing from
    /// the progress bar, which cannot tell "finished" from "stuck at the same number".
    /// </summary>
    public Task Finished => finished.Task;

    /// <summary>Adds bytes and pushes the new fraction through <see cref="Progress"/>.</summary>
    public void AddBytes(int count)
    {
        if (count < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count));
        }

        BytesDone = Math.Min(SizeBytes, BytesDone + count);
        Progress?.Report(Fraction);
    }

    /// <summary>
    /// Marks the transfer over. Called by whoever is moving the bytes - a client's send loop, the host's
    /// pump, a receiver that has saved or lost the file - and safe to call twice.
    /// </summary>
    internal void Finish() => finished.TrySetResult(true);

    public void CancelTransfer()
    {
        if (!Cancel.IsCancellationRequested)
        {
            Cancel.Cancel();
        }
    }

    public override string ToString() => $"{FileName} {Fraction:P0}";
}
