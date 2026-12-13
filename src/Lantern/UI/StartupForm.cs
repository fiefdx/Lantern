using System.Drawing.Drawing2D;
using Lantern.Core;
using Lantern.Domain;
using Lantern.Storage;
using Lantern.Transport;

namespace Lantern.UI;

/// <summary>
/// The window the app opens with (Figure 2): enter a nickname, then either host a chat on this
/// machine or scan for and join one.
/// <para>
/// Whichever branch is taken, this window's job is to build exactly one <see cref="IChatService"/> and
/// hand it to a <see cref="ChatForm"/>. It is the only place in the app that knows whether the chat
/// runs over loopback or Bluetooth, and the only place that decides which role this process has.
/// </para>
/// </summary>
public partial class StartupForm : Form
{
    private readonly ITransportFactory transport;
    private readonly IKnownHosts? knownHosts;

    private IReadOnlyList<ServerEndpoint> discovered = [];
    private CancellationTokenSource? scan;

    /// <summary>The service the chat window currently away was built on, so it can be disposed once that window has gone.</summary>
    private IChatService? lastService;

    /// <summary>
    /// The last chat, still packing up. A Bluetooth channel can take seconds to let go, and that is a reason
    /// the next chat waits a moment, not a reason the window somebody just closed stays gone for that long.
    /// </summary>
    private Task? packingUp;

    /// <summary>
    /// The window a person sees: it decides the transport itself, from the radio and the environment. While the
    /// design surface is drawing it, <see cref="DesignTime"/> decides otherwise - loopback, and no history file -
    /// because a window that reaches for a Bluetooth radio the moment it is constructed is a window that makes
    /// Visual Studio wait for a driver.
    /// </summary>
    public StartupForm()
    {
        transport = DesignTime.Transport();
        knownHosts = DesignTime.KnownHosts();

        InitializeComponent();

        SetUp();
    }

    /// <summary>
    /// The same window over a transport somebody else chose, which is how the tests run it and how a
    /// second copy on one laptop is driven through the checklist (T4.1 D1).
    /// </summary>
    public StartupForm(ITransportFactory transport, IKnownHosts? knownHosts = null)
    {
        this.transport = transport ?? throw new ArgumentNullException(nameof(transport));
        this.knownHosts = knownHosts;

        InitializeComponent();

        SetUp();
    }

    /// <summary>
    /// Nickname from the account, an empty list of servers, and the transport said out loud. Both constructors
    /// come here, so the window on the design surface is the window that runs.
    /// </summary>
    private void SetUp()
    {
        AppIcon.Apply(this);

        StyleStartWindow();

        SayWhatWasFound();
        txtNickname.Text = Environment.UserName;
        lstServers.Items.Clear();

        // The transport is stated before anything is clicked. A machine on loopback will never find a
        // chat, and it should say so rather than leave somebody pressing Scan.
        SetStatus($"{transport.Description} — enter a nickname, then host or scan");
    }

    /// <summary>The trimmed nickname, valid because the form will not act without one.</summary>
    public string Nickname => ValidationRules.Normalize(txtNickname.Text);

    /// <summary>Chats this process is currently hosting, so the window can stop it.</summary>
    public ChatServer? Hosting { get; private set; }

    // ------------------------------------------------------------- hosting

    private async void BtnStartServer_Click(object? sender, EventArgs e)
    {
        if (!TryValidateNickname())
        {
            return;
        }

        if (!await LetsStartAnotherChatAsync())
        {
            return;
        }

        SetBusy(true);
        SetStatus("starting the server…");

        try
        {
            // Only the host owns a room list, so only the host is given somewhere to keep it (F9).
            var server = new ChatServer(transport.NewServer(ServerName), ServerName, roomStore: new JsonRoomStore());
            await server.StartAsync();
            Hosting = server;

            var service = new HostChatService(server, Nickname);
            await service.StartAsync();

            Open(NewHostWindow(service), service);
        }
        catch (Exception ex)
        {
            await StopHostingAsync();
            SetStatus($"could not host: {ex.Message}");
            Resume();
        }
    }

