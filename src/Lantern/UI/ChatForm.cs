using System.Drawing.Drawing2D;
using Lantern.Core;
using Lantern.Domain;

namespace Lantern.UI;

/// <summary>
/// The window both roles share (Figures 3 and 4): rooms on the left, transcript in the middle,
/// members on the right, message box along the bottom.
/// <para>
/// Nothing here knows where the data comes from: every room, member and message is read from
/// <see cref="Service"/> and every change is pushed back through it. That is what lets the same
/// window run on the in-memory <see cref="FakeChatService"/> today and on the real chat engine
/// later — the UI never talks to the transport.
/// </para>
/// Roles differ only in which buttons the subclass drops into <see cref="pnlRoomActions"/>.
/// </summary>
/// <remarks>
/// Concrete rather than abstract, and only because the Windows Forms designer has to construct a class to
/// draw it: the shared layout - the transcript, the room list, the status bar, most of both windows - lives
/// in this file, and an abstract base is a file design view can never open. The constructor that takes a
/// chat is still <c>protected</c>, so this is one word of openness and no more: nobody outside a subclass can
/// build a chat window around a chat, and <see cref="DesignTime"/> keeps the remaining door for the designer.
/// </remarks>
public partial class ChatForm : Form
{
    /// <summary>
    /// True while the room list is being rebuilt, so the rebuild does not read as a click. This is load
    /// bearing: the moment the selection is put back, the list says “this room was chosen”, and choosing a
    /// room is a request to the service, which answers with another room list. See <see cref="ShowRooms"/>.
    /// </summary>
    private bool syncing;

    /// <summary>A room list arrived while the list was already being rebuilt, so one more pass is owed.</summary>
    private bool roomsRefreshPending;

    /// <summary>
    /// The room a join is on its way to, while it is on its way. The list is highlighted for this rather than
    /// for <see cref="CurrentRoom"/> during a switch, because the person has already chosen and a room list
    /// that arrives in the middle of the join must not put the highlight back where they came from.
    /// </summary>
    private Guid? enteringRoomId;

    /// <summary>Which join <see cref="enteringRoomId"/> belongs to, so an older answer that arrives late loses.</summary>
    private Guid enteringToken;

    /// <summary>
    /// How many times one room list may cause the list to be redrawn. Not a magic number: it is “several more
    /// times than anybody will change the rooms while we are drawing”. Reaching it means something is handing
    /// this window room lists faster than it can draw them, which is the loop this guard exists to stop.
    /// </summary>
    private const int MaxRoomRepaints = 8;

    private bool busy;

    /// <summary>
    /// Which picture, if any, is written where in the transcript (F7), as character positions.
    /// <para>
    /// Positions rather than line text because an entry is no longer one line (F13): it is a headline, the
    /// message under it and, for a photo, the thumbnail under that - three lines, only one of which names the
    /// file, and the headline is the same text for every message that minute from that sender. The double click
    /// knows the character under the caret and nothing else, so that is what an entry is keyed by. Positions
    /// also survive word wrap, which line numbers do not: the same text gets more lines when the window gets
    /// narrower, and a transcript that opened the wrong photo after somebody resized the window would be a
    /// transcript that opened the wrong photo.
    /// </para>
    /// Rebuilt whenever the transcript is redrawn.
    /// </summary>
    private readonly List<PictureSpan> pictures = new();

    /// <summary>Where each file's entry was written, for the same reason pictures are tracked: a right click has to know what it landed on.</summary>
    private readonly List<FileSpan> files = new();

    /// <param name="Cell">Where the card's own character sits, or -1 when the card could not be drawn.</param>
    /// <param name="Across">How many pixels wide the card was drawn, before the control scales it for the screen.</param>
    /// <param name="Down">How many pixels tall it was drawn.</param>
    /// <remarks>
    /// The card carries a download button, and a button that cannot be pointed at is a picture. A text control
    /// knows the card as one character, so the only way to answer "was that click on the button" is to remember
    /// where the button was drawn - which is knowable once, when the card is made.
    /// </remarks>
    private sealed record FileSpan(int Start, int End, FileMessage File, int Cell, int Across, int Down);

    /// <summary>
    /// Every transfer this window has seen, either way, by id.
    /// <para>
    /// The progress bar belongs to whichever file is furthest ahead and forgets the others; a transcript entry
    /// does not forget, and outlives the bar. So the entry keeps its own handle on the job - which is what makes
    /// "save that file to my folder" work ten minutes after it arrived, or while a second file is using the bar.
    /// </para>
    /// </summary>
    private readonly Dictionary<Guid, FileTransferJob> transfers = [];

    /// <summary>
    /// Where each file this window received has already been written, by transfer id.
    /// <para>
    /// Without it, saving the same entry twice writes the file twice and says “saved” twice, and asking for a
    /// file that was declined writes nothing and says nothing. Both of those are the window being quiet about a
    /// thing the person can only discover by looking in the folder.
    /// </para>
    /// </summary>
    private readonly Dictionary<Guid, string> savedTo = [];

    /// <summary>
    /// Where each file this window sent came from, by transfer id.
    /// </summary>
    /// <remarks>
    /// Sending reads a file in chunks and keeps no copy of its own, so this path is the only place on this machine
    /// where those bytes still are - which is what makes saving a copy of one's own entry something the window can
    /// actually do rather than an offer it has to keep quiet about (v1.3.1).
    /// </remarks>
    private readonly Dictionary<Guid, string> sentFrom = [];

    /// <summary>One picture message, and the span of transcript it occupies: from its first character to just past its last.</summary>
    /// <summary>
    /// Where an entry was written, and where its thumbnail went.
    /// </summary>
    /// <remarks>
    /// <see cref="Cell"/> is the picture's own character, or -1 when there was no picture to write; <see cref="Across"/>
    /// and <see cref="Down"/> are the box that character's picture was asked to fill. The transcript answers "what is
    /// under this click" in characters, and a photograph is not answerable in characters - see <see cref="PictureAtPixel"/>.
    /// </remarks>
    private sealed record PictureSpan(int Start, int End, PictureMessage Picture, int Cell, int Across, int Down);

    /// <summary>
    /// The picture windows this window has open (F14). One per picture, so looking at the same photo twice
    /// brings back the window that is already there instead of stacking another copy of it.
    /// </summary>
    private readonly List<PictureViewerForm> viewers = new();

    /// <summary>
    /// The picture windows this window has open. They belong to this window: closing it closes them, and a
    /// person who closes the room a photo was sent in should not be left holding the photo.
    /// </summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<PictureViewerForm> OpenPictures => viewers;

    /// <summary>How many characters of transcript this window has written - where the next entry will start.</summary>
    private int TranscriptEnd => rtbChat.TextLength;

    /// <summary>Takes the caret away from a box that has no use for one (see <see cref="SetUp"/>).</summary>
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool HideCaret(IntPtr hWnd);

    /// <summary>
    /// The window as the design surface builds it: over a chat that talks to nothing, because the designer has
    /// no chat to give it and still has to draw a room list, a member list and a transcript to put controls
    /// among. Anywhere else this throws - see <see cref="DesignTime"/>.
    /// </summary>
    /// <remarks>
    /// It calls <c>InitializeComponent</c> itself rather than chaining to the other constructor, and so does
    /// every window in this project: the designer looks for that call in the constructor it uses, and a design
    /// surface assembled by a different route is a surface that lies about the window. Both constructors then
    /// hand over to <see cref="SetUp"/>, so the window being drawn and the window being used are the same
    /// window down to the last status-bar word.
    /// </remarks>
    public ChatForm()
    {
        Service = DesignTime.ChatService(isHost: true, nameof(ChatForm));

        InitializeComponent();

        SetUp();
    }

    protected ChatForm(IChatService service)
    {
        ArgumentNullException.ThrowIfNull(service);
        Service = service;

        InitializeComponent();

        SetUp();
    }

    /// <summary>
    /// What the window does once it has controls and a chat: the state it opens in said out loud, the service's
    /// news relayed on to this thread, and the three lists filled. Every constructor comes here.
    /// </summary>
    private void SetUp()
    {
        // The lantern in the corner. Every window asks for it once, in the constructor path it shares with its
        // design-surface twin, and says nothing when this machine was not given the picture - see AppIcon for why
        // it is a file beside the program rather than a resource inside it, and why the executable needs its own
        // copy of the same picture for the taskbar and Explorer to show at all.
        AppIcon.Apply(this);

        // The frame, the caption, the buttons, dragging, resizing, snapping, maximising without covering the
        // taskbar: all of it is Windows' again.
        //
        // This window drew its own title band for a while, because the figure asked for the program's name and its
        // role in colour and no version of Windows colours one word of a caption - the story, and what a borderless
        // window then owes its edges, is in docs/notes/a-frame-is-an-answer.md. The band is gone and the role is
        // said in the caption instead: "Lantern - Host" and "Lantern - Client", which are what the taskbar, an
        // Alt+Tab list and a screen reader read anyway.
        FormBorderStyle = FormBorderStyle.Sizable;

        // The bold face of the room rail is made the first time a row is drawn, so it is handed back here rather
        // than in the designer's Dispose, which knows nothing about it.
        FormClosed += (_, _) =>
        {
            roomsBoldFace?.Dispose();
            membersBoldFace?.Dispose();
            namesFace?.Dispose();
            cardNameFace?.Dispose();
            cardNoteFace?.Dispose();
        };

        // How long a message may be is said here rather than left to the control. A RichTextBox does not hold a
        // text box to its <c>MaxLength</c> - it accepts what it is handed anyway - and it counts UTF-16 units, which
        // is not the ruler this program's limit is measured in: a face is one character and two units (v1.4). So
        // the limit is applied to what arrived, in the units that matter, with a word said about what did not fit.
        // A read box does not get a caret. RichEdit shows one whenever the box takes focus or its selection
        // moves - which is what a click does - and a blinking line waiting for text that can never be typed in a
        // transcript answers nothing. What it does answer is a question nobody asked: the caret says where the next
        // character would go, and there is no next character here. RichEdit is not a control that can be told not
        // to make one, so the caret is taken away again after each of the things that bring it out. The box below,
        // where words are typed, keeps its own.
        rtbChat.MouseDown += (_, _) => HideCaret(rtbChat.Handle);
        rtbChat.MouseUp += (_, _) => HideCaret(rtbChat.Handle);
        rtbChat.SelectionChanged += (_, _) => HideCaret(rtbChat.Handle);
        rtbChat.Enter += (_, _) => HideCaret(rtbChat.Handle);
        rtbChat.KeyDown += (_, _) => HideCaret(rtbChat.Handle);

        rtbChat.MouseDown += RtbChat_MouseDown;
        rtbChat.MouseMove += RtbChat_MouseMove;
        rtbChat.MouseLeave += (_, _) => rtbChat.Cursor = Cursors.IBeam;

        txtMessage.TextChanged += (_, _) => EnforceLength();
        txtMessage.SelectionChanged += (_, _) => ShowToolStates();
        txtMessage.PasteRequested += (_, _) => PastePlain(ClippedText);

        SetUpFormatMenus();
        StyleComposerTools();
        ShowToolPictures();

        // The state this window opens in, said out loud rather than left to be inferred from a room list that
        // happens to be filled in. Scenario 1 asks for these words in the host's bar; the startup scenario
        // asks the bar to report the connection state. Said here, after the service has been started and its
        // news relayed, so that it is what a person reads when they look up.
        SetStatus(Service.IsHost ? ServerOnlineState : ConnectedState);
        WearStatusMark(up: true);

        // The mark is a picture, and a picture does not follow the form when it moves to a screen of a different
        // resolution: it is drawn again for the one it is standing on now.
        DpiChanged += (_, _) => WearStatusMark(statusMarkUp);

        BindService();
        ShowRooms();
        ShowMembers();
        ShowTranscript(); // no room entered yet: Send, Share and the box all start disabled
    }

    /// <summary>
    /// Everything this window knows about rooms, members and traffic. Both constructors fill it before the
    /// controls are built, so it is never missing and never changed afterwards.
    /// </summary>
    protected IChatService Service { get; private set; }

    /// <summary>The room this window is in, or <see langword="null"/> when none is selected.</summary>
    protected Room? CurrentRoom { get; private set; }

    /// <summary>The highlighted room in the list, whether or not it has been entered.</summary>
    protected Room? SelectedRoom => (lstRooms.SelectedItem as RoomRow)?.Room;

    // ------------------------------------------------------------- plumbing

    private void BindService()
    {
        Service.MessageReceived += (_, message) => OnUi(() => ShowIncoming(message));
        Service.RoomsChanged += (_, _) => OnUi(ShowRooms);
        Service.MembersChanged += (_, _) => OnUi(ShowMembers);
        Service.StatusChanged += (_, status) => OnUi(() => SetStatus(status));
        Service.IncomingFile += (_, job) => OnUi(() => OfferFile(job));
        Service.ConnectionLost += (_, error) => OnUi(() => OnConnectionLost(error));
    }

    /// <summary>Runs <paramref name="action"/> on the UI thread, dropping it if the window is closing.</summary>
    private void OnUi(Action action)
    {
        if (IsDisposed || Disposing)
        {
            return;
        }

        try
        {
            // Before the window has a handle there is nothing to marshal on to: the form was built
            // on this very thread, so run it here.
            if (IsHandleCreated && InvokeRequired)
            {
                BeginInvoke(action);
            }
            else
            {
                action();
            }
        }
        catch (ObjectDisposedException)
        {
            // The window went away while the event was in flight.
        }
    }

    /// <summary>
    /// F10: gives this window something to make a noise with.
    /// <para>
    /// Nothing is attached by default, and the window itself never builds one: the place that composes the
    /// program is the place that knows whether this is a person's desktop or a test runner with four hundred
    /// windows in it, and a noise is not something to decide on somebody else's behalf.
    /// </para>
    /// </summary>
    public void AttachSounds(SoundNotifier sounds)
    {
        ArgumentNullException.ThrowIfNull(sounds);

        if (noises is not null)
        {
            throw new InvalidOperationException("This window already makes a noise.");
        }

        noises = sounds;
        Service.MessageReceived += (_, message) => OnUi(() => noises.MessageArrived(message));

        // The one time a window is allowed to complain about its own noise. Every failure inside the notifier is
        // swallowed on purpose - a chat message must not fail because of a sound card - which is correct for the
        // message and hopeless for the person sitting in front of "it does not make a sound". So the reason
        // surfaces here, once, in the bar this window already uses for answering.
        sounds.CouldNotPlay += reason => OnUi(() => SetStatus($"no sound: {reason}"));
    }

    /// <summary>A service call refuses something the user asked for (duplicate name, over-long message).</summary>
    protected void SetStatus(string message)
        => lblStatus.Text = message.Length == 0 ? "Status: idle" : $"Status: {message}";

    /// <summary>
    /// The dot at the head of the status line, worn in the colour the state is in: the connected colour while the
    /// chat is up, the offline colour once the link is gone.
    /// <para>
    /// The mark is the same one the start window's bar wears, for the same reason - a line that begins with a shape
    /// can be read out of the corner of the eye, and the bar is where this program explains itself. It is drawn
    /// rather than stored, and redrawn for this window's resolution, because WinForms does not scale an image when
    /// it scales a form. What it must not do is contradict the words beside it: a blue dot next to "connection
    /// lost" is a bar saying two things.
    /// </para>
    /// </summary>
    private void WearStatusMark(bool up)
    {
        statusMarkUp = up;

        var pixels = Math.Max(6, (int)Math.Round(StatusMark * (DeviceDpi / 96d)));

        var drawn = ToolIcons.Dot(pixels, up ? Palette.StatusConnected : Palette.StatusOffline);

        statusMark?.Dispose();
        statusMark = drawn;
        lblStatus.Image = drawn;
    }

    /// <summary>The mark this window owns, so that re-wearing it can hand back the one it replaced.</summary>
    private Image? statusMark;

    /// <summary>Which state the mark is currently worn in, for the next time it has to be drawn again.</summary>
    private bool statusMarkUp = true;

    /// <summary>How wide the status dot is at 96 dpi - the same eight dots the start window's bar wears.</summary>
    private const int StatusMark = 8;

