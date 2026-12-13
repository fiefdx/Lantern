using Lantern.Core;

namespace Lantern.UI;

/// <summary>
/// Client flavour of the chat window (Figure 4): the room list is read-only — no New or Delete —
/// and a single <b>Leave</b> mark replaces them, in the same square and the same style as the host's
/// three buttons are (see <see cref="ToolIcons.Leave"/> for the mark and
/// <c>RoomRailTests.TheLeaveButtonIsAMarkAndNotAWord</c> for why it is not the word).
/// </summary>
public partial class ClientForm : ChatForm
{
    /// <summary>
    /// For the design surface, which builds the window in order to draw it - see <see cref="DesignTime"/>.
    /// Calls <c>InitializeComponent</c> itself, like every other window, and shares the rest of its
    /// construction with the constructor the program uses.
    /// </summary>
    public ClientForm()
        : base(DesignTime.ChatService(isHost: false, nameof(ClientForm)))
    {
        InitializeComponent();

        AddRoomButton();
    }

    public ClientForm(IChatService service)
        : base(service)
    {
        InitializeComponent();

        AddRoomButton();
    }

    private void AddRoomButton()
    {
        pnlRoomActions.Controls.Add(btnLeave);
        FitRoomActions();

        // The same shape as the host's three buttons: the rail is the surface, and the corners show it.
        DialogChrome.Round(btnLeave, Palette.SelectedOnDark, Palette.OnDark, surface: Palette.Midnight);

        // And the same kind of face - a mark drawn here at the dots this screen uses, because a button's image is
        // not scaled with the form and a 16 pixel mark handed over as it is stays 16 pixels on a 150 percent screen.
        // A doorway with an arrow going out of it: the client has one thing it can do to a room, and it is the way
        // out. What the word used to say is now in the AccessibleName and the tooltip, as it is for the host's.
        var mark = Math.Max(12, (int)Math.Round(16 * (DeviceDpi / 96d)));

        btnLeave.Image = ToolIcons.Leave(mark, Palette.OnDark);

        SetRoomEditingEnabled(false);
    }

    /// <summary>"Leave" → <see cref="ConfirmDialog.ConfirmLeaveRoom"/> → join nothing.</summary>
    private async void OnLeaveClick(object? sender, EventArgs e)
    {
        if (SelectedRoom is not { } room)
        {
            SetStatus("you are not in a room");
            return;
        }

        if (!ConfirmLeaveRoom(room.Name))
        {
            return;
        }

        await RunAsync(async () =>
        {
            // Joining "nothing" is how leaving travels on the wire; the notice the room sees is the
            // host's doing, not this window writing its own epitaph (F11).
            await Service.JoinRoomAsync(null);
            LeaveRoom(announce: false);
            SetStatus("left the room");
        });
    }

    /// <summary>
    /// The asking part of leaving, separate from the click handler so a test can answer instead of a
    /// person. See <see cref="HostForm.AskForRoomName"/> for the same seam.
    /// </summary>
    protected virtual bool ConfirmLeaveRoom(string roomName) => ConfirmDialog.ConfirmLeaveRoom(this, roomName);

    /// <summary>Renaming is the host's job, so the menu item stays disabled (see the base form).</summary>
    protected override void RenameMenuItem_Click(object? sender, EventArgs e) => SetStatus("only the host can rename rooms");
}