    /// <summary>The name clients see in their list: this machine, since no host name is asked for.</summary>
    private static string ServerName => Environment.MachineName;

    // ----------------------------------------------------------- discovering

    /// <summary>
    /// Scan, and while a scan is in flight, stop it. There is no Stop button in the figure, and there is
    /// no need for one: the button that started it is the one that says "Scanning…", and a radio inquiry
    /// takes long enough that the person standing there may change their mind.
    /// </summary>
    private async void BtnScan_Click(object? sender, EventArgs e)
    {
        if (scan is { } running)
        {
            running.Cancel();
            SetStatus("stopping the scan…");
            return;
        }

        if (!TryValidateNickname())
        {
            return;
        }

        scan = new CancellationTokenSource();
        lstServers.Items.Clear();
        SayWhatWasFound();
        SetBusy(true);
        btnScan.Enabled = true;              // still clickable, because it is now the cancel
        btnScan.Text = "Scanning…";
        SetStatus($"scanning {transport.Name}…");

        var client = transport.NewClient();

        try
        {
            discovered = await ServerBrowser.DiscoverAsync(
                ServerBrowser.DefaultTimeout,
                client,
                knownHosts,
                scan.Token);

            foreach (var endpoint in discovered)
            {
                // ServerEndpoint.ToString is its display name, which is what the list should show.
                lstServers.Items.Add(endpoint);
            }

            SayWhatWasFound();

            SetStatus(discovered.Count switch
            {
                0 when scan.IsCancellationRequested => "scan stopped",
                0 => "no Lantern chat found — is the other machine hosting, and is it paired?",
                _ when scan.IsCancellationRequested => $"scan stopped with {discovered.Count} chat(s) listed",
                _ => $"{discovered.Count} chat(s) found",
            });
        }
        catch (Exception ex)
        {
            SetStatus($"scan failed: {ex.Message}");
        }
        finally
        {
            (client as IDisposable)?.Dispose();
            EndScan();
        }
    }

    /// <summary>Puts the Scan button back and lets the window be used again.</summary>
    private void EndScan()
    {
        scan?.Dispose();
        scan = null;

        // Whatever the scan did, the next thing this button will be asked to do is look again.
        btnScan.Text = "Scan again";
        Resume();
    }

    /// <summary>Greyed things back on, and hands the Join button back if there is still something selected.</summary>
    private void Resume()
    {
        SetBusy(false);
        btnJoin.Enabled = lstServers.SelectedItem is not null;
    }

    // ---------------------------------------------------------------- joining

    private void BtnJoin_Click(object? sender, EventArgs e) => JoinSelected();

    /// <summary>
    /// Join the chat the list holds chosen.
    /// <para>
    /// The Join button and Enter while the list has the keyboard both come here, because they are two ways of asking
    /// for one thing.
    /// </para>
    /// <para>
    /// A double-click on a row used to come here as well, and it was asked to stop. Joining is the act that puts this
    /// window away and opens a chat on the end of somebody else's radio: that is worth one deliberate press of a
    /// button that says Join, and not worth whatever the second click of an impatient pair of clicks was meant for.
    /// Pointing chooses. The button, or Enter, commits.
    /// </para>
    /// </summary>
    private async void JoinSelected()
    {
        if (!TryValidateNickname())
        {
            return;
        }

        if (lstServers.SelectedItem is not ServerEndpoint endpoint)
        {
            SetStatus("select a chat to join first");
            return;
        }

        if (!await LetsStartAnotherChatAsync())
        {
            return;
        }

        SetBusy(true);
        SetStatus($"joining {endpoint}…");

        var client = new ChatClient(Nickname, transport.NewClient());

        try
        {
            await client.ConnectAsync(endpoint);

            // The machines worth offering next time are the ones this laptop has actually joined, since a
            // host is usually paired rather than discoverable (T4.1 D2).
            knownHosts?.Remember(endpoint);

            Open(NewClientWindow(client), client);
        }
        catch (Exception ex)
        {
            // Nothing was opened, so this window has to say why it is still here.
            await client.DisposeAsync();
            SetStatus($"could not join: {ex.Message}");

            // The row is still there and still selected: a machine that did not answer a minute ago is
            // worth another press, and making the person choose it again is a penalty for the friend's
            // switched-off laptop.
            Resume();
        }
    }