    /// <summary>
    /// The states a window can be in, in the words the scenario list and the figure use for them: scenario 1
    /// asks for “server online” in the host's bar, and the startup scenario asks the bar to report the
    /// connection state. There is deliberately no “reconnecting”: Lantern does not dial anybody back on its
    /// own (M4, and <c>ConnectionLifecycleTests</c>), so the bar says the meeting is over instead of
    /// promising an attempt that is not going to happen.
    /// </summary>
    protected const string ServerOnlineState = "server online";
    protected const string ConnectedState = "connected";
    protected const string ConnectionLostState = "connection lost";

    /// <summary>
    /// What the status bar says. Readable from outside because it is the only place this program explains
    /// itself — and because a window that has stepped aside on its own no longer has a control tree to
    /// look through.
    /// </summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string StatusText => lblStatus.Text ?? string.Empty;

    /// <summary>
    /// Runs a service call with Send and Share greyed out, and reports a refusal in the status bar
    /// instead of letting it reach the message loop.
    /// </summary>
    protected async Task RunAsync(Func<Task> call)
    {
        SetBusy(true);
        try
        {
            await call();
        }
        catch (InvalidOperationException ex)
        {
            SetStatus(ex.Message);
        }
        catch (Exception ex)
        {
            SetStatus($"failed: {ex.Message}");
        }
        finally
        {
            SetBusy(false);
        }
    }

    /// <summary>Grey out Send and Share while an operation is in flight.</summary>
    protected bool IsBusy => busy;

    private void SetBusy(bool value)
    {
        busy = value;
        btnSend.Enabled = !value && CurrentRoom is not null;
        btnShare.Enabled = !value && CurrentRoom is not null;
        btnEmoji.Enabled = !value && CurrentRoom is not null;

        foreach (var tool in Tools)
        {
            tool.Enabled = !value && CurrentRoom is not null;
        }

        UseWaitCursor = value;
    }

    // ----------------------------------------------------------- room list

    /// <summary>
    /// Rebuilds the room list from the service, keeping the window pointed at the room it is actually in.
    /// </summary>
    /// <remarks>
    /// All of it happens inside the <see cref="syncing"/> guard, and that is not tidiness. Putting the
    /// selection back is a change to the list like any other, so it raises the same event a click does - and
    /// that event means “the person asked for this room”. A room list from the service is therefore not a
    /// request to redraw but a request to join, and joining a room makes the service send another room list.
    /// With the highlight sitting on a room this window had not got into, every list re-knocked on that door:
    /// join, list, join, list. When the news arrived on the window's own thread - which is how the host's own
    /// window gets it, in process, before the join has even returned - each turn stacked on the last until the
    /// process died of a stack overflow on the line that restores the selection.
    /// <para>
    /// Two things keep that impossible now: nothing outside the guard raises the selection, and the list is
    /// anchored on <see cref="CurrentRoom"/> rather than on whatever was highlighted, so it cannot hold a
    /// highlight the window has no intention of honouring.
    /// </para>
    /// </remarks>
    private void ShowRooms()
    {
        if (syncing)
        {
            // A room list while a redraw is in hand. Take a note of it and get out; nesting one redraw inside
            // another is exactly the shape that used to grow the stack.
            roomsRefreshPending = true;
            return;
        }

        syncing = true;
        var passes = 0;
        try
        {
            do
            {
                roomsRefreshPending = false;
                passes++;
                RepaintRooms();
            }
            while (roomsRefreshPending && passes < MaxRoomRepaints);
        }
        finally
        {
            syncing = false;
            roomsRefreshPending = false;
        }
    }

    /// <summary>
    /// Draws the current rooms and puts the highlight on the room this window is in - or on the one it is on
    /// its way to, while a join is in the air.
    /// </summary>
    /// <remarks>
    /// Every decision in here is made on <see cref="Room.Id"/>. The name would have done the same for a
    /// window on its own, and nothing else: a rename hands out a new <see cref="Room"/> for the same room,
    /// and a window that had been remembering names was left holding a room nobody could find again - which
    /// is what a rename used to do to everybody standing in one, transcript included.
    /// </remarks>
    private void RepaintRooms()
    {
        var listed = Service.Rooms.ToArray();

        // Follow the room across its own rename. Holding the old object would mean a transcript that nothing
        // else in the program writes to any more, and a window that stops changing after it has been renamed.
        if (CurrentRoom is { } standing && listed.FirstOrDefault(r => r.Id == standing.Id) is { } stillThere && !ReferenceEquals(stillThere, standing))
        {
            CurrentRoom = stillThere;
        }

        var wanted = enteringRoomId ?? CurrentRoom?.Id;

        lstRooms.BeginUpdate();
        lstRooms.Items.Clear();

        foreach (var room in listed)
        {
            lstRooms.Items.Add(new RoomRow(room));
        }

        lstRooms.EndUpdate();

        var index = wanted is null ? -1 : RowOf(wanted.Value);

        if (index >= 0)
        {
            lstRooms.SelectedIndex = index;
        }
        else if (CurrentRoom is not null && !listed.Any(r => r.Id == CurrentRoom.Id))
        {
            // The room we were in disappeared (the host deleted it). Only that counts: a room this window
            // was never in going away is somebody else's news.
            LeaveRoom(announce: false);
        }
    }

