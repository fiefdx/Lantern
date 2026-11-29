using System.Reflection;

namespace Lantern.UI;

/// <summary>
/// Help ▸ About: who this program is, which build of it is running, and what it is for.
/// </summary>
/// <remarks>
/// <b>Why there is a window where a message box used to be.</b> The About action used to hand a string to
/// <see cref="MessageBox.Show"/>. That was five lines of grey text in a box Windows decorates, and it said the
/// program was a development build whose messages travel over a local loopback rather than Bluetooth - which was
/// true when it was written and is not true now. An About box is the one place a person reads to somebody else
/// over a shoulder when something is wrong, so it has to say which build this is and what the build is supposed
/// to do; both of those are things a hand-drawn box can say in the window's own ink, and neither is something to
/// leave to the operating system's default.
/// <para>
/// The version is read from the assembly (<see cref="VersionText"/>) rather than written here, so the box cannot
/// fall behind the build it is describing. The number itself is set once, in the project file.
/// </para>
/// <para>
/// Nothing is pre-lit when the box opens, for the same reason a warning is not: it is not asking anything, so no
/// answer should already be holding the keyboard. Esc still closes it - <c>CancelButton</c> is the Close button,
/// and there is nothing else to answer.
/// </para>
/// </remarks>
public partial class AboutDialog : Form
{
    public AboutDialog()
    {
        InitializeComponent();

        Present();
    }

    /// <summary>What the box is about, in the order a person reads it: the program, the build, the use.</summary>
    private void Present()
    {
        lblHeading.Text = "About Lantern";
        lblHeading.Font = DialogChrome.HeadingFont(this);

        lblVersion.Text = $"Version {VersionText}";

        // Plain sentences, because this is read aloud to someone else. No feature list, no version history, and
        // nothing about what is not finished: the room the window has is for the two things somebody needs to
        // know when they ask "what is this?".
        lblBody.Text =
            "Group chat between Windows machines. One machine hosts a room, and the others nearby join it over "
            + "Bluetooth."
            + Environment.NewLine
            + Environment.NewLine
            + "Messages can be bold, italic, underlined, larger or smaller, and coloured. Pictures and files "
            + "travel along with them.";

        DialogChrome.Quiet(btnClose);

        ShowMark();
    }

    /// <summary>
    /// The lantern, from the same artwork the window corners and the start screen use. Either may be missing on a
    /// machine that was not given the files, and then the box simply has no mark: a broken-picture icon in an
    /// About box would say more about the build than the build deserves.
    /// </summary>
    private void ShowMark()
    {
        var artwork = Logo.Current;

        if (artwork is not null)
        {
            // Not disposed here: this is the one shared copy every window in this program reads.
            picMark.Image = artwork;

            return;
        }

        var icon = AppIcon.Current;

        if (icon is not null)
        {
            markImage = icon.ToBitmap();
            picMark.Image = markImage;
        }
    }

    private Image? markImage;

    /// <summary>
    /// The version this build carries, as it is written in the project file.
    /// <para>
    /// The informational version rather than the four-part assembly version, because that is the number the
    /// project file states and the number anybody would say out loud; and cut at a <c>+</c>, because a build that
    /// knows its own source commit appends it there, and a commit hash in an About box is not something a person
    /// can compare against anything.
    /// </para>
    /// </summary>
    public static string VersionText { get; } = ReadVersion();

    private static string ReadVersion()
    {
        var assembly = typeof(AboutDialog).Assembly;

        var informational = assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion;

        if (!string.IsNullOrWhiteSpace(informational))
        {
            var plus = informational.IndexOf('+');

            return plus < 0 ? informational : informational[..plus];
        }

        return assembly.GetName().Version?.ToString() ?? "unknown";
    }

    /// <summary>The box asks nothing, so it opens with nothing chosen.</summary>
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);

        ActiveControl = null;
    }

    /// <summary>The picture made from the .ico belongs to this window, so it goes when the window goes.</summary>
    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        base.OnFormClosed(e);

        markImage?.Dispose();
        markImage = null;
    }
}