    /// <summary>
    /// A chosen chat makes the Join button worth having, and it also becomes what Enter means - while the list has
    /// the keyboard.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Enter belongs to the thing in front of it. The window's own default button is the one that starts a chat here,
    /// which is right while somebody is deciding, and wrong the moment they have pointed at a chat in the list and
    /// pressed Enter: that person means Join, and pressing Enter used to start hosting a chat on this machine
    /// instead. So the default follows the list while the list holds the keyboard, and goes back the moment the list
    /// loses it - Enter in the nickname box still means what it meant.
    /// </para>
    /// <para>
    /// This is the default button rather than a key handler because a list does not take Enter itself: the form
    /// takes it before the list is ever asked, which is the same reason a TextBox can put a newline where a ListBox
    /// cannot.
    /// </para>
    /// </remarks>
    private void LstServers_SelectedIndexChanged(object? sender, EventArgs e)
        => btnJoin.Enabled = lstServers.SelectedItem is not null;

    private void LstServers_Enter(object? sender, EventArgs e) => AcceptButton = btnJoin;

    private void LstServers_Leave(object? sender, EventArgs e) => AcceptButton = btnStartServer;

    // -------------------------------------------------------------- plumbing

    /// <summary>Blocks the actions and points at the nickname box when it is unusable.</summary>
    private bool TryValidateNickname()
    {
        var error = ValidationRules.NicknameError(txtNickname.Text);
        if (error is null)
        {
            SetStatus(string.Empty);
            return true;
        }

        txtNickname.Focus();
        txtNickname.SelectAll();
        SetStatus(error);
        return false;
    }

    /// <summary>Greyed out while a connection or a scan is in flight, so it cannot be started twice.</summary>
    private void SetBusy(bool value)
    {
        btnStartServer.Enabled = !value;
        btnScan.Enabled = !value;
        btnJoin.Enabled = false;
        lstServers.Enabled = !value;
        txtNickname.Enabled = !value;
        UseWaitCursor = value;
    }

    /// <summary>The window for a chat this machine hosts. Overridable because which window to show is a choice, not a law.</summary>
    protected virtual ChatForm NewHostWindow(IChatService service) => new HostForm(service);

    /// <summary>The window for a chat this machine has joined.</summary>
    protected virtual ChatForm NewClientWindow(IChatService service) => new ClientForm(service);

    /// <summary>
    /// Swaps this window for the chat window. Closing the chat window brings this one back: quitting a chat
    /// and quitting Lantern are different things, and the one that needs a decision — pairing, a host that
    /// is not switched on, a nickname typed wrong — should be reachable again without starting the program
    /// from the beginning.
    /// </summary>
    protected virtual void ShowChat(ChatForm chat)
    {
        chat.FormClosed += (_, _) => ChatWindowClosed(chat);
        chat.Show();
        Hide();
    }

    /// <summary>
    /// The chat window has gone, so this one is the screen again. Note what does <i>not</i> happen here:
    /// nothing waits for the service to finish stopping, or for the radio to finish letting go. That work is
    /// started, remembered in <see cref="packingUp"/>, and waited on by the two things that genuinely need
    /// it — starting another chat, and the process exiting.
    /// </summary>
    protected virtual void ChatWindowClosed(ChatForm chat)
    {
        var service = lastService;
        var server = Hosting;
        lastService = null;
        Hosting = null;

        packingUp = Task.Run(() => PackUpAsync(chat.StoppingChat, service, server));

        Show();
        WindowState = FormWindowState.Normal;
        BringToFront();
        Activate();
        txtNickname.Focus();

        SetStatus(chat.ClosingExplanation is { Length: > 0 } reason
            ? $"the chat ended: {reason}"
            : "the chat is closed — host one or join one");

        // Back to being usable, whatever the buttons were doing when the chat window took them away.
        EndScan();
    }

