using System.Drawing;
using System.Runtime.InteropServices;
using Lantern.Core;
using Lantern.Domain;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// The transcript is read. A person clicks in it to follow a line, to select words and copy them, to look at a
/// photograph - and none of those jobs is answered by a blinking line waiting for text that can never be typed
/// there. The box below, where words are typed, keeps its caret.
/// </summary>
/// <remarks>
/// <b>What is measured.</b> Windows reports a caret two ways: which window owns one, and whether one is being
/// shown. An owned-but-not-shown caret is what "there is no cursor here" looks like from outside - the control made
/// a caret because that is what a rich text control does, and it is not drawing it - so the claim reads the second
/// of the two. A system caret blinks, and that flag follows the visible phase, so the transcript is sampled over a
/// blink cycle: a single reading could be satisfied by the off beat.
/// </remarks>
[Collection("One window at a time")]
public class TranscriptCaretTests
{
    private const int WmLButtonDown = 0x0201;
    private const int WmLButtonUp = 0x0202;
    private const int GuiccCaret = 0x0001;

    [Fact]
    public void ClickingAnywhereInTheTranscriptShowsNoCaret()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);
            var chat = (RichTextBox)form.Controls.Find("rtbChat", true)[0];

            Show(form);

            ((ListBox)form.Controls.Find("lstRooms", true)[0]).SelectedIndex = 0;
            service.SimulateIncoming(new TextMessage("Amira", "Room 1", "The quick brown fox jumps over the lazy dog"));
            Pump(15);

            // Three places, because "anywhere" is the claim: on the words of a message, in the empty paper below
            // the last one, and against the left edge where the sender's mark stands.
            foreach (var spot in new[] { new Point(60, 30), new Point(chat.Width / 2, chat.Height - 12), new Point(4, 24) })
            {
                Click(chat, spot);

                // A blink cycle: about 530 ms on and 530 ms off, so twelve readings over 1.2 seconds cannot all
                // land on the same phase.
                for (var beat = 0; beat < 12; beat++)
                {
                    var shown = ShownCaret();

                    Assert.True(
                        !shown.Lit,
                        $"clicking the transcript at ({spot.X},{spot.Y}) showed a caret {beat * 100} ms later: owner {shown.Owner} is the box at {chat.Handle}, rectangle {shown.Left},{shown.Top} to {shown.Right},{shown.Bottom}");

                    Pump(1);
                }
            }

            form.Dispose();
        });
    }

    /// <summary>
    /// The other half, and the half that keeps the first from being satisfied by a window that shows no caret
    /// anywhere: the box a person types in still gets one, including after a click in the transcript took it away.
    /// </summary>
    [Fact]
    public void TheBoxStillShowsACaretWhereWordsAreTyped()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);
            var chat = (RichTextBox)form.Controls.Find("rtbChat", true)[0];
            var box = (RichTextBox)form.Controls.Find("txtMessage", true)[0];

            Show(form);

            ((ListBox)form.Controls.Find("lstRooms", true)[0]).SelectedIndex = 0;
            service.SimulateIncoming(new TextMessage("Amira", "Room 1", "The quick brown fox jumps over the lazy dog"));
            Pump(15);

            // Away first, then to the box: the way a pointer actually moves, and it makes the claim about a caret
            // being handed back to the box rather than about one that was never taken anywhere.
            Click(chat, new Point(60, 30));
            Pump(3);

            Click(box, new Point(40, 12));
            Pump(1);

            var shown = ShownCaret();

            Assert.True(
                shown.Lit && shown.Owner == box.Handle,
                $"clicking the input box left no caret showing: lit={shown.Lit}, owner {shown.Owner}, the box is at {box.Handle}, the transcript is at {chat.Handle}");

            box.AppendText("typed");
            Pump(2);

            Assert.True(box.Text.Contains("typed", StringComparison.Ordinal), "the box did not take what was typed into it");

            form.Dispose();
        });
    }

    // ------------------------------------------------------------------ the window

    /// <summary>A window a person is using: in front, and active. A caret belongs to a focused window.</summary>
    private static void Show(Form form)
    {
        form.TopMost = true;
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(60, 40);
        form.Show();
        form.BringToFront();
        form.Activate();

        Pump(20);
    }

    // ------------------------------------------------------------------ messages

    private static void Click(Control control, Point within)
    {
        var lParam = (IntPtr)((within.Y << 16) | (within.X & 0xFFFF));

        SendMessage(control.Handle, WmLButtonDown, (IntPtr)0x0001, lParam);
        Pump(1);
        SendMessage(control.Handle, WmLButtonUp, IntPtr.Zero, lParam);
    }

    private static void Pump(int beats)
    {
        for (var i = 0; i < beats; i++)
        {
            Application.DoEvents();
            Thread.Sleep(100);
        }
    }

    // ------------------------------------------------------------------ the caret

    private sealed record Sight(bool Lit, IntPtr Owner, int Left, int Top, int Right, int Bottom);

    private static Sight ShownCaret()
    {
        var info = new GUITHREADINFO();
        info.cbSize = Marshal.SizeOf<GUITHREADINFO>();

        Assert.True(GetGUIThreadInfo(GetCurrentThreadId(), ref info), "the caret of this thread could not be read");

        return new Sight(
            (info.flags & GuiccCaret) != 0,
            info.hwndCaret,
            info.rcCaret.left,
            info.rcCaret.top,
            info.rcCaret.right,
            info.rcCaret.bottom);
    }

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll")]
    private static extern int GetCurrentThreadId();

    [DllImport("user32.dll")]
    private static extern bool GetGUIThreadInfo(int idThread, ref GUITHREADINFO info);

    [StructLayout(LayoutKind.Sequential)]
    private struct GUITHREADINFO
    {
        public int cbSize;
        public int flags;
        public IntPtr hwndActive;
        public IntPtr hwndFocus;
        public IntPtr hwndCapture;
        public IntPtr hwndMenuOwner;
        public IntPtr hwndMoveSize;
        public IntPtr hwndCaret;
        public RECT rcCaret;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int left;
        public int top;
        public int right;
        public int bottom;
    }
}
