namespace Lantern.UI;

/// <summary>
/// The OK/Cancel confirmation used before anything destructive (Figure 5, redrawn for v1.8):
/// <see cref="ConfirmQuit"/>, <see cref="ConfirmDeleteRoom"/> and
/// <see cref="ConfirmLeaveRoom"/>. Returns <c>true</c> only on OK.
/// </summary>
/// <remarks>
/// Two things this dialog has to hold on to itself, both of them learned the hard way:
/// <list type="bullet">
/// <item>what the question is, and what answering it costs - both are said in words, in the body of the window,
/// rather than in the title bar where nobody is looking when they decide;</item>
/// <item>and which of its two buttons is a warning. A destructive question draws a triangle in a wash of amber
/// beside its words; the words carry the warning and the shape only points at the button that does the damage.
/// That is the colour sheet's rule that a colour never stands alone, and it is why a mockup's red button cannot
/// arrive here as a red button on its own.</item>
/// <item>and that nothing is answered for the person. No default button, and no button holding the keyboard when
/// the window appears - see <see cref="OnShown"/>.</item>
/// </list>
/// </remarks>
public partial class ConfirmDialog : Form
{
    /// <summary>
    /// For the design surface, which has no question to ask and still has to draw the box. Asked for by
    /// anything else this refuses: a confirmation without its question is not a confirmation, and the
    /// questions live in <see cref="ConfirmQuit"/> and friends - see <see cref="DesignTime"/>.
    /// </summary>
    public ConfirmDialog()
    {
        // Asked first, while nothing has been built yet: outside the design surface there is no such thing as
        // a confirmation that has not been given its question - see <see cref="DesignTime"/>.
        var (title, message) = DesignTime.Confirmation(nameof(ConfirmDialog));

        InitializeComponent();

        FormClosed += (_, _) => headingFace?.Dispose();

        Present(title, message, "OK", destructive: false);
    }

    /// <summary>
    /// A question, its consequence, and the words on the button that answers it.
    /// </summary>
    /// <remarks>
    /// Public, and the design rule still holds: this refuses to build a confirmation that has not been given its
    /// question. What it does not insist on is that only the three named scenarios may ask one - which is what
    /// lets a person look at the box, and lets a test look at it too.
    /// <para>
    /// <paramref name="destructive"/> is not a colour choice. It is the program saying "this cannot be undone",
    /// and everything that follows from it - the warning shape, the darker amber rather than the bright accent -
    /// follows from that sentence.
    /// </para>
    /// </remarks>
    public ConfirmDialog(string title, string message, string action, bool destructive)
    {
        InitializeComponent();

        FormClosed += (_, _) => headingFace?.Dispose();

        Present(title, message, action, destructive);
    }

    private void Present(string title, string message, string action, bool destructive)
    {
        AppIcon.Apply(this);

        Text = title;

        // The question in the body, in its own size, with the consequence under it. Both strings have always been
        // here; the question used to be drawn only in the title bar.
        headingFace?.Dispose();
        headingFace = DialogChrome.HeadingFont(this);
        lblHeading.Font = headingFace;
        lblHeading.Text = title;
        lblMessage.Text = message;
        btnOk.Text = action;

        pnlBadge.Visible = destructive;

        if (destructive)
        {
            DialogChrome.Destructive(btnOk);
        }
        else
        {
            DialogChrome.Primary(btnOk);
        }

        DialogChrome.Quiet(btnCancel);
    }

    private Font? headingFace;

    private void PnlBadge_Paint(object? sender, PaintEventArgs e)
        => DialogChrome.WarningBadge((Control)sender!, e);

    /// <summary>
    /// The keyboard is left with the window rather than handed to either button.
    /// <para>
    /// A confirmation of this kind has no default button, deliberately: the fast answer is the dangerous one here.
    /// A default button, or simply the focus that the first control in the tab order gets, means the Enter key that
    /// was already under a finger when the window appeared deletes a room, ends a chat, or walks out of one that
    /// somebody had not finished reading about. The destructive answer is asked for with a pointer. Esc is the one
    /// answer that keeps the keyboard, because saying no should never cost effort.
    /// </para>
    /// </summary>
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);

        ActiveControl = null;
    }

    /// <summary>Shows the dialog modally to <paramref name="owner"/>.</summary>
    private static bool Ask(IWin32Window? owner, string title, string message, string action, bool destructive)
    {
        using var dialog = new ConfirmDialog(title, message, action, destructive);
        return dialog.ShowDialog(owner) == DialogResult.OK;
    }

    /// <summary>Scenario 6 — the host is about to shut the whole server down.</summary>
    public static bool ConfirmQuit(IWin32Window? owner)
        // The question says where they end up, because the word "Quit" used to leave that out: closing this
        // window stops everybody's chat and goes back to the start screen — it is not the program's ✕.
        => Ask(
            owner,
            "Quit Server",
            "Stop the chat and go back? Everyone still connected will be told the host has gone.",
            "Quit server",
            destructive: true);

    /// <summary>Scenario 3 — a room is about to be removed from rooms.json.</summary>
    public static bool ConfirmDeleteRoom(IWin32Window? owner, string roomName)
        => Ask(
            owner,
            "Delete Room",
            $"Delete room \"{roomName}\"? Anyone inside it will be removed, and this cannot be undone.",
            "Delete room",
            destructive: true);

    /// <summary>Scenario 1 / 3 — a client is about to leave its current room.</summary>
    public static bool ConfirmLeaveRoom(IWin32Window? owner, string roomName)
        => Ask(owner, "Leave Room", $"Leave room \"{roomName}\"?", "Leave room", destructive: false);

    /// <summary>Generic variant for anything else that needs a yes/no.</summary>
    public static bool Confirm(IWin32Window? owner, string title, string message)
        => Ask(owner, title, message, "OK", destructive: false);

    /// <summary>Scenario 5 — the host closed the server while a client was connected.</summary>
    public static void ConnectionLost(IWin32Window? owner)
        => MessageBox.Show(owner, "The server closed the connection.", "Connection lost",
            MessageBoxButtons.OK, MessageBoxIcon.Warning);
}