    /// <summary>Finishing with one chat: the window's own stopping, then the service it was built on, then the server.</summary>
    private static async Task PackUpAsync(Task stopping, IChatService? service, ChatServer? server)
    {
        await stopping;

        try
        {
            if (service is IAsyncDisposable asynchronously)
            {
                await asynchronously.DisposeAsync();
            }
            else
            {
                (service as IDisposable)?.Dispose();
            }
        }
        catch (Exception)
        {
            // A service that cannot be put away has nowhere left to be put, and the person is back at the
            // start screen with a working set of buttons.
        }

        try
        {
            if (server is not null)
            {
                await server.DisposeAsync();
            }
        }
        catch (Exception)
        {
            // As above. The transport releases what it can; a second chat is built from a new one anyway.
        }
    }

    /// <summary>How long the last chat is allowed to take letting go before this window says so out loud.</summary>
    private static readonly TimeSpan PackingUpGrace = TimeSpan.FromSeconds(8);

    /// <summary>
    /// Whether another chat may be started now. Usually an instant yes. It is the second chat in a row that
    /// needs the patience: the machine cannot listen on the same service twice at once, so a radio that has
    /// not finished unregistering the last one would answer the new attempt with a failure that reads like a
    /// broken Bluetooth rather than like an overlap.
    /// </summary>
    private async Task<bool> LetsStartAnotherChatAsync()
    {
        var still = Interlocked.Exchange(ref packingUp, null);

        if (still is null || still.IsCompleted)
        {
            return true;
        }

        SetBusy(true);
        SetStatus("the last chat is still packing up…");

        try
        {
            await still.WaitAsync(PackingUpGrace);
            return true;
        }
        catch (TimeoutException)
        {
            SetStatus("the last chat has not finished letting go — try again in a moment");
            Resume();
            return false;
        }
        catch (Exception)
        {
            return true;        // it finished, and whatever it was complaining about was reported by the service
        }
    }