    /// <summary>
    /// Which row shows a room, by identity. The name is not consulted: while a rename is arriving two rows can
    /// carry the same name, and only one of them is the room.
    /// </summary>
    private int RowOf(Guid roomId)
    {
        for (var i = 0; i < lstRooms.Items.Count; i++)
        {
            if (lstRooms.Items[i] is RoomRow row && row.Room.Id == roomId)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// One row of the room list. It holds the room rather than its name because everything done to a room -
    /// entered, renamed, deleted - has to be done to <em>that</em> room, and a name is the one thing about a
    /// room that is not stable. The name is still what the row says out loud.
    /// </summary>
    protected sealed record RoomRow(Room Room)
    {
        public override string ToString() => Room.Name;
    }

    // ------------------------------------------------------------------ the room rail
    //
    // The mockup draws the left column as a Midnight rail with the chosen room a rounded Harbor band, a mark at
    // its left edge and its name in white bold. Windows will paint the list for us if we let it, and what it
    // paints is a square system-blue box behind the words of the selected row - a box that means "this row has
    // the keyboard", which is not the same fact as "this is the room you are in" and is not even the same colour.
    // So the rows are drawn here, from the palette, and the meaning of the band is decided rather than inherited.

    /// <summary>How far a row's band is kept in from the edge of the rail, on both sides.</summary>
    private const int RailGutter = 6;

    /// <summary>How round the corners of a row's band are.</summary>
    private const int RailCorner = 6;

    /// <summary>
    /// The bold face the chosen room's name is written in. Made once, because a paint pass runs over every row
    /// whenever the list moves and a font per row would be a handle per row; handed back when the window closes.
    /// </summary>
    private Font? roomsBoldFace;

    private Font RoomsBoldFace()
        => roomsBoldFace ??= new Font(lstRooms.Font, FontStyle.Bold);

    /// <summary>One row of the rail. See the note above for why this is painted rather than inherited.</summary>
    private void LstRooms_DrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || lstRooms.Items[e.Index] is not RoomRow row)
        {
            // A row that is not on the list - a measure pass, or a list mid-refresh. Drawing nothing is the
            // honest answer; drawing the row above's name again is how a deleted room stays on screen.
            return;
        }

        var chosen = (e.State & DrawItemState.Selected) != 0;
        var graphics = e.Graphics;

        var band = new Rectangle(
            e.Bounds.Left + RailGutter,
            e.Bounds.Top + 2,
            e.Bounds.Width - (2 * RailGutter),
            e.Bounds.Height - 4);

        if (chosen)
        {
            var smoothing = graphics.SmoothingMode;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            using var bandShape = RoundedBand(band, RailCorner);
            using var ink = new SolidBrush(Palette.SelectedOnDark);
            graphics.FillPath(ink, bandShape);

            graphics.SmoothingMode = smoothing;
        }

        // The mark that says "this is a room". On the chosen row it is the accent, and the accent is only the
        // accent because it is used once or twice in a window.
        var mark = new Rectangle(band.Left + 8, band.Top, 12, band.Height);

        TextRenderer.DrawText(
            graphics,
            "#",
            lstRooms.Font,
            mark,
            chosen ? Palette.LanternAmber : Palette.Quiet,
            Color.Transparent,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        var words = new Rectangle(mark.Right + 4, band.Top, band.Right - mark.Right - 10, band.Height);

        TextRenderer.DrawText(
            graphics,
            row.Room.Name,
            chosen ? RoomsBoldFace() : lstRooms.Font,
            words,
            chosen ? Color.White : Palette.OnDark,
            Color.Transparent,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        if (lstRooms.Focused)
        {
            // Where the keyboard is is a separate fact from which room you are in. The mockup does not draw it,
            // but a person tabbing along the rail has to be able to see where they are.
            ControlPaint.DrawFocusRectangle(graphics, band);
        }
    }

    // ------------------------------------------------------------ the people in the room
    //
    // The mockup gives every member a disc with their initial, their name, and something on the right that says how
    // they are doing. A ListBox row is a string, so none of that can be inherited; it is painted here, the same way
    // the rail is painted.
    //
    // Two things the mockup shows that this program is not told, and so does not draw: a member who is "Offline"
    // (the member list is the list of people connected to the room, so somebody who is not connected has no row to
    // grey out), and the split into a "Host" group and a "Clients" group with an amber HOST against one of them -
    // nothing on the link says which participant owns the server, and drawing it only in the host's own window would
    // make the two windows of one room look like two different rooms.

    /// <summary>The disc beside a name: big enough to be a person, small enough for a 164 px column.</summary>
    private const int MemberDisc = PersonMark.Size;

    /// <summary>
    /// How far in from the column's edge a row's content starts. It is one number because it is one alignment: the
    /// disc of every person and the two words that divide the column start at the same dot. Set as the disc's inset,
    /// a heading centred by its own text layout drifts several dots right of the people it introduces.
    /// </summary>
    private const int MemberInset = 8;

    /// <summary>A dot for "this person is here", which is the ordinary state and needs no words.</summary>
    private const int MemberDot = 7;

    private Font? membersBoldFace;

    private Font MembersBoldFace()
        => membersBoldFace ??= new Font(lstMembers.Font, FontStyle.Bold);

    private void LstMembers_DrawItem(object? sender, DrawItemEventArgs e)
    {
        var entry = e.Index >= 0 && e.Index < lstMembers.Items.Count ? lstMembers.Items[e.Index] : null;

        if (entry is not MemberGroups.Row person)
        {
            // A measure pass, or a list mid-refresh. Nothing to draw, and drawing the row above's name again is how
            // a member who left would keep their seat.
            return;
        }

        var graphics = e.Graphics;
        var row = e.Bounds;
        var chosen = (e.State & DrawItemState.Selected) != 0;

        if (person.IsGroup)
        {
            DrawMemberGroup(graphics, row, person.Label);
            return;
        }

        var nickname = person.Nickname ?? person.Label;
        var you = person.IsSelf;

        using (var paper = new SolidBrush(chosen ? Palette.SelectedOnLight : lstMembers.BackColor))
        {
            graphics.FillRectangle(paper, row);
        }

        // The disc, and the first letter of the name in it. The colour is this person's own and - since v1.8
        // increment 7 - it is settled against the other people in this room, so that two rows are not the same
        // colour wearing two names, and two people of one name are not the same colour twice. The same table paints
        // the mark that opens each transcript entry, which is what makes the two agree on who is who: an entry
        // dressed differently from the row of the person who wrote it is a third person nobody introduced.
        var disc = new Rectangle(row.Left + MemberInset, row.Top + ((row.Height - MemberDisc) / 2), MemberDisc, MemberDisc);
        var smoothing = graphics.SmoothingMode;

        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        using (var ink = new SolidBrush(MarkOf(person)))
        {
            graphics.FillEllipse(ink, disc);
        }

        TextRenderer.DrawText(
            graphics,
            PersonMark.Initial(nickname).ToString(),
            MembersBoldFace(),
            disc,
            Palette.Outline,
            Color.Transparent,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        graphics.SmoothingMode = smoothing;

        // The name, and then the quiet word that can stand after it. Quiet because it is said about the name rather
        // than being more of it - and measured before the name is given its room, so a name long enough to need
        // ellipsing gives up its own letters rather than walking over them.
        var words = new Rectangle(disc.Right + 8, row.Top, row.Right - disc.Right - 30, row.Height);
        var aside = Aside(you);
        var asideWidth = aside.Length == 0 ? 0 : WidthOf(graphics, aside) + 5;

        TextRenderer.DrawText(
            graphics,
            nickname,
            lstMembers.Font,
            new Rectangle(words.Left, words.Top, Math.Max(0, words.Width - asideWidth), words.Height),
            Palette.Heading,
            Color.Transparent,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

        if (aside.Length > 0)
        {
            TextRenderer.DrawText(
                graphics,
                aside,
                lstMembers.Font,
                new Rectangle(words.Left + WidthOf(graphics, nickname) + 5, row.Top, Math.Max(0, words.Right - words.Left - WidthOf(graphics, nickname) - 5), row.Height),
                Palette.Quiet,
                Color.Transparent,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        // What is happening with this person. A file still arriving from them is the one state in a room that is
        // going to take a while, so it gets a word in the darker amber - the sheet's rule that a colour is never
        // alone. Everything else is a dot: being connected is the ordinary condition, and spelling it out for every
        // member of a full room is noise.
        if (FileComingFrom(nickname))
        {
            TextRenderer.DrawText(
                graphics,
                "Receiving",
                lstMembers.Font,
                new Rectangle(row.Right - 74, row.Top, 66, row.Height),
                Palette.StatusPending,
                Color.Transparent,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
        else
        {
            var dot = new Rectangle(row.Right - MemberDot - 8, row.Top + ((row.Height - MemberDot) / 2), MemberDot, MemberDot);

            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            using (var live = new SolidBrush(Palette.StatusConnected))
            {
                graphics.FillEllipse(live, dot);
            }

            graphics.SmoothingMode = smoothing;
        }

        if (!chosen)
        {
            // The rows are divided, not framed: a list of people on the window's own paper should not look like a
            // stack of cards.
            using var hairline = new Pen(Palette.Hairline);
            graphics.DrawLine(hairline, row.Left + 6, row.Bottom - 1, row.Right - 6, row.Bottom - 1);
        }

        if (lstMembers.Focused)
        {
            // Where the keyboard is, which the mockup does not draw and Windows used to draw for us.
            ControlPaint.DrawFocusRectangle(graphics, new Rectangle(row.Left + 4, row.Top + 2, row.Width - 8, row.Height - 4));
        }
    }

    /// <summary>
    /// One of the two words the column is divided by: quiet, small, with the air of a label rather than a row of
    /// the list - no disc, no status dot, no hairline. It is the fastest way the window says who to ask when
    /// something is wrong, and a heading that wore a disc would read as a person with no name.
    /// <para>
    /// It begins at the same dot as the discs beneath it (<see cref="MemberInset"/>), and it is drawn without the
    /// padding a text layout puts around a word: measured, that padding alone was eight dots, which made the two
    /// words look like a column of their own.
    /// </para>
    /// </summary>
    private void DrawMemberGroup(Graphics graphics, Rectangle row, string label)
    {
        using (var paper = new SolidBrush(lstMembers.BackColor))
        {
            graphics.FillRectangle(paper, row);
        }

        TextRenderer.DrawText(
            graphics,
            label,
            lstMembers.Font,
            new Rectangle(row.Left + MemberInset, row.Top, row.Width - (MemberInset * 2), row.Height),
            Palette.Quiet,
            Color.Transparent,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
    }

    /// <summary>A word about the list is not a row in it: pointing at "Clients" chooses nothing.</summary>
    private void LstMembers_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (MemberGroups.IsGroup(lstMembers.SelectedItem))
        {
            lstMembers.ClearSelected();
        }
    }

    /// <summary>
    /// What this room's people are wearing, by connection id; which of them need a tag; and what a name answers to
    /// when it answers to exactly one person here. Rebuilt with the rows, because all three are a property of the
    /// room rather than of a person: a colour is only this person's against the others here, and a name is only
    /// shared among the names in this room.
    /// </summary>
    private IReadOnlyDictionary<string, Color> marks = new Dictionary<string, Color>();

    private IReadOnlyDictionary<string, string> nameTags = new Dictionary<string, string>();

    private IReadOnlyDictionary<string, Color> marksOfAName = new Dictionary<string, Color>();

    /// <summary>The mark of a row: the colour this person's connection folds to, as settled for this room.</summary>
    private Color MarkOf(MemberGroups.Row person)
        => person.ConnectionId is { Length: > 0 } identity && marks.TryGetValue(identity, out var worn)
            ? worn
            : PersonMark.Of(person.Nickname ?? person.Label);

    /// <summary>
    /// The mark of a transcript entry, out of the same tables the people column is painted from: an entry and the
    /// row of the person who wrote it are the same person, and a window that dresses them differently has
    /// introduced somebody it never mentioned.
    /// </summary>
    /// <remarks>
    /// <b>What the line says, when the room cannot.</b> A person who has left is not in <see cref="marks"/> any
    /// more, but they are still the person who wrote the line, and the host put what they were wearing on the
    /// line itself - so an entry outlives its author's row without changing colour, and a window that arrived
    /// after both still paints it right. Failing that, an entry with no sender id on it - because the build that
    /// sent it predates them - is matched on the one thing it does say, its author's name, and only when exactly
    /// one person in this room answers to it. Where two do, nothing is claimed: the entry takes a colour of its
    /// own rather than wearing one of theirs and being wrong half the time.
    /// </remarks>
    private Color MarkOf(Message message)
        => message.SenderId is { Length: > 0 } identity && marks.TryGetValue(identity, out var here)
            ? here
            : message.SenderHue is { } told
                ? PersonMark.InkOf(told)
                : marksOfAName.TryGetValue(message.SenderNickname, out var byName)
                    ? byName
                    : PersonColours.Of(message.SenderId, message.SenderNickname);

    /// <summary>The tag this entry's author is told apart from their namesakes by, if they have one.</summary>
    private string TagOf(Message message)
        => message.SenderId is { Length: > 0 } identity && nameTags.TryGetValue(identity, out var tag) ? tag : string.Empty;

    /// <summary>How wide these words are in the face the column is written in, without the padding a measure adds.</summary>
    private int WidthOf(Graphics graphics, string text)
        => TextRenderer.MeasureText(graphics, text, lstMembers.Font, Size.Empty, TextFormatFlags.NoPrefix).Width;

    /// <summary>
    /// The quiet word that follows a name in the column. Drawn in the quiet ink rather than in the name's ink,
    /// because it is said <em>about</em> the name rather than being more of it - and it is in the row's text as
    /// well as on the row, so a screen reader gets it too.
    /// </summary>
    private static string Aside(bool you) => you ? "(you)" : string.Empty;

    /// <summary>Is a file still on its way from this person? Their row says so while it is.</summary>
    private bool FileComingFrom(string nickname)
        => inFlight.Any(job => Moving(job) && string.Equals(job.SenderNickname, nickname, StringComparison.Ordinal))
            || unanswered.Any(job => Moving(job) && string.Equals(job.SenderNickname, nickname, StringComparison.Ordinal));

    /// <summary>A rectangle with round corners, as a path, so that a row's band is not a box.</summary>
    private static GraphicsPath RoundedBand(Rectangle band, int radius)
    {
        var diameter = radius * 2;
        var path = new GraphicsPath();

        path.AddArc(band.X, band.Y, diameter, diameter, 180, 90);
        path.AddArc(band.Right - diameter, band.Y, diameter, diameter, 270, 90);
        path.AddArc(band.Right - diameter, band.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(band.X, band.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();

        return path;
    }

    private void LstRooms_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (!syncing && lstRooms.SelectedItem is RoomRow row && row.Room.Id != CurrentRoom?.Id)
        {
            _ = EnterRoomAsync(row.Room);
        }
    }

    /// <summary>
    /// Points the list at a room by identity - at the one this window is in, or at nothing when it is in none.
    /// </summary>
    /// <remarks>
    /// Used when an attempt to enter a room did not end with this window in it. Left as it was, the highlight
    /// would go on naming a room the window is not in, and the next room list would treat that highlight as an
    /// order and try the same door again - quietly, forever, in the company of nothing else changing.
    /// </remarks>
    private void Highlight(Guid? roomId)
    {
        var wasSyncing = syncing;
        syncing = true;
        try
        {
            lstRooms.SelectedIndex = roomId is null ? -1 : RowOf(roomId.Value);
        }
        finally
        {
            syncing = wasSyncing;
        }
    }

    /// <summary>This window is no longer on its way anywhere, and the list shows where it actually is.</summary>
    private void StopEntering()
    {
        enteringRoomId = null;
        Highlight(CurrentRoom?.Id);
    }

    /// <summary>
    /// Goes into a room by name - by the same door as a click in the list, because there is one way to enter a
    /// room in this window and a second way would be a second set of rules about who may enter what.
    /// </summary>
    protected async Task EnterRoomByNameAsync(string name)
    {
        var room = Service.Rooms.FirstOrDefault(r => r.Name == name);

        if (room is null || room.Id == CurrentRoom?.Id)
        {
            return;
        }

        await EnterRoomAsync(room);
    }

    private async Task EnterRoomAsync(Room room)
    {
        // Two clicks, two answers, and the link does not promise which comes back first. Whichever click is
        // newer is the one this window obeys; the older answer is dropped rather than allowed to move the
        // window into a room somebody stopped asking for.
        var token = Guid.NewGuid();
        enteringToken = token;
        enteringRoomId = room.Id;

        try
        {
            await RunAsync(async () =>
            {
                try
                {
                    await Service.JoinRoomAsync(room.Id);
                }
                catch (Exception)
                {
                    // The room said no. Say it back in the bar below - but first take the highlight off the
                    // door, because a highlight is a promise this window keeps trying to keep.
                    if (enteringToken == token)
                    {
                        StopEntering();
                    }

                    throw;
                }

                if (enteringToken != token)
                {
                    return;
                }

                CurrentRoom = Service.Rooms.FirstOrDefault(r => r.Id == room.Id);

                if (CurrentRoom is null)
                {
                    StopEntering();
                    SetStatus($"failed: no room \"{room.Name}\"");
                    return;
                }

                ShowMembers();
                ShowTranscript();

                // The list follows the window, not the other way about: a room list that arrived while this
                // join was in the air was drawn from a state that did not yet know where the window was going.
                Highlight(CurrentRoom.Id);
                SetStatus($"in room \"{room.Name}\"");
            });
        }
        finally
        {
            if (enteringToken == token)
            {
                StopEntering();
            }
        }
    }

    /// <summary>Redraws the transcript from the current room's own history (F6).</summary>
    private void ShowTranscript()
    {
        ClearTranscript();
        var editable = CurrentRoom is not null;
        txtMessage.Enabled = editable;
        if (!busy)
        {
            btnSend.Enabled = editable;
            btnShare.Enabled = editable;
            btnEmoji.Enabled = editable;

            // A tool that still worked while the box was shut would be formatting a message that cannot be sent.
            foreach (var tool in Tools)
            {
                tool.Enabled = editable;
            }
        }

        if (CurrentRoom is null)
        {
            lblMembersHeader.Text = "Members";
            Append(new SystemMessage(string.Empty, $"Welcome, {Service.Nickname}! Select a room to enter."));
            return;
        }

        lblMembersHeader.Text = $"Members ({CurrentRoom.Members.Count})";
        foreach (var message in CurrentRoom.Transcript)
        {
            Append(message);
        }
    }

    /// <summary>Drops out of the current room; <paramref name="announce"/> leaves a notice behind.</summary>
    protected void LeaveRoom(bool announce)
    {
        if (announce && CurrentRoom is { } room)
        {
            room.Append(SystemMessage.Leave(room.Name, Service.Nickname));
        }

        CurrentRoom = null;
        ShowTranscript();
        ShowMembers();
    }

    /// <summary>
    /// Makes the room buttons' strip exactly as wide as the buttons in it.
    /// </summary>
    /// <remarks>
    /// The strip is docked to the right edge of the rail's header, so a strip wider than its buttons leaves them
    /// standing at the strip's left - fifty-one dots short of the column they manage, which reads as though they
    /// belonged to the heading rather than to the list. AutoSize would be the obvious answer and is the wrong one:
    /// a flow panel docked right and told to size itself keeps its left edge and grows out through the right. The
    /// width is therefore added up here, once, after the role has put its buttons in.
    /// </remarks>
    protected void FitRoomActions()
    {
        var across = 0;

        foreach (Control button in pnlRoomActions.Controls)
        {
            across += button.Width + button.Margin.Horizontal;
        }

        pnlRoomActions.Width = Math.Max(0, across);
    }

    // ---------------------------------------------------------- member list

    private void ShowMembers()
    {
        // Settled for the room before its rows are painted: which of these names are shared, what each namesake is
        // tagged with, and what colour each of them is wearing. Every row is then read out of these two tables
        // rather than worked out again, so the column, the transcript and the file notice cannot describe the same
        // two people in two different ways.
        nameTags = PersonTag.SharedBy(Service.Members);
        marks = PersonColours.For(Service.Members);

        // A name that answers to exactly one person here wears that person's colour, which is what lets a line
        // carrying no sender id - an older build, or yesterday's transcript - be dressed as its author rather than
        // as a stranger who happens to share a name with one.
        marksOfAName = Service.Members
            .GroupBy(member => member.Nickname, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() == 1)
            .ToDictionary(
                group => group.First().Nickname,
                group => marks[group.First().ConnectionId],
                StringComparer.OrdinalIgnoreCase);

        lstMembers.BeginUpdate();
        lstMembers.Items.Clear();

        // Grouped, as the mockup writes the column: the person hosting the room, then everybody else, each under a
        // quiet word. The two windows used to hold the same people in the same order and say nothing about who runs
        // the chat, which is the one thing a person reading that column wants when a file has stopped moving.
        foreach (var row in MemberGroups.RowsOf(Service))
        {
            lstMembers.Items.Add(row);
        }

        lstMembers.EndUpdate();

        // How many there are, which is the one number anybody wants from this column. It is said here, with the
        // rows, rather than only when the room changes: a window that opens in a room has three people listed and
        // a header that never counted them, which is how the header came to disagree with the list under it.
        lblMembersHeader.Text = CurrentRoom is null
            ? "Members"
            : $"Members ({Service.Members.Count})";
    }

    // --------------------------------------------------------------- sending

    private void BtnSend_Click(object? sender, EventArgs e) => _ = SendMessageAsync();

    private void TxtMessage_KeyDown(object? sender, KeyEventArgs e)
    {
        // Enter sends, Shift+Enter adds a line break (scenario 4). The line break is the box's own work: this
        // window only has to keep out of its way, which it does by not touching the key.
        if (e.KeyCode == Keys.Enter && !e.Shift)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            _ = SendMessageAsync();

            return;
        }

        // Ctrl+V puts words in and nothing else. This is asked for on the keystroke rather than on the window
        // message that a paste arrives as, because that message turns out not to mean what its number says - see
        // MessageInput for what was found when it was believed.
        if (e.Control && e.KeyCode == Keys.V)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            PastePlain(ClippedText);
        }
    }

    // ------------------------------------------------------- the tools above the box
    //
    // Five of them, and they are the five things the wire can say about a stretch of a sentence (T12.1). The box
    // holds the ink and the window holds what was asked for: <see cref="brush"/> is what the next character typed
    // will look like, and it is kept in step from both directions - clicking a tool moves the brush and the ink,
    // moving the caret reads the brush back off the ink. Only the first half of that would leave the buttons
    // saying bold after the caret had moved somewhere plain, and a tool that lies about where you are is worse
    // than no tool at all.

    /// <summary>
    /// What the next character typed in the box will look like. A run with no length, because it describes an
    /// intention rather than annotating a sentence that exists yet.
    /// </summary>
    private StyledRun brush = new(0);

    /// <summary>True while this code is the one moving the caret, so the box's own news about it can be ignored.</summary>
    private bool styling;

    /// <summary>True while the length rule is being applied, since trimming the box is itself a change to it.</summary>
    private bool trimming;

    /// <summary>The three sizes, offered as a menu under the size tool. Built in <see cref="SetUpFormatMenus"/>.</summary>
    private ContextMenuStrip? menuSizes;

    /// <summary>The palette, offered as a menu under the colour tool. Built in <see cref="SetUpFormatMenus"/>.</summary>
    private ContextMenuStrip? menuColors;

    /// <summary>
    /// The two menus the strip carries, built from the lists they show.
    /// <para>
    /// Size and colour used to be cycled: one click for the next thing on offer, the rest of the list hidden until a
    /// person clicked round to it. That left five of the six colours undiscoverable, and there was no way to see
    /// which of the three sizes was in use without cycling through all of them. Both tools open a menu now, which is
    /// the whole list at once with a tick on the choice already made.
    /// </para>
    /// <para>
    /// Built here rather than laid out item by item in the designer, because a palette written out in two places is a
    /// palette that can be edited in one and missed in the other - and the disagreement is a menu saying Green over a
    /// colour that arrives red.
    /// </para>
    /// </summary>
    private void SetUpFormatMenus()
    {
        menuSizes = new ContextMenuStrip(components);

        foreach (var size in ComposerStyle.Sizes)
        {
            // Each size written at its own size: three words of one size ask the reader to already know which one
            // means bigger.
            var item = new ToolStripMenuItem(ComposerStyle.SizeName(size)) { Tag = size };
            item.Font = ComposerStyle.SizeFont(txtMessage.Font, size);
            item.Click += SizeMenuItem_Click;
            menuSizes.Items.Add(item);
        }

        btnSize.ContextMenuStrip = menuSizes;

        menuColors = new ContextMenuStrip(components);

        foreach (var ink in ComposerStyle.Palette)
        {
            // Each colour written in itself, so that a name and its colour cannot be read in the wrong order.
            var item = new ToolStripMenuItem(ink.Name) { Tag = ink.Color };

            if (ink.Color is { } colour)
            {
                item.ForeColor = colour;
            }

            item.Click += ColorMenuItem_Click;
            menuColors.Items.Add(item);
        }

        btnColor.ContextMenuStrip = menuColors;
    }

    /// <summary>
    /// The two tools whose face is a shape rather than a word: a face for the emoji table, a sheet of paper for a
    /// file. Both pictures are measured against the button that shows them, because WinForms neither scales a
    /// button's picture nor grows the button - it draws what it is given and cuts the rest, silently, which is how
    /// a smile arrives as a chin.
    /// </summary>
    /// <remarks>
    /// There is no <c>DisplayStyle</c> on a <see cref="Button"/> - that is a tool strip property - and none is
    /// needed: the text being empty is the whole of the instruction "picture only", which is why the designer leaves
    /// these two with no words and the accessible names carry what a picture cannot tell a person.
    /// </remarks>
    // ------------------------------------------------------------ the card the message is written on
    //
    // v1.8 draws the tools, the words and Send inside one rounded outline, with a line underneath saying what the
    // keys do. Before that they were three flush panes, which was tidy - they lined up with the transcript exactly
    // - and drew the window as plumbing rather than as a place to write.

    /// <summary>How round the composer card's corners are.</summary>
    private const int CardCorner = 8;

    /// <summary>
    /// The card: the window's paper first, then a rounded white field, then a hairline. The paper underneath is not
    /// a background - it is what makes the corners read as round, because a panel's own rectangle is square and
    /// nothing clips it here.
    /// </summary>
    private void PnlInput_Paint(object? sender, PaintEventArgs e)
    {
        // The same card the start window draws, from one painter rather than two: paper behind, white on top, a
        // hairline round the edge.
        DialogChrome.Card(e, pnlInput, CardCorner);
    }

    /// <summary>The hairline between the tools and the words they are about.</summary>
    private void PnlFormat_Paint(object? sender, PaintEventArgs e)
    {
        using var rule = new Pen(Palette.Hairline);
        e.Graphics.DrawLine(rule, 0, pnlFormat.Height - 1, pnlFormat.Width, pnlFormat.Height - 1);
    }

    /// <summary>
    /// The seven tools sit on the card, not on the window: the card's white, no border of their own, and the accent's
    /// wash when the pointer comes over them. The wash is the same amber the chosen room is marked with at a seventh
    /// of its strength, so "this is under your pointer" stays quieter than "this is where you are".
    /// </summary>
    private void StyleComposerTools()
    {
        foreach (var tool in new[] { btnBold, btnItalic, btnUnderline, btnSize, btnColor, btnEmoji, btnShare })
        {
            tool.FlatStyle = FlatStyle.Flat;
            tool.UseVisualStyleBackColor = false;
            tool.BackColor = Palette.Card;
            tool.FlatAppearance.BorderSize = 0;
            tool.FlatAppearance.MouseOverBackColor = Palette.AccentWash;
        }
    }

    private void ShowToolPictures()
    {
        // The emoji tool wears one of the faces it offers, drawn by the same code that colours them in the
        // transcript: the affordance and the result are the same picture, so there is nothing to be surprised by
        // later.
        if (ColorEmoji.Glyph(EmojiFace, ComposerStyle.PicturePixels(btnEmoji)) is { } face)
        {
            btnEmoji.Image = face;
        }
        else
        {
            // A machine without Windows' emoji font gets the word instead of a blank button: the face was always the
            // label of a picture this machine can draw, and this one cannot.
            btnEmoji.Text = "Emoji";
        }

        btnShare.Image = ToolIcons.Page(ComposerStyle.PicturePixels(btnShare));

        // Send wears a mark as well as its word - the mockup draws a plane beside the sentence, and the sheet's rule
        // is that a shape is paired with a label rather than left to mean send, publish or throw away.
        //
        // The plane is sized from the button's font, not from the button. This one fills a row, so a mark scaled to
        // the button ate the whole width and left "Send" to be written down the side, one letter to a line.
        btnSend.Image = ToolIcons.Send(Math.Max(14, (int)Math.Round(btnSend.Font.Size * 2)), Palette.PrimaryText);
        btnSend.TextImageRelation = TextImageRelation.ImageBeforeText;

        // The mockup's Send is a shape with corners, not a block the size of the control. It stands on the card, so
        // the card is what shows through its corners (DialogChrome.Round says why painting and not cutting).
        DialogChrome.Round(btnSend, Palette.Primary, Palette.PrimaryText, surface: Palette.Card);

        // The strip that offers an arriving file is the window's other moment of decision, and it is the last place
        // where buttons were still squares of system grey.
        DialogChrome.Round(btnFileSave, Palette.Primary, Palette.PrimaryText, surface: Palette.AccentWash);
        DialogChrome.Quiet(btnFileDecline, Palette.AccentWash);
    }

    /// <summary>The face the emoji tool wears. The plain smile, because that is what the tool is for.</summary>
    private const string EmojiFace = "\U0001F642";

    private void BtnBold_Click(object? sender, EventArgs e) => ToggleFont(FontStyle.Bold);

    private void BtnItalic_Click(object? sender, EventArgs e) => ToggleFont(FontStyle.Italic);

    private void BtnUnderline_Click(object? sender, EventArgs e) => ToggleFont(FontStyle.Underline);

    private void BtnSize_Click(object? sender, EventArgs e) => OpenMenu(menuSizes, btnSize);

    private void BtnColor_Click(object? sender, EventArgs e) => OpenMenu(menuColors, btnColor);

    /// <summary>Opens a tool's menu under the tool. A left click does what right-clicking the button already did.</summary>
    private static void OpenMenu(ContextMenuStrip? menu, Button tool) =>
        menu?.Show(tool, new Point(0, tool.Height), ToolStripDropDownDirection.BelowLeft);

    private void SizeMenuItem_Click(object? sender, EventArgs e)
    {
        // A menu can still be open when a send starts and the strip is greyed out, and a tool that is drawn disabled
        // but still works is worse than one that is not there.
        if (sender is not ToolStripMenuItem item || !txtMessage.Enabled)
        {
            return;
        }

        brush = brush with { Size = (int)item.Tag! };

        FormatSelection(run => run with { Size = brush.Size });
    }

    private void ColorMenuItem_Click(object? sender, EventArgs e)
    {
        if (sender is not ToolStripMenuItem item || !txtMessage.Enabled)
        {
            return;
        }

        // Every entry names a colour, so the run says what it was given. A run that says nothing about colour is
        // still a thing that exists - it arrives from a peer that says nothing (T12.1) - but nothing in this menu
        // makes one.
        brush = brush with { Color = ComposerStyle.Hex((Color?)item.Tag) };

        FormatSelection(run => run with { Color = brush.Color });
    }

    /// <summary>
    /// Flips one flag - on the highlighted characters, on the caret, and on the button - without disturbing the
    /// others, which is the whole difficulty of the job. See <see cref="InputFormatting"/> for why this is done one
    /// character at a time rather than by handing the control a new font.
    /// </summary>
    private void ToggleFont(FontStyle flag)
    {
        var on = flag switch
        {
            FontStyle.Bold => !brush.Bold,
            FontStyle.Italic => !brush.Italic,
            _ => !brush.Underline,
        };

        brush = flag switch
        {
            FontStyle.Bold => brush with { Bold = on },
            FontStyle.Italic => brush with { Italic = on },
            _ => brush with { Underline = on },
        };

        FormatSelection(run => flag switch
        {
            FontStyle.Bold => run with { Bold = on },
            FontStyle.Italic => run with { Italic = on },
            _ => run with { Underline = on },
        });
    }

    /// <summary>Puts the brush on what is highlighted, then on the caret, then says what the tools now are.</summary>
    private void FormatSelection(Func<StyledRun, StyledRun> change)
    {
        styling = true;

        try
        {
            InputFormatting.ApplyToSelection(txtMessage, change);
            InputFormatting.SetPending(txtMessage, brush);
        }
        finally
        {
            styling = false;
        }

        ShowToolStates();
    }

    /// <summary>
    /// Says out loud, on the buttons, what the caret is sitting in. Called on every change of selection, which
    /// includes every click of a tool and every press of an arrow key. Nothing else does this, so a person who moves
    /// into their own bold with the arrow keys sees the bold button lit rather than being told otherwise.
    /// </summary>
    private void ShowToolStates()
    {
        // `styling` is this window moving the selection to write ink on the box; `Measuring` is the box moving it
        // to read its own ink back. Both raise the same selection change, and neither is a person moving the caret
        // - which is what this is meant to be listening for.
        if (styling || txtMessage.Measuring)
        {
            return;
        }

        var here = InputFormatting.FlagsHere(txtMessage);

        brush = here;

        ShowTool(btnBold, here.Bold);
        ShowTool(btnItalic, here.Italic);
        ShowTool(btnUnderline, here.Underline);

        // The size tool is drawn at the size it is about to give and the colour tool wears the colour it is about
        // to give, because "Aa" and "A" in the room's own font and colour would be two buttons saying "something
        // about ink" and nothing about which.
        // The tool's word demonstrates the size rather than carrying it (ComposerStyle.ToolSizeFont): the short
        // version is that a word set at the size on offer needs a button the strip has no room for. The menu beside
        // it is set at the real sizes, because that is where the truth about the next words is written.
        btnSize.Font = ComposerStyle.ToolSizeFont(txtMessage.Font, here.Size);
        // The colour the tool is wearing, or the colour it is on: black. Not SystemColors.ControlText, which is a
        // colour the machine picks, and this window has stopped asking the machine to pick colours for it.
        var ink = ComposerStyle.Colour(here.Color) ?? ComposerStyle.Default.Color!.Value;

        btnColor.ForeColor = ink;

        // And the menus say where they are when they open, for the same reason the buttons do. The colour menu
        // marks the ink the words stand in, not what the wire was told: words nobody coloured stand in this
        // window's black, and that is what the menu says - which is also what the button beside it says.
        Mark(menuSizes?.Items, item => (int)item.Tag! == here.Size);
        Mark(menuColors?.Items, item => (item.Tag as Color?)?.ToArgb() == ink.ToArgb());

        static void ShowTool(Button tool, bool on) => tool.BackColor = on ? ComposerStyle.ToolOnColor : ComposerStyle.ToolOffColor;

        static void Mark(ToolStripItemCollection? items, Func<ToolStripMenuItem, bool> isCurrent)
        {
            if (items is null)
            {
                return;
            }

            foreach (ToolStripMenuItem item in items.OfType<ToolStripMenuItem>())
            {
                item.Checked = isCurrent(item);
            }
        }
    }

    /// <summary>The tools that format the box, so that nothing gets left enabled when the box itself is not.</summary>
    private Button[] Tools => [btnBold, btnItalic, btnUnderline, btnSize, btnColor];

    /// <summary>
    /// Starts a fresh message with nothing claimed about it. Emphasis that survives the send it was typed for is
    /// how a chat window turns into a ransom note - every word from then on in bold, nobody able to say how it
    /// started.
    /// </summary>
    private void ResetBrush()
    {
        brush = new StyledRun(0);

        // The box has to be told as well: a RichTextBox keeps the formatting of the caret it just emptied, so a
        // box cleared while bold is a box that types bold. This is the whole bug in one line.
        styling = true;

        try
        {
            InputFormatting.SetPending(txtMessage, brush);
        }
        finally
        {
            styling = false;
        }

        ShowToolStates();
    }

    // ------------------------------------------------------------------- the length of a message

    /// <summary>
    /// Keeps the box to the length a message may be, in the characters a person counts, and says when it cut
    /// something off.
    /// </summary>
    /// <remarks>
    /// Cut at a character boundary, because half a family emoji in a message is not a character at all; and with a
    /// word said in the status bar, because a sentence that quietly stopped is a sentence the person did not write.
    /// </remarks>
    private void EnforceLength()
    {
        if (trimming)
        {
            return;
        }

        var text = txtMessage.Text;

        if (ValidationRules.Length(text) <= ValidationRules.MessageMaxLength)
        {
            return;
        }

        var keep = CharBoundary(text, ValidationRules.MessageMaxLength);

        trimming = true;

        try
        {
            txtMessage.Select(keep, text.Length - keep);
            txtMessage.SelectedText = string.Empty;
        }
        finally
        {
            trimming = false;
        }

        SetStatus($"a message is {ValidationRules.MessageMaxLength} characters, and the rest of this one did not fit");
    }

    /// <summary>Where the <paramref name="elements"/>th character of <paramref name="text"/> begins.</summary>
    private static int CharBoundary(string text, int elements)
    {
        var seen = 0;

        for (var e = System.Globalization.StringInfo.GetTextElementEnumerator(text); e.MoveNext();)
        {
            if (seen++ == elements)
            {
                return e.ElementIndex;
            }
        }

        return text.Length;
    }

    /// <summary>
    /// Puts what the clipboard holds into the box as words and nothing else.
    /// <para>
    /// Rich text pasted in with its own formatting would put ink on the screen that nobody here chose, in colours
    /// the room has never heard of, and the wire carries no description of what Word thinks that sentence looks
    /// like. Words are what a paste is for. A clipboard holding a picture says so too - Share is the button for
    /// that, and it is not this box's job to guess.
    /// </para>
    /// </summary>
    private bool PastePlain(Func<string> clipboardText)
    {
        ArgumentNullException.ThrowIfNull(clipboardText);

        var words = clipboardText();

        if (words.Length == 0)
        {
            SetStatus("nothing was on the clipboard to paste - Share is what sends a picture");

            return false;
        }

        // Assigning to the selection is what an insertion is: it replaces what is highlighted, lands in the
        // formatting the caret is already in, and leaves the caret after the words like anything typed.
        txtMessage.SelectedText = words;

        return true;
    }

    /// <summary>What the clipboard has to say in words, or nothing when it is holding something that is not words.</summary>
    private static string ClippedText()
    {
        try
        {
            return Clipboard.GetText();
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.ExternalException or InvalidOperationException or FormatException)
        {
            // A clipboard another program is still writing to is not this window's problem, and a paste that
            // cannot happen is a paste that says so rather than one that throws.
            return string.Empty;
        }
    }

    private async Task SendMessageAsync()
    {
        var typed = txtMessage.Text;
        var body = typed.Trim();
        if (CurrentRoom is not { } room || body.Length == 0)
        {
            return;
        }

        if (ValidationRules.MessageError(body) is { } error)
        {
            SetStatus(error);
            return;
        }

        // This window's own id, on the line it is sending: the copy the room hears is stamped by whoever hosts
        // it, and the copy written here is written from what this side holds. A line of yours that opens with a
        // stranger's mark is a room telling you that you are somebody else - which is what happened to every line
        // any window sent until this was said.
        var message = new TextMessage(Service.Nickname, room.Name, body)
        {
            Styles = StylesOf(typed, body),
            SenderId = Service.OwnConnectionId,
        };
        await RunAsync(async () =>
        {
            await Service.SendAsync(message);
            txtMessage.Clear();
            ResetBrush();
            Append(message);
        });
    }

    /// <summary>
    /// What the box says about how the message looks, lined up with the sentence that is actually being sent.
    /// <para>
    /// Two things could go wrong here and both are silent. The body is trimmed before it travels, so runs counted
    /// against what is in the box would describe a longer sentence than the one they arrive with, and a receiver
    /// refuses a run list that does not add up (T12.1) - the words would get there and the emphasis would not. And
    /// a box with nothing formatted in it reads as one plain run, which must not become a style field at all:
    /// an ordinary message travels exactly as it did before any of this existed.
    /// </para>
    /// </summary>
    private IReadOnlyList<StyledRun> StylesOf(string typed, string body)
    {
        // Where the trimmed sentence starts inside what was typed, which is only ever some spaces at the front.
        var from = typed.Length - typed.TrimStart().Length;

        var runs = StyledRun.Fold(InputFormatting.RunsOf(txtMessage, from, body.Length), StyledRun.MaxRuns);

        return StyledRun.SaysAnything(runs) ? runs : [];
    }

    private void BtnShare_Click(object? sender, EventArgs e) => _ = ShareAsync();

    /// <summary>
    /// Opens the table of faces under the button.
    /// </summary>
    /// <remarks>
    /// This exists because the operating system's own picker could not be relied on - Win + . was reported not to
    /// pop up, and nothing in Lantern has the keystroke to lose (the shell takes Win combinations before an
    /// application hears of them), while over a remote desktop it is not reachable at all. A feature that needs
    /// somebody else's shell to be configured correctly is not a feature.
    /// </remarks>
    private void BtnEmoji_Click(object? sender, EventArgs e)
    {
        var picker = new EmojiPickerForm(this);

        // Where the person had put the caret, and where it belongs when the table goes away: back to that, or just
        // past whatever they chose. Said to the window rather than left to focus, because bringing a text box back
        // from another window can highlight what it holds - and the next face clicked would then be typed over the
        // one before it. Clicking faces one after another has to work, because that is what people do with them.
        var left = txtMessage.SelectionStart;
        var until = left;

        picker.Picked += element => until = AddEmojiToMessage(element);
        picker.FormClosed += (_, _) => RestoreCaret(until);

        picker.PlaceUnder(btnEmoji);
        picker.Show();
    }

    /// <summary>
    /// Puts a chosen emoji into the message at the caret, or says in the status bar why it did not.
    /// </summary>
    /// <remarks>
    /// <see cref="TextBox.MaxLength"/> guards what is typed - it refuses the key before the control changes - and
    /// goes straight out of its way for anything assigned to the selection, which is exactly how a picker puts
    /// something in. So the counting is done here instead, and in the characters a person counts (v1.4): what is
    /// before the caret, what is being added, what is after it. A picker that silently truncated a sentence would
    /// be a worse bug than one that says no in words.
    /// </remarks>
    private int AddEmojiToMessage(string element)
    {
        var caret = Math.Min(txtMessage.SelectionStart, txtMessage.TextLength);

        var wouldBe = ValidationRules.Length(txtMessage.Text[..caret])
            + ValidationRules.Length(element)
            + ValidationRules.Length(txtMessage.Text[caret..]);

        if (wouldBe > ValidationRules.MessageMaxLength)
        {
            SetStatus($"a message is {ValidationRules.MessageMaxLength} characters, and this one would be {wouldBe}");
            return caret;
        }

        // Assigning to the selection is what an insertion is: it replaces anything highlighted, and leaves the caret
        // after the face so the next one can be clicked straight after it.
        txtMessage.SelectedText = element;

        // The brush goes back on the caret. A face is now a character with nothing drawn on it, and what gets typed
        // next inherits the character to its left - so choosing red, then clicking a face, then typing would have
        // produced words in the colour of the paper. The box heals that by itself
        // (MessageInput.BlankOutlineGlyphs); this is the version where the person's own ink never goes missing in
        // the first place, which is the difference between a repair and a rule.
        InputFormatting.SetPending(txtMessage, brush);

        return caret + element.Length;
    }

    /// <summary>
    /// Hands the message box back its focus and the caret it had, rather than a highlighted sentence.
    /// </summary>
    private void RestoreCaret(int at)
    {
        txtMessage.Focus();

        if (txtMessage.SelectionLength != 0 || txtMessage.SelectionStart != Math.Min(at, txtMessage.TextLength))
        {
            txtMessage.SelectionStart = Math.Min(at, txtMessage.TextLength);
            txtMessage.SelectionLength = 0;
        }
    }

    /// <summary>
    /// F7 and F8: one Share button for pictures and files alike, because the person clicking has a thing
    /// they want to send and should not be asked a second question about what kind of thing it is. The
    /// name decides (see <see cref="Attachments"/>), and a name nobody recognises becomes a file, which is
    /// the safe answer: a file arrives complete and they open it themselves.
    /// </summary>
    private async Task ShareAsync()
    {
        if (CurrentRoom is not { } room)
        {
            SetStatus("select a room first");
            return;
        }

        var path = AskForAttachment();

        if (path is null)
        {
            // Changed their mind, which is not a failure and needs nothing said about it.
            return;
        }

        var file = new FileInfo(path);

        if (!file.Exists)
        {
            SetStatus("that file could not be read");
            return;
        }

        if (Attachments.IsPicture(path))
        {
            await SharePictureAsync(room, file);
        }
        else
        {
            ShareFile(room, file);
        }
    }

    /// <summary>
    /// F7: a picture's bytes are the message, so they are read here and now - a photo is at most a few
    /// megabytes, and it is already sitting in memory on the way to the transcript.
    /// </summary>
    private async Task SharePictureAsync(Room room, FileInfo file)
    {
        byte[] bytes;

        try
        {
            bytes = File.ReadAllBytes(file.FullName);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Somebody else has it open, or the drive went away between the dialog and this line. The
            // window is still a window.
            SetStatus($"could not read {file.Name}: {ex.Message}");
            return;
        }

        // Said here, while the person is still looking at the folder they picked from. The host would
        // refuse it too - and does, for the peer that does not check - but a 40 MB photo should not have
        // to travel to the host and back to be turned down.
        if (ValidationRules.PictureError(file.Name, bytes.LongLength) is { } error)
        {
            SetStatus(error);
            return;
        }

        var picture = new PictureMessage(Service.Nickname, room.Name, file.Name, bytes)
        {
            SenderId = Service.OwnConnectionId,
        };

        // The bar goes up before the await, because the wait is the thing worth showing: over a radio these
        // bytes are a minute of otherwise motionless window, and a window that sits still for a minute is
        // asked about. It comes down whatever the send did, so a refusal cannot leave a bar running.
        BeginPictureUpload(file.Name, bytes.LongLength);

        try
        {
            await RunAsync(async () =>
            {
                await Service.SendAsync(picture);
                Append(picture);
                SetStatus($"sent {file.Name}");
            });
        }
        finally
        {
            EndPictureUpload();
        }
    }

    /// <summary>
    /// F8: the bytes are not read here. A file is announced and then carried in numbered chunks, which is
    /// what makes it work for a file bigger than the memory of the machine sending it - and it is why this
    /// returns at once instead of waiting: the job that comes back is the thing to watch, not this call.
    /// </summary>
    private void ShareFile(Room room, FileInfo file)
    {
        FileTransferJob job;

        try
        {
            job = Service.SendFile(file.FullName);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            // The file went away, or is too big, or is being held by something else. All of them are
            // worth one line in the status bar and a window that is still a window.
            SetStatus(ex.Message);
            return;
        }

        // Lantern keeps no copy of what it sends - the wire saw chunks - so the only place these bytes exist on
        // this machine is the path they were read from. Remembering it is what makes "save a copy" on this
        // window's own entry an answer instead of a shrug (v1.3.1).
        sentFrom[job.Id] = file.FullName;

        // Built from the job rather than from what this window knows, so the id in this transcript is the
        // id every other window's transcript has for the same file (F8: one event, seen four times) - and this
        // side's own id on it, because this card is this window's own line and its mark has to be the one this
        // window's row is wearing.
        Append(new FileMessage(job.SenderNickname, job.RoomName, job.FileName, job.SizeBytes, job.Id, id: job.MessageId)
        {
            SenderId = Service.OwnConnectionId,
        });

        WatchSend(job);
        SetStatus($"sending {file.Name}");
    }

    /// <summary>
    /// Puts a sending file's progress where a person can see it, and stops the transfer if they ask.
    /// </summary>
    private void WatchSend(FileTransferJob job)
    {
        Track(job);
        ShowFileProgress();
    }

    /// <summary>
    /// Asks for something to send; null means nothing was chosen. One method to override, so the decision
    /// made from the choice can be tested without a dialog standing in front of the test runner.
    /// </summary>
    protected virtual string? AskForAttachment()
    {
        using var picker = new OpenFileDialog
        {
            Title = "Share",
            Filter = $@"{Attachments.PictureFilter}|All files (*.*)|*.*",
        };

        return picker.ShowDialog(this) == DialogResult.OK ? picker.FileName : null;
    }

    // ------------------------------------------------------------- receiving
    //
    // F8, the other half: a file arrives whether or not anybody answers, because the bytes are already on
    // their way. So the window says so in a strip above the input rather than in a dialog - the person can
    // keep typing, and a second offer has somewhere to wait - and the file goes to disk only when they say
    // where. Turning one down throws the bytes away and tells the sender, which is the transfer layer's job
    // rather than this window's.

    /// <summary>Files offered to this window that have not been answered yet, oldest first.</summary>
    private readonly List<FileTransferJob> unanswered = [];

    /// <summary>Files this window has agreed to keep and is waiting to write out.</summary>
    private readonly List<FileTransferJob> accepted = [];

    /// <summary>Every file in flight either way, which between them own the progress bar.</summary>
    private readonly List<FileTransferJob> inFlight = [];

    /// <summary>The offer the notice strip is about, or null when the strip is down.</summary>
    private FileTransferJob? offered;

    /// <summary>The file the bar, its label and the Stop button belong to.</summary>
    private FileTransferJob? shown;

    /// <summary>Files this window stopped itself - their ending needs no comment on top of the one given.</summary>
    private readonly HashSet<FileTransferJob> stoppedHere = [];

    /// <summary>What this window plays when something arrives, if anybody has asked it to (F10).</summary>
    private SoundNotifier? noises;

    /// <summary>Scenario 6: name, size and sender, then Save to… or Decline.</summary>
    private void OfferFile(FileTransferJob job)
    {
        // The line about this file is NOT written here.
        //
        // It was, on the argument that the sender's window wrote its line the moment it sent and a room whose
        // transcript reads differently in different windows is a room where two people cannot agree about what
        // happened (F8: one event, seen in each window). The argument holds; the conclusion did not, because the
        // announcement frame is a message like any other and already arrives through MessageReceived, which
        // writes it - once in every window, in the room it belongs to, dressed in the sender's colour from the
        // id on the frame. Writing it a second time from the offer is how one shared file became two items in
        // the transcript, and the second item a thing whose Save button only ever answers "already saved".
        //
        // What the offer owns is the strip: this file, that name, Save to… or Decline.
        Track(job);
        unanswered.Add(job);
        ShowOffer();
    }

    /// <summary>
    /// Starts watching a transfer in either direction: it owns the progress bar from now until it is over,
    /// however it ends.
    /// </summary>
    private void Track(FileTransferJob job)
    {
        inFlight.Add(job);
        transfers[job.Id] = job;

        _ = job.Finished.ContinueWith(
            _ => OnUi(() => FileFinished(job)),
            TaskScheduler.Default);

        // Polled rather than driven by the job's progress callback. A chunk is 8 KiB, so a hundred megabyte
        // file is twelve thousand reports and a window that repaints four times a second is the same window
        // as this one either way - and reading BytesDone cannot miss one, cannot arrive on the wrong thread,
        // and cannot be the reason a transfer waits.
        timerProgress.Start();
        ShowFileProgress();
    }

    private void TimerProgress_Tick(object? sender, EventArgs e) => ShowFileProgress();

    /// <summary>Redraws the progress part of the status bar from whichever file is furthest ahead.</summary>
    private void ShowFileProgress()
    {
        shown = accepted.LastOrDefault(Moving)
            ?? inFlight.LastOrDefault(Moving);

        if (shown is null)
        {
            inFlight.RemoveAll(j => !Moving(j));
            accepted.RemoveAll(j => !Moving(j));

            // A picture that is still going out owns the bar when no file does - a moving bar and a count of
            // seconds, which is all a single frame can be. A file's real percentage takes the bar when both.
            if (uploading is not null)
            {
                ShowUploadLabel();
                return;
            }

            progressFile.Visible = false;
            lblFileProgress.Visible = false;
            btnFileStop.Visible = false;
            timerProgress.Stop();

            return;
        }

        var others = inFlight.Count(j => Moving(j) && j != shown);

        progressFile.Style = ProgressBarStyle.Continuous;
        progressFile.Value = (int)Math.Round(shown.Fraction * progressFile.Maximum);
        progressFile.Visible = true;

        // Which way it is going, how far it has got and how big it is - in that order, because the first
        // question asked of a progress bar is "am I sending this or receiving it", and a bare percentage
        // answers none of them. Over a radio the name alone can sit there for a minute.
        lblFileProgress.Text = $"{Direction(shown)} {shown.FileName} {shown.Fraction:P0}"
            + $" - {FileSize.Describe(shown.BytesDone)} of {FileSize.Describe(shown.SizeBytes)}"
            + (others > 0 ? $" (+{others})" : string.Empty);
        lblFileProgress.Visible = true;

        // Stopping is offered in both directions. Half of a file is worth stopping whether it was coming or
        // going, and the person who notices is the one holding the mouse.
        btnFileStop.Visible = true;
    }

    /// <summary>Which way a file is moving, from this window's point of view, in the two words a person wants.</summary>
    private string Direction(FileTransferJob job) => accepted.Contains(job)
        ? "saving"
        : string.Equals(job.SenderNickname, Service.Nickname, StringComparison.Ordinal) ? "sending" : "receiving";

    // ----------------------------------------------------------- a picture in flight
    //
    // A picture is not chunked: its bytes are the message, and they travel in one frame. So there is no fraction
    // to report - not laziness, but a fact about the wire, and the honest thing to show is that something is
    // happening and how long it has been happening. A 5 MB photo over Bluetooth is a minute of otherwise silent
    // window, which reads as a crash to anyone who has not sent one before.

    /// <summary>The picture this window is pushing out, or null when it is not pushing one.</summary>
    private (string Name, long Bytes)? uploading;

    private DateTime uploadStarted;

    /// <summary>Starts the bar for a picture being sent. Nothing else knows it is happening; see <see cref="EndPictureUpload"/>.</summary>
    private void BeginPictureUpload(string name, long bytes)
    {
        uploading = (name, bytes);
        uploadStarted = DateTime.Now;
        timerProgress.Start();
        ShowUploadLabel();
    }

    /// <summary>Takes the picture's bar down - unless a file has taken the bar over in the meantime, which is its own news.</summary>
    private void EndPictureUpload()
    {
        uploading = null;

        if (!inFlight.Any(Moving))
        {
            progressFile.Visible = false;
            lblFileProgress.Visible = false;
            timerProgress.Stop();
        }
    }

    /// <summary>
    /// The line beside the moving bar while a picture is going out: its name, its size and the seconds so far.
    /// The seconds are the useful part - they are the difference between a working machine and a stopped one.
    /// </summary>
    private void ShowUploadLabel()
    {
        if (uploading is not { } shot)
        {
            return;
        }

        lblFileProgress.Text = $"sending {shot.Name} - {FileSize.Describe(shot.Bytes)}"
            + $" - {(int)Math.Round((DateTime.Now - uploadStarted).TotalSeconds)} s";
        lblFileProgress.Visible = true;

        progressFile.Style = ProgressBarStyle.Marquee;
        progressFile.Visible = true;

        // Stopping one frame halfway is not a thing the wire can do, so no Stop button is offered: a button
        // that cannot stop anything is worse than no button.
        btnFileStop.Visible = inFlight.Any(Moving);
    }

    private void FileFinished(FileTransferJob job)
    {
        // Read before it is removed: whether this window had agreed to keep the file decides what is worth
        // saying about it, and the two lines cannot be said in the same breath.
        var wasAccepted = accepted.Contains(job);

        accepted.Remove(job);
        stoppedHere.Remove(job);

        // A file that has finished arriving but was never answered is still an offer worth making: the bytes
        // are in Lantern's own area and will sit there until somebody says where they go. Only a cancelled
        // transfer comes off the list by itself - there is nothing left to hand over.
        if (job.Cancel.IsCancellationRequested)
        {
            unanswered.Remove(job);
        }

        // The noise is asked for here rather than inside the transfer, because only the window knows whether
        // this file was its own. A host relaying somebody else's file has no business announcing it twice.
        noises?.FileDone(job);

        if (job.Cancel.IsCancellationRequested)
        {
            // Somebody stopped it - this window, the person at the other end, or a machine that could not
            // drain fast enough - and one of them has already said so in a line of its own. What this adds is
            // the bar going away: a number stuck at 34% reads as "still going" to anybody who glances at it.
            if (!stoppedHere.Contains(job) && shown == job)
            {
                SetStatus($"{job.FileName} did not finish");
            }

            // The offer goes down with it: a strip offering a file that no longer exists is a Decline button
            // pointed at nothing.
            ShowOffer();
        }
        else if (shown == job && !wasAccepted && !job.IsComplete)
        {
            // Ended short without anybody stopping it - the link went away in the middle, most likely. The
            // transfer layer has said why in a line of its own; this is the part that says the number on the
            // bar is not going to move again.
            SetStatus($"{job.FileName} did not finish");
        }
        else if (shown == job && !wasAccepted)
        {
            // "arrived" rather than "saved": what has arrived is not yet anywhere permanent, and a window
            // that says saved before it has written would be believed. A file this window had already agreed
            // to keep is not said anything here - the line about it is written when it has been written, and
            // saying "arrived" after that would be the story told backwards.
            SetStatus($"{job.FileName} {(job.SenderNickname == Service.Nickname ? "sent" : "arrived")}");
        }

        ShowFileProgress();
    }

    /// <summary>Still going: not over, and not stopped. A stopped transfer counts as over everywhere.</summary>
    private static bool Moving(FileTransferJob job) => !job.Finished.IsCompleted && !job.Cancel.IsCancellationRequested;

    /// <summary>Puts the oldest unanswered offer in the strip, or takes the strip down.</summary>
    private void ShowOffer()
    {
        // Cancelled ones go; a file that arrived whole and was never answered is still there to be had.
        unanswered.RemoveAll(j => j.Cancel.IsCancellationRequested);

        if (unanswered.Count == 0)
        {
            offered = null;
            pnlFileNotice.Visible = false;
            lblFileNotice.Text = string.Empty;

            return;
        }

        var job = unanswered[0];
        var waiting = unanswered.Count - 1;

        offered = job;
        lblFileNotice.Text = $"{job.SenderNickname} is sending {job.FileName} ({FileSize.Describe(job.SizeBytes)})"
            + (waiting > 0 ? $" - {waiting} more waiting" : string.Empty);
        pnlFileNotice.Visible = true;
    }

    private void BtnFileSave_Click(object? sender, EventArgs e)
    {
        if (offered is not { } job)
        {
            return;
        }

        var folder = AskForFolder(job.FileName);

        if (folder is null)
        {
            // No folder chosen is not a refusal - the strip stays up, the bytes keep arriving, and the person
            // can decide properly instead of having lost the file.
            return;
        }

        unanswered.Remove(job);
        accepted.Add(job);
        ShowOffer();
        ShowFileProgress();

        _ = SaveReceivedAsync(job, Path.Combine(folder, job.FileName));
    }

    /// <summary>
    /// Moves a completed transfer from the spool to where the person said. Returns when the file is
    /// written, which for a file still arriving means whenever the last of it turns up.
    /// </summary>
    private async Task SaveReceivedAsync(FileTransferJob job, string path)
    {
        try
        {
            await Service.SaveReceivedFileAsync(job, path).ConfigureAwait(false);

            // Written on the window's thread with the line about it, not out here on the task's thread: this
            // dictionary is the transcript's own memory, and two writers to it is a bug nobody can see.
            OnUi(() =>
            {
                savedTo[job.Id] = path;
                SetStatus($"saved {job.FileName} to {Path.GetDirectoryName(path)}");
            });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException)
        {
            OnUi(() =>
            {
                accepted.Remove(job);
                SetStatus(ex.Message);

                // A folder that would not have it is not a lost file: the bytes are still in Lantern's own
                // area, waiting. So the offer comes back and the person is asked where - which is the whole
                // recovery, and the difference between "read-only folder" meaning "try the Documents folder
                // instead" and meaning "that file is gone".
                //
                // Not when the transfer itself was cancelled: that file never arrived whole, there is nothing
                // in the spool worth a second folder, and offering it again would be offering a button to
                // nothing.
                if (!job.Cancel.IsCancellationRequested && !unanswered.Contains(job))
                {
                    unanswered.Add(job);
                    ShowOffer();
                }
            });
        }
        catch (OperationCanceledException)
        {
            // The transfer was stopped, which is said elsewhere and louder.
        }
    }

    private void BtnFileDecline_Click(object? sender, EventArgs e)
    {
        if (offered is not { } job)
        {
            return;
        }

        unanswered.Remove(job);
        ShowOffer();

        // Cancelling the job *is* the decline: the spool is thrown away and the sender is told, both of which
        // belong to the transfer rather than to this window.
        stoppedHere.Add(job);
        job.CancelTransfer();
        SetStatus($"turned down {job.FileName}");

        // Straight away rather than on the next tick: a bar left at 3% of a file that was just thrown away is
        // a bar telling a lie about a file nobody is receiving any more.
        ShowFileProgress();
    }

    private void BtnFileStop_Click(object? sender, EventArgs e) => StopCurrentFile();

    /// <summary>
    /// Stops the file the bar is about. Public for the same reason <see cref="OpenTranscriptLineAtCaret" />
    /// is: it is what a control does, written down where it can be called without a mouse.
    /// </summary>
    public void StopCurrentFile()
    {
        if (shown is { } job && Moving(job))
        {
            stoppedHere.Add(job);
            job.CancelTransfer();
            accepted.Remove(job);
            SetStatus($"stopped {job.FileName}");
            ShowFileProgress();
            ShowOffer();
        }
    }

    /// <summary>
    /// Asks for a folder to put an incoming file in; null means none was chosen. The file keeps its own
    /// name inside it - a receiver choosing a whole folder is saying where, not what, which is also the only
    /// thing that works when three files arrive in the same minute.
    /// </summary>
    protected virtual string? AskForFolder(string fileName)
    {
        using var picker = new FolderBrowserDialog
        {
            Description = $"Where should {fileName} go?",
            UseDescriptionForTitle = true,
        };

        return picker.ShowDialog(this) == DialogResult.OK ? picker.SelectedPath : null;
    }

    /// <summary>What the offer strip says, or empty when nothing is being offered.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string FileOfferText => pnlFileNotice.Visible ? lblFileNotice.Text ?? string.Empty : string.Empty;

    /// <summary>The percentage on the bar, or -1 when no file is in flight.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public int FileProgressPercent => progressFile.Visible ? (int)Math.Round(progressFile.Value * 100.0 / progressFile.Maximum) : -1;

    /// <summary>What the bar is labelled with - which file, how far, and how many others are behind it.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string FileProgressText => lblFileProgress.Visible ? lblFileProgress.Text ?? string.Empty : string.Empty;

    /// <summary>
    /// True while the bar is running without a number. A picture's bytes travel in one frame, so there is no
    /// fraction to report - but there is something happening, and that is worth showing on its own.
    /// </summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool IsProgressRunningBlind => progressFile.Visible && progressFile.Style == ProgressBarStyle.Marquee;

    /// <summary>True while the Stop button is offering to stop something.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool CanStopFile => btnFileStop.Visible;

    /// <summary>How many files this window has moving, in either direction.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public int FilesInFlight => inFlight.Count(Moving);

    // ------------------------------------------------------------- F7: opening a picture

    /// <summary>
    /// F7: a thumbnail is 160 pixels; the photo is not. Double-clicking anywhere on a photo's entry - its
    /// headline, its caption or the thumbnail itself - opens the picture itself (F14), because "share a photo"
    /// that nobody can actually look at is only half a feature.
    /// </summary>
    /// <summary>
    /// The card's download button, in the transcript's own pixels, with the span it belongs to.
    /// </summary>
    /// <remarks>
    /// RTF measures a picture in twips at 96 dots to the inch, so the box the card was written into is this many
    /// dots on this screen - the same rule <see cref="PictureAtPixel"/> uses for a photograph, for the same reason:
    /// past a picture's middle the control stops reporting the picture's character, so the pixels have to be asked
    /// directly. Asking is cheap because the card's box was measured once, when it was drawn.
    /// </remarks>
    private (FileSpan Span, Rectangle Button)? DownloadAt(Point at)
    {
        var each = rtbChat.DeviceDpi / 96d;

        var across = (int)Math.Round(FileCard.Width * each);
        var down = (int)Math.Round(FileCard.Height * each);

        foreach (var span in files)
        {
            if (span.Cell < 0)
            {
                continue;
            }

            var corner = rtbChat.GetPositionFromCharIndex(span.Cell);

            if (at.X < corner.X || at.X >= corner.X + across || at.Y < corner.Y || at.Y >= corner.Y + down)
            {
                continue;
            }

            var button = new Rectangle(
                corner.X + (int)Math.Round(FileCard.Button.Left * each),
                corner.Y + (int)Math.Round(FileCard.Button.Top * each),
                (int)Math.Round(FileCard.Button.Width * each),
                (int)Math.Round(FileCard.Button.Height * each));

            if (at.X >= button.Left && at.X < button.Right && at.Y >= button.Top && at.Y < button.Bottom)
            {
                return (span, button);
            }
        }

        return null;
    }

    /// <summary>A left click on a card's button asks where to put that file, the same way the menu does.</summary>
    private void RtbChat_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || DownloadAt(e.Location) is not { } target)
        {
            return;
        }

        _ = SaveSharedAtAsync(target.Span.Start);
    }

    /// <summary>The pointer turns into a hand over the button, so the target says what it is before it is used.</summary>
    private void RtbChat_MouseMove(object? sender, MouseEventArgs e)
        => rtbChat.Cursor = DownloadAt(e.Location) is not null ? Cursors.Hand : Cursors.IBeam;

    private void RtbChat_MouseDoubleClick(object? sender, MouseEventArgs e)
    {
        var caret = rtbChat.GetCharIndexFromPosition(e.Location);

        var picture = pictures.LastOrDefault(s => caret >= s.Start && caret < s.End)
            ?? PictureAtPixel(e.Location);

        if (picture is not null)
        {
            OpenPicture(picture.Picture);
        }
    }

    /// <summary>
    /// The picture whose thumbnail is drawn under this pixel, if there is one.
    /// </summary>
    /// <remarks>
    /// <para>
    /// "not every time I double click a image shared in the transcript can open the image viewer window, sometimes
    /// there is no reaction at all." It was true, and which times it was true is the interesting part. A picture in
    /// a RichTextBox is one character, and the control is asked which character a click is on. Measured on a
    /// 140 x 90 thumbnail, sitting alone on its own line at the end of its entry: every click in the left 100 pixels
    /// reported the picture's own character, and every click in the right 35 of them reported the character after
    /// it. The character after it is one past the end of the entry, so the rule for opening a picture - which is
    /// quite right to be strict, because a photo that opens when nobody pointed at it is worse than one that does
    /// not - read those clicks as not being on the photo at all. Nothing happened, and whether anything happened
    /// depended on where the hand landed within a photograph, which is not a thing anybody can see happening.
    /// </para>
    /// <para>
    /// So the question is asked of the pixels too, in the box the thumbnail was written into. That is why the span
    /// remembers the box: it is knowable once, when the picture is drawn, and asking again would mean decoding the
    /// photograph to measure it on every double click.
    /// </para>
    /// <para>
    /// The box is the photograph and not the line it is on, which is what keeps the empty band under a tall photo
    /// doing nothing: that band belongs to the photo's line but not to the photo, and a click there is a click on
    /// nothing.
    /// </para>
    /// </remarks>
    private PictureSpan? PictureAtPixel(Point at)
    {
        // RTF measures a picture in twips at 96 dots to the inch, so the box the transcript asked for is this many
        // dots on this screen.
        var each = rtbChat.DeviceDpi / 96d;

        return pictures.LastOrDefault(picture => picture.Cell >= 0 && Covers(picture, at, each));
    }

    private bool Covers(PictureSpan picture, Point at, double each)
    {
        var corner = rtbChat.GetPositionFromCharIndex(picture.Cell);

        return at.X >= corner.X
            && at.X < corner.X + Math.Round(picture.Across * each)
            && at.Y >= corner.Y
            && at.Y < corner.Y + Math.Round(picture.Down * each);
    }

    // ------------------------------------------------------ saving a shared thing
    //
    // F7/F8 asked how a picture or a file gets INTO a room; this is the other direction. A file being received
    // already asks where it should go, but only once, in the moment it arrives - and a person who wanted it in
    // their own folder, noticed some days later, or who wanted the photo they had already looked at, had no way
    // to say so. The transcript is where the thing lives, so that is where the asking happens: right click an
    // entry, choose Save, name the folder. The bytes are handed over by the same code the offer strip uses, so
    // there is not a second set of rules about where received files may be written.

    /// <summary>The entry the Save menu is pointed at, worked out as the menu opens.</summary>
    private PictureSpan? pointedPicture;

    private FileSpan? pointedFile;

    /// <summary>
    /// Which shared entry a position in the transcript falls in, if any.
    /// </summary>
    /// <remarks>
    /// The entry's own characters, and also a caret sitting on a line that begins inside the entry: somebody
    /// aiming at the end of a short caption, or just under a thumbnail, lands on the line break that ends the
    /// entry, and a menu that refuses across a two pixel gap is read as “this program cannot do it”. The double
    /// click keeps the stricter rule (<see cref="TryOpenPictureAt"/>) on purpose - opening a photo nobody clicked
    /// on is worse than doing nothing, whereas a menu that appears where the entry's line still is, is.
    /// </remarks>
    private (PictureSpan? Picture, FileSpan? File) SharedAt(int caret)
    {
        var lineStart = caret >= 0 && caret < rtbChat.TextLength
            ? rtbChat.GetFirstCharIndexFromLine(rtbChat.GetLineFromCharIndex(caret))
            : -1;

        bool Belongs(int start, int end) =>
            caret >= start && caret < end
            || (lineStart >= start && lineStart < end && caret < rtbChat.TextLength);

        return (pictures.LastOrDefault(s => Belongs(s.Start, s.End)),
            files.LastOrDefault(s => Belongs(s.Start, s.End)));
    }

    /// <summary>
    /// True when this window could put the bytes behind an entry somewhere else - which needs the bytes, which
    /// means they came IN. A file this window sent is already on this machine, and offering to save it back onto
    /// itself would be a button that does nothing.
    /// </summary>
    /// <summary>
    /// True when this window could put the bytes behind an entry somewhere.
    /// </summary>
    /// <remarks>
    /// A file that came IN is held in Lantern's own area, which is what the offer strip writes into. A file this
    /// window SENT is on this machine too, and v1.2 deliberately did not offer it back - "it is already here" -
    /// which turned out to be invisible: a right click that produces nothing at all cannot be told apart from a
    /// broken program, and was reported as one. Silence is not an answer, so the copy is offered now, from the
    /// path it was sent from, and a file that has moved since is said out loud instead of refused quietly.
    /// </remarks>
    private bool CanSave(FileSpan? span) =>
        span is not null && (CameIn(span) || sentFrom.ContainsKey(span.File.TransferId));

    /// <remarks>
    /// Asked of the id where both sides have one, because a nickname is not a person: two people answering to
    /// one name made the other one's file look like this window's own, and a card that believes it was sent from
    /// here has no button - it says nothing at all when it is clicked.
    /// </remarks>
    private bool CameIn(FileSpan? span) =>
        span is not null
        && transfers.TryGetValue(span.File.TransferId, out var job)
        && CameFromSomeoneElse(job);

    /// <summary>Whether this job's bytes came from somebody other than the person sitting at this window.</summary>
    private bool CameFromSomeoneElse(FileTransferJob job)
    {
        var mine = Service.OwnConnectionId;

        if (job.SenderId is { Length: > 0 } theirs && !string.IsNullOrEmpty(mine))
        {
            return !string.Equals(theirs, mine, StringComparison.Ordinal);
        }

        // A job from a build that said nothing about who sent it: the name is all there is, and two people
        // wearing it is a rarer failure than a window that cannot tell its own files from anybody else's.
        return !string.Equals(job.SenderNickname, Service.Nickname, StringComparison.Ordinal);
    }

    private void CtxTranscript_Opening(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        // Where the mouse is, unless the menu was raised some other way (the keyboard's menu key, a touch and
        // hold), in which case the caret is the only thing that knows what was pointed at.
        var point = rtbChat.PointToClient(Cursor.Position);
        var caret = rtbChat.ClientRectangle.Contains(point)
            ? rtbChat.GetCharIndexFromPosition(point)
            : rtbChat.SelectionStart;

        var (picture, file) = SharedAt(caret);

        if (picture is null && file is null)
        {
            // A menu can be raised without the mouse being where this control thinks it is - the keyboard's menu
            // key, a touch and hold, a touchpad that sends the click a beat late. Wherever the menu came from, the
            // control has a caret, and a right click puts that caret where the click happened. Ask it too before
            // deciding nothing was pointed at.
            (picture, file) = SharedAt(rtbChat.SelectionStart);
        }

        if (picture is null && rtbChat.ClientRectangle.Contains(point))
        {
            // The photo's own pixels, for the same reason a double click needs them: past its middle the control
            // stops reporting the picture's character. A menu is allowed to be generous about where an entry still
            // is, so it was never the thing that went wrong loudly - but the right third of a photograph could not
            // be saved either, which is the same fault wearing a quieter hat.
            picture = PictureAtPixel(point);
        }

        pointedPicture = picture;
        pointedFile = file;

        var arriving = pointedPicture is not null || CameIn(pointedFile);

        savePayloadMenuItem.Text = pointedPicture is not null
            ? "Save picture to…"
            : arriving ? "Save file to…" : "Save a copy to…";

        savePayloadMenuItem.Enabled = pointedPicture is not null || CanSave(pointedFile);

        // Nothing saveable here: no menu at all. A one-item menu with the item greyed out is the window
        // claiming it does not know what was right-clicked, when it knows exactly - it is a sentence.
        //
        // What it does say, in the bar, is where to click instead. "Right-click the file" producing nothing is
        // what this window used to do to a click a few pixels off, and the report came back as "right click not
        // working": the target of the gesture is not something anybody can be expected to guess.
        if (!savePayloadMenuItem.Enabled)
        {
            SetStatus("right-click the page, or the line, of a shared file to save it");
        }

        e.Cancel = !savePayloadMenuItem.Enabled;
    }

    private void SavePayloadMenuItem_Click(object? sender, EventArgs e) => _ = SaveSharedAtAsync(
        pointedPicture?.Start ?? pointedFile?.Start ?? rtbChat.SelectionStart);

    /// <summary>True when right-clicking this position in the transcript has something to offer.</summary>
    public bool CanSaveSharedAt(int caret)
    {
        var (picture, file) = SharedAt(caret);
        return picture is not null || CanSave(file);
    }

    /// <summary>
    /// Puts the shared picture or file at this position into a folder the person chooses.
    /// </summary>
    /// <returns>The path written, or null when nothing there can be saved or they changed their mind about the
    /// folder. Which of those it was is said in the status bar.</returns>
    public async Task<string?> SaveSharedAtAsync(int caret)
    {
        var (picture, file) = SharedAt(caret);

        if (picture is not null)
        {
            // The bytes are already in memory - that is what makes the thumbnail - so this needs no asking of
            // the service, and it writes what was sent rather than what the thumbnail was shrunk to.
            // The name the picture was sent under, in the folder chosen, over whatever wears it there - the same
            // rule the file card follows, and the same one Windows' own "Save as" follows. Two rules in one
            // window - a photo making "sunset (2).png" while a document replaces the one it met - is a rule
            // nobody can predict, and the predictable one is the one they already use everywhere else.
            var name = Path.GetFileName(picture.Picture.FileName);

            if (name.Length == 0)
            {
                name = "picture.png";
            }

            var to = AskForFolder(name) is { } folder ? Path.Combine(folder, name) : null;

            if (to is null)
            {
                return null;
            }

            try
            {
                File.WriteAllBytes(to, picture.Picture.Data);
                SetStatus($"saved {Path.GetFileName(to)}");
                return to;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // The folder is read-only, the disk is full, another program holds the file open. All of them
                // worth one line, and none of them a reason to lose the window.
                SetStatus($"{Path.GetFileName(to)} could not be saved: {ex.Message}");
                return null;
            }
        }

        if (CameIn(file) && transfers.TryGetValue(file!.File.TransferId, out var job))
        {
            var to = AskForFolder(job.FileName) is { } chosen ? Path.Combine(chosen, job.FileName) : null;

            if (to is null)
            {
                return null;
            }

            if (savedTo.TryGetValue(job.Id, out var already)
                && string.Equals(Path.GetDirectoryName(already), Path.GetDirectoryName(to), StringComparison.OrdinalIgnoreCase)
                && File.Exists(already))
            {
                // Not a refusal - a fact about where the bytes went, and about this window: it wrote that file
                // itself, so writing it again would put the same bytes where they already are. Asking for the
                // same file into the same folder twice is a person losing track of having already done it, and
                // the answer they want is the path, not a copy to compare against.
                //
                // Asked of File.Exists because it is only a fact while the file is there. Throw the saved copy
                // away and ask again, and the window that answers "already saved at D:\notes.txt" about a file
                // that does not exist is worse than the one that tries: v1.2's own checklist asks for this case
                // (save, delete the folder, save again) and the answer it wants is "it writes where you say now".
                SetStatus($"{job.FileName} is already saved at {already}");
                return already;
            }

            // The offer strip's own way of writing a received file out, reasons included: a file that is still
            // in Lantern's area is written, one that was thrown away says so rather than writing nothing and
            // keeping quiet about it.
            await SaveReceivedAsync(job, to);

            if (!File.Exists(to))
            {
                return null;
            }

            savedTo[job.Id] = to;
            return to;
        }

        // One of this window's own files: the copy comes off the disk it was sent from.
        if (file is not null && sentFrom.TryGetValue(file.File.TransferId, out var from))
        {
            return SaveACopyFrom(file, from);
        }

        // Reached by the card's own button, which - unlike the menu - does not ask first whether there is
        // anything to do. The bytes are not in this window's hands and never were: an entry replayed from a
        // transcript this machine kept, a file this window declined, a transfer that ended before it was asked
        // for. Every one of them looks like a button that does nothing, which is exactly what it is.
        if (file is not null)
        {
            SetStatus($"cannot save {file.File.FileName}: this window has no copy of it");
        }

        return null;
    }

    /// <summary>
    /// Copies a file this window sent into a folder the person chooses.
    /// </summary>
    /// <remarks>
    /// Read from where it was sent from, because that is the only place Lantern has these bytes: the sender never
    /// buffered what it streamed. If the original has been moved or deleted in the meantime the bar says which
    /// file and where it was last - a menu item that fails quietly is the exact thing this branch exists to stop.
    /// </remarks>
    private string? SaveACopyFrom(FileSpan span, string from)
    {
        if (!File.Exists(from))
        {
            SetStatus($"cannot copy {span.File.FileName}: it is not at {from} any more");
            return null;
        }

        // The bare name, because a name is what a peer may have written, and "..\..\..\startup\thing.exe" is a
        // name as far as a frame is concerned. A folder the person chose is not an invitation to write outside it.
        var name = Path.GetFileName(span.File.FileName);

        if (name.Length == 0)
        {
            name = "file";
        }

        var to = AskForFolder(name) is { } folder ? Path.Combine(folder, name) : null;

        if (to is null)
        {
            return null;
        }

        if (string.Equals(Path.GetFullPath(from), Path.GetFullPath(to), StringComparison.OrdinalIgnoreCase))
        {
            // The folder chosen is the one the file is standing in. There is no copy to make and nothing to
            // overwrite - reading a file and writing it back over itself is a way to lose it, not a way to
            // keep it - so the honest answer is that it is already where the person asked for it.
            SetStatus($"{name} is already in that folder");
            return to;
        }

        try
        {
            File.Copy(from, to, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SetStatus($"{span.File.FileName} could not be saved: {ex.Message}");
            return null;
        }

        savedTo[span.File.TransferId] = to;
        SetStatus($"saved a copy of {Path.GetFileName(to)}");
        return to;
    }

    /// <summary>Opens the picture the caret is standing on, if the caret is standing on one.</summary>
    public void OpenPictureAtCaret() => TryOpenPictureAt(rtbChat.SelectionStart);

    /// <summary>
    /// Opens the picture written at <paramref name="caret"/>, and says whether there was one.
    /// </summary>
    /// <remarks>
    /// Separate from the mouse so the rule - transcript furniture that is not a picture does nothing - is
    /// answerable without a caret, a click and a window. Not by text: two photos from the same person in the
    /// same minute have the same headline, and the file name is in the caption but not in the thumbnail, so any
    /// text match gets one of them wrong. The span the entry was written into is the only thing that knows.
    /// </remarks>
    public bool TryOpenPictureAt(int caret)
    {
        foreach (var span in pictures)
        {
            if (caret >= span.Start && caret < span.End)
            {
                OpenPicture(span.Picture);
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Shows the picture in its own window (F14): bigger than the transcript can be, and scalable, because the
    /// thing a person double-clicks a thumbnail for is to see the photo.
    /// </summary>
    /// <remarks>
    /// Nothing is written to disk to do it. The bytes are already here, in the message - until now looking at a
    /// photo in a transcript also put a copy of it in a cache folder and asked the system's photo viewer, which
    /// is two surprises (a file nobody asked for, and a window that is not this program's) in the path of a
    /// double click. Getting the file out is still possible and is now a thing the person asks for, on the
    /// viewer's own Save button.
    /// <para>
    /// One window per picture, and a second double click on the same photo raises the window that is already
    /// open. A person comparing two photos wants two windows; a person who double-clicked the same one three
    /// times wants one.
    /// </para>
    /// </remarks>
    protected virtual void OpenPicture(PictureMessage picture)
    {
        ArgumentNullException.ThrowIfNull(picture);

        var already = viewers.FirstOrDefault(v => v.Picture.Id == picture.Id);

        if (already is not null)
        {
            if (already.WindowState == FormWindowState.Minimized)
            {
                already.WindowState = FormWindowState.Normal;
            }

            already.Activate();
            return;
        }

        try
        {
            var viewer = NewPictureViewer(picture);

            viewers.Add(viewer);
            viewer.FormClosed += (_, _) => viewers.Remove(viewer);

            // Owned, not modal: the room keeps talking while the photo is up, and a person reading a photo
            // while three people argue about it is the normal case, not the exception.
            viewer.Show(this);

            SetStatus($"showing {picture.FileName}");
        }
        catch (Exception ex) when (ex is IOException or OutOfMemoryException or ArgumentException or NotSupportedException)
        {
            // GDI+ reports an undecodable payload through most of those. The line stays in the transcript
            // either way, and the bar says what happened instead of the window dying on a click.
            SetStatus($"could not open {picture.FileName}: {ex.Message}");
        }
    }

    /// <summary>The window a picture is shown in. Overridden only so a test can build a subclass of it.</summary>
    protected virtual PictureViewerForm NewPictureViewer(PictureMessage picture) => new(picture);

    // ------------------------------------------------------------- transcript

    /// <summary>
    /// Shows an arriving message if it belongs to the room on screen. The service keeps transcripts
    /// for every room, so a notice about a room this window is not in - the one the host just closed,
    /// for instance - would otherwise be drawn as though it belonged here.
    /// </summary>
    private void ShowIncoming(Message message)
    {
        if (CurrentRoom is not { } room
            || !string.Equals(message.RoomName, room.Name, StringComparison.Ordinal))
        {
            return;
        }

        Append(message);
    }

    /// <summary>
    /// Appends one line to the transcript. Incoming traffic arrives here through
    /// <see cref="IChatService.MessageReceived"/>; something this window sent is appended directly,
    /// because there is no echo back from the service.
    /// </summary>
    protected void Append(Message message)
    {
        ArgumentNullException.ThrowIfNull(message);

        var start = TranscriptEnd;
        var content = TranscriptStyle.ContentColorFor(message);
        var notice = message.Kind == MessageKind.JOIN_LEAVE_NOTICE;

        // The day is named where it changes, once, rather than on every entry.
        WriteDay(message.SentAt);

        // F13: the headline on its line, the message on the next, in another colour. The line break belongs to
        // the content's colour rather than the headline's, so that selecting an entry and copying it out of the
        // transcript carries the message in one colour rather than a stray blue newline.
        // The headline is scaffolding and stays unformatted whatever the message inside it asked for: a join notice
        // cannot be styled, and a nickname that came out bold would look like the person shouting their own name.
        if (notice)
        {
            WriteNoticeLine(message);
        }
        else
        {
            WriteHeadline(message);
        }
        WriteRun(Environment.NewLine, content);

        // The words of an entry hang under the name above them. The gutter is asked for after the line break that
        // ends the scaffolding's own paragraph, because an indent belongs to the paragraph it is set on: asking one
        // line early indented the headline instead, and the entry landed flush with the margin as if nothing had
        // been asked at all.
        pendingIndent = notice ? 0 : TranscriptStyle.BodyGutter;

        if (message is FileMessage)
        {
            // Nothing written between the headline and the card. The card says what the sentence used to - the
            // name, the size, what the file is - and it carries the button, which a sentence cannot.
        }
        else if (message is PictureMessage shown)
        {
            // The same caption shape for a photograph: the mock's attachment reads "whiteboard.jpg · picture", and
            // the window used to write "[image] whiteboard.jpg (70 bytes)".
            WriteContentRun(TranscriptStyle.FileName(shown), content, null);
            WriteRun(TranscriptStyle.PictureNote(shown), TranscriptStyle.NoteColor);
        }
        else
        {
            WriteContentRun(notice ? string.Empty : TranscriptStyle.Content(message), content, (message as TextMessage)?.Styles);
        }

        if (message is PictureMessage picture)
        {
            // The entry's lines come first and the thumbnail under them, so a picture that turns out not
            // to be a picture at all still leaves its entry in the transcript (see RtfPicture).
            WriteRun(Environment.NewLine, content);

            // Where the thumbnail's own character goes, and how big a box it is drawn in: both are only knowable
            // here, in the moment of writing it, and both are needed later to point at it.
            var cell = -1;
            var across = 0;
            var down = 0;

            if (RtfPicture.InlineFor(picture) is { } shot)
            {
                cell = TranscriptEnd;
                across = shot.Across;
                down = shot.Down;

                AppendRtf(shot.Rtf);
            }

            pictures.Add(new PictureSpan(start, TranscriptEnd, picture, cell, across, down));
        }
        else if (message is FileMessage file)
        {
            // The card, for the same reason a photo gets a thumbnail: an entry should look like the thing it is,
            // and a person who wants it has something to point at rather than a sentence. It goes straight under
            // the name, on the next line: the line break that used to separate a caption from the picture is left
            // out, because the caption is inside the card now and the break would be a blank row between a name
            // and the thing that name shared - which reads as two entries rather than one.
            // The card goes in before the span is closed, so the clicks that land on it - the right click that
            // offers the file, the left click on its button - belong to this file.
            var cell = -1;
            var across = 0;
            var down = 0;

            var onThisScreen = rtbChat.DeviceDpi / 96d;

            if (FileCard.InlineFor(file.FileName, TranscriptStyle.FileNote(file), CardNameFace(), CardNoteFace(), onThisScreen) is { } rtf)
            {
                cell = TranscriptEnd;
                across = FileCard.Width;
                down = FileCard.Height;

                AppendRtf(rtf);
            }

            files.Add(new FileSpan(start, TranscriptEnd, file, cell, across, down));
        }

        WriteRun(Environment.NewLine, content);

        // Back to the left for whatever comes next: an entry that hangs its words under a name is one paragraph, and
        // the day divider and the entry after it are not.
        rtbChat.SelectionAlignment = HorizontalAlignment.Left;
        pendingIndent = 0;

        rtbChat.ScrollToCaret();

        if (message.Kind == MessageKind.JOIN_LEAVE_NOTICE)
        {
            ShowMembers();
        }
    }

    /// <summary>
    /// Appends text at the end of the transcript in one colour. Every byte the transcript is made of comes
    /// through here, which is what makes “every message has a headline in one colour and its content in
    /// another” a property of the window rather than of the messages that happened to be sent.
    /// </summary>
    /// <summary>
    /// Writes the words of an entry, with any emoji put in as small colour pictures.
    /// </summary>
    /// <remarks>
    /// Only the content of an entry goes through this, not the headline: a coloured face in the middle of a
    /// sentence is what was asked for, and redrawing every line in the room as a string of images would make the
    /// transcript a mosaic for the sake of a nickname. When there is no colour renderer on the machine - no emoji
    /// font, or Skia could not open it - this is simply <see cref="WriteRun"/> again, and the message reads the way
    /// it did in v1.4: an outline face rather than no face.
    /// </remarks>
    private void WriteContentRun(string text, Color color, IReadOnlyList<StyledRun>? styles = null)
    {
        // How tall the tallest letters of this entry are, in dots, which is how tall a face standing in it has to be
        // drawn a box for. RichEdit puts a picture at the top of its line and leaves it there whatever else is on the
        // line, so a face has to carry its own way down to where the letters stop - see ColorEmoji.InlineRtf.
        //
        // Zero, and not the room's own height, to begin with: an entry written wholly in small words has its letters
        // stopping where the small words stop, and a face stood at the height the room would have used hangs four dots
        // under the feet it was meant to be level with. The room's height is the fallback for an entry with no words
        // in it at all - a face sent by itself - which is what the loop below already says about a face.
        var tallest = 0;

        foreach (var (stretch, run) in StyledRun.Split(text, styles))
        {
            // Only the runs with words in them. A run that is nothing but a face does not set the height of a line:
            // measured, a line of Small words with an ordinary-sized face on it was laid out for the Small words and
            // the face was expected to stand where they stand, whatever its own font thought it was entitled to.
            if (!ColorEmoji.Split(stretch).Any(piece => !piece.Emoji))
            {
                continue;
            }

            using var worn = TranscriptStyle.RunFont(rtbChat.Font, run);

            tallest = Math.Max(tallest, worn?.Height ?? rtbChat.Font.Height);
        }

        if (tallest == 0)
        {
            tallest = rtbChat.Font.Height;
        }

        // The screen this entry is being written on, in the one unit that matters to a picture: a face is painted in
        // dots, asked for in dots, and only the box it is put into is measured in the 96-to-the-inch pixels RTF
        // counts in - which on a scaled screen is not the same thing at all.
        var each = rtbChat.DeviceDpi / 96d;

        // Styling first, then faces, so that a face inside a bold run is still one face and not a run that gave up
        // halfway. The styling owns the character counts; the faces are drawn inside whichever stretch they fall in.
        foreach (var (stretch, run) in StyledRun.Split(text, styles))
        {
            var runColor = TranscriptStyle.RunColour(run) ?? color;
            using var runFont = TranscriptStyle.RunFont(rtbChat.Font, run);

            // Per run, and off the run's font rather than the control's. A face in the transcript is a picture, and a
            // picture is as tall as it is told to be: an outline glyph grows with its font because the font does the
            // growing, a PNG grows only if whoever wrote it asked. Taking the size once for the whole message left a
            // Large face arriving at the ordinary size - a message that stopped saying what it said on the way in.
            var pixels = GlyphPixels(runFont ?? rtbChat.Font);

            foreach (var (piece, emoji) in ColorEmoji.Split(stretch))
            {
                if (emoji && ColorEmoji.InlineRtf(piece, pixels, tallest, each) is { } rtf)
                {
                    AppendRtf(rtf);
                }
                else
                {
                    WriteRun(piece, runColor, runFont);
                }
            }
        }
    }

    /// <summary>
    /// How tall a colour face is drawn in one run, in dots on this screen.
    /// <para>
    /// The height of the run's own line, because that is what the old arithmetic came to on the screen it was
    /// counted on: an ordinary run's line is 18 dots at 96 to the inch, and the rule was written as
    /// <c>run.Height * 18 / line</c> - the 18 standing for the room's own line. Dividing by the room's line is what
    /// made the answer come out 18 whatever the screen was, so a face on a 125 percent screen was painted 18 dots and
    /// then drawn by the control at 22.5, which is the size it should have been painted at and was only ever got by
    /// accident. Saying <c>run.Height</c> says the same thing at 96 dots and the right thing everywhere else, and the
    /// face keeps step with the words it is written between at every size - a Large face large, a small one small,
    /// and not the whole room's faces cut to one size because the control has only one font of its own.
    /// </para>
    /// </summary>
    private static int GlyphPixels(Font run)
        => Math.Max(12, run.Height);

    /// <remarks>
    /// The font is set on every run rather than only on the styled ones, for the same reason the colour is: a RichTextBox
    /// carries the last thing you set into whatever comes next, so a bold line that did not put the plain font back would
    /// write the rest of the room in bold.
    /// </remarks>
    /// <summary>
    /// The day, written once where the day changes: named in the middle of the card, in the scaffolding's ink.
    /// </summary>
    /// <remarks>
    /// This is where the date went when it left the headline of every entry. A transcript that says "21:04" forty
    /// times cannot answer "was that today?"; a transcript that says "Saturday, 7 March" once, where the day turns,
    /// answers it and leaves the conversation quiet.
    /// </remarks>
    private void WriteDay(DateTime sentAt)
    {
        if (lastDayNamed.HasValue && lastDayNamed.Value.Date == sentAt.Date)
        {
            return;
        }

        lastDayNamed = sentAt.Date;

        rtbChat.SelectionAlignment = HorizontalAlignment.Center;
        WriteRun(TranscriptStyle.Day(sentAt), TranscriptStyle.HeadlineColor);
        WriteRun(Environment.NewLine, TranscriptStyle.HeadlineColor);
    }

    /// <summary>The day the transcript last named, or nothing if it has been cleared and starts again.</summary>
    private DateTime? lastDayNamed;

    /// <summary>
    /// How far the runs written next stand in from the edge: the gutter an entry's words hang at, and nothing for
    /// scaffolding. It is a field rather than one call to <see cref="RichTextBox.SelectionIndent"/> because setting
    /// the selection - which every write does, to get to the end - discards the formatting pending on it.
    /// </summary>
    private int pendingIndent;

    /// <summary>
    /// Who and when, at the top of an entry: the name in the window's own bold, the clock in the colour that recedes.
    /// </summary>
    /// <remarks>
    /// The name is bold because the window decided so. Nothing else about the scaffolding is formatted: a nickname
    /// that came out in the italic its message happened to ask for would look like somebody shouting their own name,
    /// and a headline that took a message's colour would make that colour mean two things at once.
    /// </remarks>
    private void WriteHeadline(Message message)
    {
        // Asked for by name, not left over from whatever stood above: a day divider and a notice both stand in the
        // middle of the card, and a rich text box hands a paragraph the alignment that was set when its line break
        // was written - so an entry that wants the edge has to say so.
        rtbChat.SelectionAlignment = HorizontalAlignment.Left;
        pendingIndent = 0;

        var name = TranscriptStyle.HeadlineName(message);

        if (name.Length > 0)
        {
            // The sender's mark, standing in the gutter their words already hang under. It is the same
            // disc the people column paints - one person, one mark - and it is written as a picture because
            // a shape cannot live inside a rich text box any other way. Null means GDI+ could not encode it,
            // and an entry without its mark is still an entry: the name simply starts at the edge of the
            // gutter instead of beside the disc.
            if (PersonMark.InlineFor(MarkOf(message), message.SenderNickname, rtbChat.DeviceDpi / 96d) is { } mark)
            {
                AppendRtf(mark);
                WriteRun(" ", TranscriptStyle.HeadlineColor);
            }

            WriteRun(name, TranscriptStyle.NameColor, NamesFace());

            // The tag, when this author is one of two people in the room with this name - the same four digits the
            // people column is showing them with, in the ink the clock is written in, because it is said about the
            // name rather than being part of it. An entry from somebody who has since left carries no tag: the room
            // no longer holds the other one of them, and a tag with nothing to be told apart from would be a
            // mystery rather than a distinction.
            var tag = TagOf(message);

            if (tag.Length > 0)
            {
                WriteRun($" {tag}", TranscriptStyle.HeadlineColor);
            }

            WriteRun(" ", TranscriptStyle.HeadlineColor);
        }

        WriteRun(TranscriptStyle.HeadlineClock(message), TranscriptStyle.HeadlineColorFor(message));
    }

    /// <summary>
    /// The faces a shared file's card is written in: the transcript's own font, bold for the name and a step
    /// smaller for what the file is. Taken from the control rather than chosen, so the words on a card are the
    /// same words as the sentences around them - and disposed with the window, like the other faces.
    /// </summary>
    private Font? cardNameFace;

    private Font? cardNoteFace;

    private Font CardNameFace()
        => cardNameFace ??= new Font(rtbChat.Font, FontStyle.Bold);

    private Font CardNoteFace()
        => cardNoteFace ??= new Font(rtbChat.Font.Name, rtbChat.Font.SizeInPoints - 1.5f);

    /// <summary>The face a sender's name is written in: the transcript's own, bold.</summary>
    private Font? namesFace;

    private Font NamesFace()
        => namesFace ??= new Font(rtbChat.Font, FontStyle.Bold);

    /// <summary>
    /// A join, a leave, a removal: not somebody talking, so it stands in the middle of the card on one line, the
    /// words and then the time, as the mockup draws them.
    /// </summary>
    /// <remarks>
    /// The mockup puts these in a chip. A rich text box cannot paint a shape behind a line of text, so the position
    /// is taken from the mockup and the chip is not: an increment that can paint a band behind the words will find
    /// them already where they belong.
    /// </remarks>
    private void WriteNoticeLine(Message message)
    {
        rtbChat.SelectionAlignment = HorizontalAlignment.Center;
        pendingIndent = 0;

        WriteRun(TranscriptStyle.Content(message), TranscriptStyle.NoticeContentColor);
        WriteRun($" · {TranscriptStyle.HeadlineClock(message)}", TranscriptStyle.NoticeHeadlineColor);
    }

    private void WriteRun(string text, Color color, Font? font = null)
    {
        rtbChat.SelectionStart = rtbChat.TextLength;
        rtbChat.SelectionLength = 0;

        // Setting the selection throws away the insertion formatting that was pending on it, so the indent an entry
        // asked for is put back with every move rather than once before the paragraph.
        rtbChat.SelectionIndent = pendingIndent;
        rtbChat.SelectionColor = color;
        rtbChat.SelectionFont = font ?? rtbChat.Font;
        rtbChat.AppendText(text);
    }

    /// <summary>
    /// Empties the transcript and forgets where the entries in it were. Both halves are needed: an entry that is no
    /// longer on screen but is still in <see cref="pictures"/> would be opened by the click that lands on whatever
    /// replaced it at that position.
    /// </summary>
    /// <remarks>
    /// What is NOT cleared is what this window knows about the files themselves - which transfers it has, which one
    /// it sent, and where it already wrote one out. Those are facts about files, not about the text on screen, and a
    /// transcript is redrawn every time a room is entered. Forgetting them there was the window quietly taking the
    /// save offer away from a file it still had, and forgetting where it had already put it (v1.3.1).
    /// </remarks>
    private void ClearTranscript()
    {
        rtbChat.Clear();
        pictures.Clear();
        files.Clear();

        // and the calendar with it: the next entry names its day again.
        lastDayNamed = null;
    }

    /// <summary>
    /// Writes RTF into the transcript at the end.
    /// <para>
    /// The transcript is read-only, and a read-only RichTextBox refuses an insertion made through
    /// <see cref="RichTextBox.SelectedRtf"/> without complaining - which is how a picture can be sent,
    /// broadcast, received, decoded and then simply not appear. <see cref="RichTextBox.ReadOnly"/> is a
    /// promise about the keyboard rather than about this code, so it is lifted for the insertion and put
    /// back whether or not the insertion worked.
    /// </para>
    /// </summary>
    private void AppendRtf(string rtf)
    {
        var wasReadOnly = rtbChat.ReadOnly;
        rtbChat.ReadOnly = false;

        try
        {
            rtbChat.SelectionStart = rtbChat.TextLength;
            rtbChat.SelectionLength = 0;
            rtbChat.SelectedRtf = rtf;
        }
        finally
        {
            rtbChat.ReadOnly = wasReadOnly;
        }
    }

    // ------------------------------------------------------------------ menu

    /// <summary>
    /// Room management is host-only; clients see the menu items but cannot use them. The buttons in the header
    /// are greyed the same way (<see cref="HostForm"/>), so there is no way to ask for a room that ends in
    /// nothing happening, and no way that is not visible.
    /// </summary>
    protected void SetRoomEditingEnabled(bool enabled)
    {
        newRoomMenuItem.Enabled = enabled;
        renameMenuItem.Enabled = enabled;
        deleteRoomMenuItem.Enabled = enabled;
    }

    /// <summary>
    /// Edit ▸ New room. The base form says who can: a client is looking at somebody else's rooms, and a
    /// request it is not allowed to make is refused in the bar rather than swallowed.
    /// </summary>
    protected virtual void NewRoomMenuItem_Click(object? sender, EventArgs e)
        => SetStatus("only the host can create rooms");

    protected virtual void RenameMenuItem_Click(object? sender, EventArgs e)
        => SetStatus("only the host can rename rooms");

    /// <summary>Edit ▸ Delete room. Same refusal, same reason.</summary>
    protected virtual void DeleteRoomMenuItem_Click(object? sender, EventArgs e)
        => SetStatus("only the host can delete rooms");

    private void ClearChatMenuItem_Click(object? sender, EventArgs e) => ClearTranscript();

    private void AboutMenuItem_Click(object? sender, EventArgs e) => ShowAbout();

    /// <summary>
    /// Help ▸ About: who this program is, which build of it is running, and what it is for.
    /// <para>
    /// A window of this program rather than a message box, so that it is drawn in the same inks as the rest of the
    /// window and can be measured like the rest of it - and so that the version it states is read off the build
    /// rather than typed out beside the code that shows it. The text it replaced claimed this was a development
    /// build whose messages travel over a local loopback and not over Bluetooth, and that stopped being true when
    /// the radio started being used; a sentence written next to the code that shows it is how that happens.
    /// </para>
    /// </summary>
    protected virtual void ShowAbout()
    {
        using var box = new AboutDialog();

        box.ShowDialog(this);
    }

    private void QuitMenuItem_Click(object? sender, EventArgs e) => OnQuitRequested();

    /// <summary>File ▸ Quit. The asking happens in <see cref="OnFormClosing"/>, the stopping in <see cref="OnFormClosed"/>.</summary>
    protected virtual void OnQuitRequested() => Close();

    /// <summary>
    /// How long this window will stand still for a chat that is packing up. Half a second, because that is
    /// about how long a window that has already been told to close may be seen thinking before it looks
    /// broken — and a Bluetooth channel routinely wants more than that to say goodbye.
    /// </summary>
    private static readonly TimeSpan ClosingGrace = TimeSpan.FromMilliseconds(500);

    /// <summary>
    /// Stopping the chat, which this window started on the way out and which may still be going when the
    /// window has gone. Whoever owns this window (the start screen, or the process on its way out) is the
    /// one that decides how long to wait for it; the window itself does not.
    /// </summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Task StoppingChat { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// Why this window closed, in the words the start screen repeats back: <c>null</c> when the person
    /// asked for it, and the reason when something else did — losing a host is not the same news as
    /// leaving, and a start screen that comes back silently looks like a start screen that was never left.
    /// </summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string? ClosingExplanation { get; protected set; }

    /// <summary>
    /// Whether the user really means it. The host window asks, because everybody else is connected to
    /// it.
    /// </summary>
    protected virtual bool ConfirmClosing() => true;

    /// <summary>
    /// The question is asked here rather than on the menu item, because the ✕ on the title bar and
    /// Alt+F4 come through here as well - and a host closing the window disconnects everybody, which is
    /// not something a keystroke should be able to skip past.
    /// </summary>
    /// <summary>
    /// Saying what the format tools are set to, once the window is actually on the screen.
    /// <para>
    /// The tools are stated during Show as well, and stating them there is what made the size tool open on Large.
    /// For the moment between a RichTextBox's handle existing and the window's own font being pushed into its
    /// document, the empty box reports the ink at its caret in the size the screen's dots per inch implies: thirteen
    /// points on a 144-dpi display for a box whose own font is nine. A tool drawn from that reading offers a size
    /// nobody asked for, and it keeps offering it until the caret moves. Once the window has been shown the box
    /// agrees with itself, so the tools are stated again there.
    /// </para>
    /// </summary>
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);

        ShowToolStates();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!ConfirmClosing())
        {
            e.Cancel = true;
        }

        base.OnFormClosing(e);
    }

    /// <summary>
    /// The close box is as much an exit as File ▸ Quit, and a chat still running behind a closed window
    /// is a chat the user cannot stop: clients would keep their connection to a host with no face.
    /// </summary>
    /// <remarks>
    /// The chat is stopped here, on the way out, because a chat still running behind a closed window is a
    /// chat nobody can stop — and it is waited on only as long as <see cref="ClosingGrace"/>. That is the
    /// whole of the difference between a close that feels instant and a close that feels broken: the work
    /// is not skipped, it is handed over (see <see cref="StoppingChat"/>), and whoever owns this window
    /// decides whether the process may go before it is finished. The start screen waits before it lets a
    /// new chat start, and waits again before the program exits, so the host's room list still lands in
    /// the file (F9).
    /// </remarks>
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        base.OnFormClosed(e);

        // The status mark belongs to this window, and it is a handle: re-wearing it hands back the picture it
        // replaced, and going away hands back the last one.
        statusMark?.Dispose();
        statusMark = null;

        // Off the UI thread on purpose: awaiting on this thread would need the message loop that is
        // already on its way out, and blocking it directly would deadlock against the same loop.
        var service = Service;
        StoppingChat = Task.Run(async () =>
        {
            try
            {
                await service.ShutdownAsync().ConfigureAwait(false);
            }
            catch (Exception)
            {
                // The window is going away and there is nobody left to tell. The service reports what it
                // can while it is still up; a shutdown that cannot finish is not worth throwing over.
            }
        });

        try
        {
            StoppingChat.Wait(ClosingGrace);
        }
        catch (Exception)
        {
            // Already swallowed inside the task; a faulted shutdown must not be thrown at a window that is
            // on its way out of the screen.
        }
    }

    /// <summary>Scenario 6: the host has gone, so this window has nothing left to do.</summary>
    /// <remarks>
    /// The telling is split out for the same reason as the dialogs on the other windows: a modal sits in
    /// the middle of this method and stops a test reaching the rest of it. What is under test is that the
    /// status bar says why, and that the window steps aside rather than sitting there offering a Send
    /// button that can only fail.
    /// </remarks>
    protected virtual void OnConnectionLost(Exception error)
    {
        // The state first and the reason after it: the reason is for this moment and the state is for whoever
        // looks at the bar afterwards, when the box has been acknowledged and this window has stepped aside.
        SetStatus($"{ConnectionLostState} — {error.Message}");
        WearStatusMark(up: false);
        ClosingExplanation = error.Message;
        ShowConnectionLost(error);
        Close();
    }

    /// <summary>Telling the person, in a box they have to acknowledge.</summary>
    protected virtual void ShowConnectionLost(Exception error) => ConfirmDialog.ConnectionLost(this);
}