    /// <summary>
    /// The last chat's room list is owed to the file (F9), and after this window closes there is no message
    /// loop left to finish the work on. Bounded, because a stuck disk is a worse bug than a room list one
    /// change out of date — the same bargain <see cref="ChatServer.StopAsync"/> makes.
    /// </summary>
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);

        if (e.Cancel)
        {
            return;
        }

        var still = Interlocked.Exchange(ref packingUp, null);

        if (still is { IsCompleted: false })
        {
            SetStatus("writing the room list…");

            try
            {
                still.Wait(TimeSpan.FromSeconds(5));
            }
            catch (Exception)
            {
                // Nothing is left to tell, and the process is going anyway.
            }
        }
    }

    /// <summary>
    /// Opening a chat window, and remembering the service it was built on: this window made that service, so
    /// this window is the one that puts it away once the chat window has stopped it (a joined chat left
    /// undisposed is an RFCOMM channel left open, and a radio only has a few of them).
    /// </summary>
    private void Open(ChatForm chat, IChatService service)
    {
        // F10 belongs to the composed program rather than to the window: a ChatForm on its own - in a test,
        // or in whatever gets built next - should not be making sounds that nobody asked for.
        chat.AttachSounds(new SoundNotifier());
        lastService = service;

        ShowChat(chat);
        EndScan();
    }

    private async Task StopHostingAsync()
    {
        var server = Hosting;
        Hosting = null;

        if (server is not null)
        {
            await server.DisposeAsync();
        }
    }

    private void SetStatus(string message)
        => lblStatus.Text = message.Length == 0 ? "Status: idle" : $"Status: {message}";

    /// <summary>
    /// What the status bar says, which is where this window puts every answer it has for a person - including
    /// the ones that arrive from a radio that is not there. Readable from outside because a program that only
    /// explains itself in a bar needs a way to be asked what it just said.
    /// </summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string StatusText => lblStatus.Text ?? string.Empty;
    // --------------------------------------------------------------- the look of the window

    /// <summary>How round this window's cards and marks are cut.</summary>
    private const int CardCorner = 8;

    /// <summary>How round the mark on the host card is cut.</summary>
    private const int MarkCorner = 9;

    /// <summary>Faces this window typesets for itself, and gives back when it closes.</summary>
    private readonly List<Font> faces = [];

    /// <summary>The program's own mark, taken from the icon file this window was built to show.</summary>
    private Image? markImage;

    /// <summary>
    /// The window's skin, from <c>docs/ui-design/Start screen@1x.png</c>: the program says its name and what it
    /// does, the nickname is asked for over a white field, and the two ways into a chat are two cards - each with a
    /// heading, a sentence about what its button does, and the button itself.
    /// </summary>
    /// <remarks>
    /// The faces are made from this window's own font rather than from a named family, so the start screen is
    /// typeset like the windows it opens; and they are disposed when the window closes, because a font is a handle.
    /// </remarks>
    private void StyleStartWindow()
    {
        var titleFace = Face(1.9f, FontStyle.Bold);
        var cardFace = Face(1.25f, FontStyle.Bold);
        var fieldFace = Face(1.2f, FontStyle.Regular);

        lblTitle.Font = titleFace;
        lblTitle.ForeColor = Palette.Heading;

        lblSubtitle.ForeColor = Palette.Body;

        lblNickname.Font = cardFace;
        lblNickname.ForeColor = Palette.Heading;

        lblHostHeading.Font = cardFace;
        lblHostHeading.ForeColor = Palette.Heading;
        lblHostHint.ForeColor = Palette.Body;

        lblJoinHeading.Font = cardFace;
        lblJoinHeading.ForeColor = Palette.Heading;
        lblServerList.ForeColor = Palette.Quiet;

        // A field with no border of its own, because it stands inside a card: a second frame inside a card reads as
        // a box inside a box. It has to be legible as somewhere to write, so the words go up a step.
        txtNickname.BackColor = Palette.Card;
        txtNickname.ForeColor = Palette.Body;
        txtNickname.Font = fieldFace;

        lstServers.Font = fieldFace;

        // The card that starts a chat carries the action; the card that joins one carries both of its buttons. The
        // sheet's rule is that the words say what the button does, and the sentence beside each button does that.
        DialogChrome.Primary(btnStartServer);
        DialogChrome.Primary(btnJoin);
        DialogChrome.Quiet(btnScan);

        ScaleStatusMark();
        DpiChanged += (_, _) => ScaleStatusMark();

        // The lantern by the program's name is the artwork, not the window-corner picture: an .ico is sized for a
        // title bar (32 dots) and this space is wider than that, so reading the icon here gives a blur with a shape
        // in it. The taskbar and the corner of the window keep the icon - that is what they are sized for.
        if (Logo.Current is { } artwork)
        {
            // The drawing belongs to Logo, not to this window: every window that shows the lantern asks the same
            // question and gets the same picture, and one window closing must not take it from the others - which
            // is also why it is not put in markImage, the field this window disposes when it goes away.
            picMark.Image = artwork;
        }
        else if (AppIcon.Current is { } icon)
        {
            markImage = icon.ToBitmap();
            picMark.Image = markImage;
        }
    }

    /// <summary>
    /// The dot in the status line, drawn at the size this window shows it at.
    /// <para>
    /// Two things about WinForms made the designer's dot arrive wrong: an image is not scaled when the form is
    /// scaled, and a status item left to its own devices *enlarges* the image it is given to the strip's image size.
    /// Measured, the seven-dot dot came out fourteen dots across in a twenty-two dot line - bigger than the words it
    /// stands beside, which is what it was reported for. The designer still says what the mark is at 96 dpi; this
    /// redraws it for the resolution the window is actually running at.
    /// </para>
    /// </summary>
    private void ScaleStatusMark()
    {
        var pixels = Math.Max(4, (int)Math.Round(StatusMark * (DeviceDpi / 96d)));

        var drawn = ToolIcons.Dot(pixels, Palette.StatusConnected);

        statusMark?.Dispose();
        statusMark = drawn;
        lblStatus.Image = drawn;
    }

    /// <summary>The dot this window owns, so that a redraw of it can hand back the one it replaced.</summary>
    private Image? statusMark;

    /// <summary>
    /// How wide the status dot is at 96 dpi. It is a dot rather than a speck: measured at five it arrived as three
    /// dots of ink in a twenty-two dot line, which was too small to be seen out of the corner of the eye.
    /// </summary>
    private const int StatusMark = 8;

    /// <summary>A face one step away from the window's own, remembered so it can be given back.</summary>
    private Font Face(float scale, FontStyle style)
    {
        var face = new Font(Font.FontFamily, Font.Size * scale, style);
        faces.Add(face);
        return face;
    }

    /// <summary>One of this window's cards: paper behind, white on top, a hairline round the edge.</summary>
    private void Card_Paint(object? sender, PaintEventArgs e)
        => DialogChrome.Card(e, (Control)sender!, CardCorner);

    /// <summary>
    /// The mark on the host card: a Bluetooth rune in the signal blue, on a white card edged in the same blue.
    /// </summary>
    /// <remarks>
    /// The mockup draws the radio as a shape here and again in every row of the chat list. It is never the only
    /// thing saying what the card is - the heading and the sentence beside it do that - which is what the sheet asks
    /// of a colour or a shape: paired with words, not standing in for them.
    /// <para>
    /// It used to be cut the other way round: an amber rune on a square of midnight. That was the only dark thing on
    /// a light window, and it read as a different kind of control rather than as the program beside its own offer.
    /// The palette's dark is kept for the room rail, where a whole column is dark on purpose; a mark next to one
    /// heading keeps the window's ground, and a line in the signal colour stops white on white being no shape at all.
    /// </para>
    /// </remarks>
    private void HostMark_Paint(object? sender, PaintEventArgs e)
    {
        var smoothing = e.Graphics.SmoothingMode;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        var card = new Rectangle(0, 0, pnlHostMark.Width - 1, pnlHostMark.Height - 1);

        using (var shape = DialogChrome.Rounded(card, MarkCorner))
        using (var ground = new SolidBrush(Palette.Card))
        {
            e.Graphics.FillPath(ground, shape);
        }

        using (var mark = ToolIcons.Bluetooth(pnlHostMark.Width / 2, Palette.SignalBlue))
        {
            e.Graphics.DrawImage(mark, (pnlHostMark.Width - mark.Width) / 2, (pnlHostMark.Height - mark.Height) / 2);
        }

        // The edge is drawn inside the card, by half its own weight, so the stroke stays on the shape instead of
        // straddling it: without it a white card on the window's own paper would have no outline to be seen by.
        var weight = Math.Max(1f, pnlHostMark.Width / 18f);
        var inset = (int)Math.Round(weight / 2);

        using (var edge = new Pen(Palette.SignalBlue, weight))
        using (var outline = DialogChrome.Rounded(
            new Rectangle(inset, inset, card.Width - (inset * 2), card.Height - (inset * 2)),
            Math.Max(2, MarkCorner - inset)))
        {
            e.Graphics.DrawPath(edge, outline);
        }

        e.Graphics.SmoothingMode = smoothing;
    }

    /// <summary>
    /// A chat in the list: the same radio mark the card carries, the name, and a hairline under the row. The chosen
    /// row is known by its ground - the wash - and by nothing else.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Painted rather than left to the list, because a ListBox draws a selected row as a blue bar with white words,
    /// which is the one thing the mockup is careful not to do. The list never looks like it is shouting.
    /// </para>
    /// <para>
    /// There used to be the word “Selected” at the end of the chosen row as well, and it went for two reasons. It
    /// was the only thing in the window that repeated what the window had already said in its own words - a row is
    /// chosen or it is not, and its ground says that - and it did not arrive whole: the room kept for it was a
    /// constant in dots while the words in it were set in the window's own face, so on a screen at 120 dots to the
    /// inch the word was cut off mid-letter. A label that says “Selecte” is worse than no label.
    /// </para>
    /// </remarks>
    private void LstServers_DrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= lstServers.Items.Count)
        {
            return;
        }

        var row = e.Bounds;
        // Whether THIS ROW is chosen, asked of the paint rather than of the list.
        //
        // It used to be asked of the list - ReferenceEquals(Items[e.Index], SelectedItem) - and that is the bug,
        // reported as “clicking the second chat still shows the first one chosen”. A row is painted while the list
        // is part-way through changing its selection, so asking the list what it holds chosen during the paint gets
        // the answer from before the click: every row on the screen came out wearing the previous choice, one click
        // behind the pointer, forever. The event carries the truth about the row being painted - the system hands it
        // over in e.State - and asking that instead is both correct and what the room list and the member column
        // next door already do.
        var chosen = (e.State & DrawItemState.Selected) != 0;

        // The ground is the whole of the announcement, so it has to be an announcement: see Palette.ChosenRow.
        var ground = chosen ? Palette.ChosenRow : Palette.Card;
        var ink = chosen ? Palette.Heading : Palette.Body;

        using (var field = new SolidBrush(ground))
        {
            e.Graphics.FillRectangle(field, row);
        }

        // The hairline between rows, on every row but the last: the mockup separates them without boxing them in.
        if (e.Index < lstServers.Items.Count - 1)
        {
            using var rule = new Pen(Palette.Hairline);
            e.Graphics.DrawLine(rule, row.Left, row.Bottom - 1, row.Right, row.Bottom - 1);
        }

        var textLeft = 12;

        using (var mark = ToolIcons.Bluetooth(16, Palette.SignalBlue))
        {
            e.Graphics.DrawImage(mark, textLeft, row.Top + ((row.Height - mark.Height) / 2));
        }

        textLeft += markSide;

        // The name has the rest of the row to itself, and it is the only word on the row. A chat named after
        // somebody's machine can be long, and EndEllipsis is what keeps it inside rather than over the edge.
        var words = new Rectangle(textLeft, row.Top, row.Width - textLeft - 8, row.Height);

        TextRenderer.DrawText(
            e.Graphics,
            lstServers.Items[e.Index]?.ToString() ?? string.Empty,
            lstServers.Font,
            words,
            ink,
            ground,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    /// <summary>How wide the radio mark at the start of a row is, counting the space beside it.</summary>
    private const int markSide = 26;

    /// <summary>
    /// How many chats the last scan found, said in words under the heading. The mockup has this line - "2 servers
    /// found nearby" - and it is the answer to the only question a person standing at this window has.
    /// </summary>
    private void SayWhatWasFound()
    {
        lblServerList.Text = lstServers.Items.Count switch
        {
            0 => "no chats found nearby",
            1 => "1 chat found nearby",
            var found => $"{found} chats found nearby",
        };
    }

    /// <summary>The faces and the mark this window made for itself, given back as the window goes.</summary>
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        base.OnFormClosed(e);

        foreach (var face in faces)
        {
            face.Dispose();
        }

        faces.Clear();

        markImage?.Dispose();
        markImage = null;

        statusMark?.Dispose();
        statusMark = null;
    }
}
