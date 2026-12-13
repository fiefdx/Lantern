using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Lantern.Core;
using Lantern.Domain;
using Lantern.Transport;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// One shared file is one item in a transcript, and the button drawn on it means what it looks like.
/// <para>
/// <b>Why this file exists.</b> The bug it holds against was invisible to every file test in the suite, because
/// its two halves sat on opposite sides of a seam. On the wire an announced file is a single frame that says two
/// things at once: <i>this line belongs to the room</i>, and <i>somebody wants to hand you a file</i>. A window
/// that answers both says the line once. <see cref="ChatForm"/> answered the second half by writing the line as
/// well, and <see cref="FakeChatService"/> - which raised the offer and never the line - made that look correct.
/// Every fake-only test saw one card. A room saw two, and the second one's Save button could only ever answer
/// "already saved", because by then it was.
/// </para>
/// <para>
/// So the first two tests here put a real server and a real <see cref="ChatClient"/> behind a real window: they
/// are the ones the fake could not ask. The three that follow stay on the fake, because what they ask is about
/// the window's own reasoning - what does a card do when this window has none of the bytes, and whose file is it
/// when two people wear one name - and no socket is needed to ask those.
/// </para>
/// </summary>
[Collection("One window at a time")]
public sealed class OneItemPerSharedFileTests
{
    /// <summary>
    /// A file shared with a room is one item in the transcript of every window that did not send it - the other
    /// person's window and the host's, which is the window a duplicate was most convincing in, because the host
    /// sees the announcement twice over: once from the person who sent it and once on its own way out to the room.
    /// </summary>
    [Fact]
    public void AFileSharedWithARoomIsOneItemInEveryOtherWindow() => Sta.Run(() =>
    {
        using var wire = new RoomOnTheWire();
        using var inBensWindow = new Receiving(wire.Ben, wire.DropFolder);
        using var inHostsWindow = new ReceivingOnTheHost(wire.Host, wire.DropFolder);

        inBensWindow.Show();
        inHostsWindow.Show();
        Pump(12);

        Rail(inBensWindow).SelectedIndex = 0;
        Rail(inHostsWindow).SelectedIndex = 0;
        Pump(20);

        var job = wire.Ada.SendFile(wire.Payload("report.txt", 3072));
        job.Finished.Wait();

        // Long enough for a second writer to have had its turn: both lines used to land in the same pair of
        // events, so this is not a race being lost - it is the gap a person's eye would have caught.
        Pump(40);

        Assert.Equal(1, Cards(Rt(inBensWindow)));
        Assert.Equal(1, Cards(Rt(inHostsWindow)));

        // And still one after the transcript is built again from what the room kept, which is a second way for
        // one event to become two entries - once from the store, once from what this window still remembers.
        var rail = Rail(inBensWindow);
        var first = rail.SelectedIndex;

        rail.SelectedIndex = first == 0 ? 1 : 0;
        Pump(20);

        rail.SelectedIndex = first;
        Pump(30);

        Assert.Equal(1, Cards(Rt(inBensWindow)));

        inBensWindow.Dispose();
        inHostsWindow.Dispose();
    });

    /// <summary>
    /// The button on the item writes the file into the folder the person chooses - across the real wire, in the
    /// window of the person who was handed it. One item, one click, one file on disk with the bytes that went out.
    /// </summary>
    [Fact]
    public void TheButtonOnAnIncomingFilesItemWritesThoseBytes() => Sta.Run(() =>
    {
        using var wire = new RoomOnTheWire();
        using var inBensWindow = new Receiving(wire.Ben, wire.DropFolder);

        inBensWindow.Show();
        Pump(12);

        Rail(inBensWindow).SelectedIndex = 0;
        Pump(20);

        var bytes = new byte[3072];
        new Random(7).NextBytes(bytes);

        var job = wire.Ada.SendFile(wire.Payload("report.txt", 3072));
        job.Finished.Wait();
        Pump(40);

        var chat = Rt(inBensWindow);

        Assert.Equal(1, Cards(chat));

        var corner = chat.GetPositionFromCharIndex(CardUnder(chat, "Ada"));
        var each = chat.DeviceDpi / 96d;

        ClickForReal(
            inBensWindow,
            chat,
            new Point(
                corner.X + (int)Math.Round((FileCard.Button.Left + FileCard.Button.Width / 2d) * each),
                corner.Y + (int)Math.Round((FileCard.Button.Top + FileCard.Button.Height / 2d) * each)));

        Pump(40);

        var written = Directory.GetFiles(wire.DropFolder);

        Assert.True(
            written.Length == 1,
            $"the download button was clicked and {written.Length} files came of it; the bar says: {inBensWindow.StatusText}");

        Assert.Equal("report.txt", Path.GetFileName(written[0]), StringComparer.OrdinalIgnoreCase);
        Assert.Equal(bytes.LongLength, new FileInfo(written[0]).Length);

        inBensWindow.Dispose();
    });

    /// <summary>
    /// An item out of a transcript this machine kept, with none of its bytes anywhere near it, says so. The menu
    /// already refuses it, but the card's own button does not ask first - and a button that computes nothing and
    /// says nothing is exactly the "save button is not working" that this test was written from.
    /// </summary>
    [Fact]
    public void AnItemWithNoBytesBehindItSaysSoRatherThanSayingNothing() => Sta.Run(() =>
    {
        var folder = Directory.CreateTempSubdirectory("lantern-nothing-to-save-").FullName;

        try
        {
            var service = new FakeChatService("Haitao");
            using var form = new Asking(service, folder);

            form.Show();
            Pump(8);

            Rail(form).SelectedIndex = 0;
            Pump(8);

            // The line, without the transfer: which is what a stored transcript replays, and what a declined file
            // leaves behind. Nothing in this window has ever held these bytes.
            service.SimulateIncoming(new FileMessage("User 2", "Room 1", "old-scan.pdf", 20_480, Guid.NewGuid()));
            Pump(12);

            var chat = Rt(form);
            var entry = Entry(chat, "User 2");

            Assert.Equal(1, Cards(chat));
            Assert.False(form.CanSaveSharedAt(entry), "the window offered to save a file it has");

            form.SaveSharedAtAsync(entry).Wait();
            Pump(12);

            Assert.Empty(Directory.GetFiles(folder));
            Assert.Contains("no copy", form.StatusText, StringComparison.OrdinalIgnoreCase);

            form.Dispose();
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    });

    /// <summary>
    /// A file from another person wearing this window's own name is still another person's file. It was not: the
    /// window asked whether the file's sender was called the same thing it was, found they were, decided the bytes
    /// were its own, and stopped - so the button did nothing at all.
    /// </summary>
    [Fact]
    public void AFileFromSomebodyElseOfTheSameNameIsStillSomebodyElsesFile() => Sta.Run(() =>
    {
        var folder = Directory.CreateTempSubdirectory("lantern-namesake-file-").FullName;

        try
        {
            var service = new FakeChatService("Cara");

            using var form = new Asking(service, folder);

            form.Show();
            Pump(8);

            Rail(form).SelectedIndex = 0;
            Pump(8);

            // The other Cara walks in, after the room is being looked at.
            service.Members.Add(new User("peer9", "Cara"));
            Pump(8);

            var job = service.SimulateIncomingFile("invoice.pdf", 8_192, from: "Cara");
            service.AdvanceFile(job, 8_192);
            Pump(12);

            var chat = Rt(form);
            var cell = Entry(chat, "Cara");

            Assert.True(
                form.CanSaveSharedAt(cell),
                $"the window took the other Cara's file for its own (its id: {job.SenderId ?? "nobody said"}, "
                + $"this window's: {service.OwnConnectionId}), and a card that thinks it was sent from here has "
                + $"no button.\n{chat.Text}");

            form.SaveSharedAtAsync(cell).Wait();
            Pump(12);

            Assert.Single(Directory.GetFiles(folder));

            form.Dispose();
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    });

    /// <summary>
    /// The item belongs to the room it was announced to, not to the room the window happens to be looking at.
    /// This, too, the offer used to write - into whatever transcript was on screen, which is how a file shared in
    /// Room 1 came to be sitting in the middle of somebody's Room 3.
    /// </summary>
    [Fact]
    public void AnItemBelongsToTheRoomItWasAnnouncedTo() => Sta.Run(() =>
    {
        var service = new FakeChatService("Haitao");
        using var form = new HostForm(service);

        form.Show();
        Pump(8);

        Rail(form).SelectedIndex = 2;
        Pump(12);

        service.SimulateIncoming(new FileMessage("User 2", "Room 1", "elsewhere.zip", 4_096, Guid.NewGuid()));
        Pump(12);

        Assert.Equal(0, Cards(Rt(form)));

        form.Dispose();
    });

    // ------------------------------------------------------------------ the two windows on a real link

    /// <summary>
    /// A server, a host, and two people with names that are not anybody else's - the smallest room a file can be
    /// shared into, with nothing between the sender and the window under test but the wire.
    /// </summary>
    private sealed class RoomOnTheWire : IDisposable
    {
        private readonly List<string> temp = [];

        public RoomOnTheWire()
        {
            WorkFolder = Directory.CreateTempSubdirectory("lantern-one-item-").FullName;
            DropFolder = Path.Combine(WorkFolder, "saved");
            Directory.CreateDirectory(DropFolder);

            Server = new ChatServer(new BtLoopbackServer("Test Host"), "Test Host");
            Server.StartAsync().Wait();

            Host = new HostChatService(Server, "Hosty");
            Host.StartAsync().Wait();

            Ada = new ChatClient("Ada");
            Ada.ConnectAsync(Server.Endpoint).Wait();
            Ada.JoinByNameWhenShownAsync("Room 1").Wait();

            Ben = new ChatClient("Ben");
            Ben.ConnectAsync(Server.Endpoint).Wait();
        }

        public ChatServer Server { get; }
        public HostChatService Host { get; }
        public ChatClient Ada { get; }
        public ChatClient Ben { get; }
        public string WorkFolder { get; }
        public string DropFolder { get; }

        public string Payload(string name, int size)
        {
            var path = Path.Combine(WorkFolder, name);
            File.WriteAllBytes(path, new byte[size]);

            return path;
        }

        public void Dispose()
        {
            Ben.DisposeAsync().AsTask().Wait();
            Ada.DisposeAsync().AsTask().Wait();
            Host.DisposeAsync().AsTask().Wait();
            Server.DisposeAsync().AsTask().Wait();

            foreach (var file in temp)
            {
                TryDelete(file);
            }

            TryDelete(WorkFolder);
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (Directory.Exists(path))
                {
                    Directory.Delete(path, recursive: true);
                }
                else if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (IOException)
            {
            }
        }
    }

    /// <summary>A receiver's window that answers "where should this go?" with the folder the test is watching.</summary>
    private sealed class Receiving(IChatService service, string folder) : ClientForm(service)
    {
        protected override string? AskForFolder(string fileName) => folder;
    }

    /// <summary>The same, on the host's side of the room.</summary>
    private sealed class ReceivingOnTheHost(IChatService service, string folder) : HostForm(service)
    {
        protected override string? AskForFolder(string fileName) => folder;
    }

    private sealed class Asking(IChatService service, string folder) : HostForm(service)
    {
        protected override string? AskForFolder(string fileName) => folder;
    }

    // -------------------------------------------------------------------------- reading a transcript

    /// <summary>
    /// How many file cards the transcript holds. A card is the only picture the window draws 46 dots tall, and
    /// RTF states a picture's box in twips asked of the screen - which is the same number whatever the screen
    /// charges, because the box is counted in dots and paid for in inches on the way in.
    /// </summary>
    private static int Cards(RichTextBox chat) => Regex.Matches(chat.Rtf ?? string.Empty, "pichgoal" + FileCard.Height * 15).Count;

    /// <summary>
    /// Anywhere inside the entry somebody spoke in - the caret the menu and the card both resolve back to it.
    /// </summary>
    private static int Entry(RichTextBox chat, string nameInTheHeadline)
    {
        var index = chat.Text.LastIndexOf(nameInTheHeadline, StringComparison.Ordinal);
        Assert.True(index >= 0, $"there is no {nameInTheHeadline} in the transcript:\n{chat.Text}");

        return index;
    }

    /// <summary>
    /// Where the card under somebody's headline sits: a RichTextBox keeps an embedded picture out of its plain
    /// text, so the line a card was written on reads as empty, and the first such line under a name is the card.
    /// </summary>
    private static int CardUnder(RichTextBox chat, string nameInTheHeadline)
    {
        var index = chat.Text.LastIndexOf(nameInTheHeadline, StringComparison.Ordinal);
        Assert.True(index >= 0, $"there is no {nameInTheHeadline} in the transcript:\n{chat.Text}");

        for (var line = chat.GetLineFromCharIndex(index) + 1; line < chat.Lines.Length; line++)
        {
            var start = chat.GetFirstCharIndexFromLine(line);

            if (start <= index || chat.Lines[line].TrimEnd().Length > 0 || chat.Text[start] == (char)10)
            {
                continue;
            }

            return start;
        }

        Assert.Fail($"no card was written under {nameInTheHeadline}:\n{chat.Text}");

        throw new InvalidOperationException("unreachable");
    }

    // -------------------------------------------------------------------------------- window work

    private static void ClickForReal(Form form, Control control, Point at)
    {
        form.Activate();
        Pump(4);

        var onScreen = control.PointToScreen(at);

        Assert.Equal(control.Handle, WindowFromPoint(new POINT { X = onScreen.X, Y = onScreen.Y }));

        Cursor.Position = onScreen;
        Pump(6);

        mouse_event(MouseEventLeftDown, 0, 0, 0, UIntPtr.Zero);
        Pump(3);
        mouse_event(MouseEventLeftUp, 0, 0, 0, UIntPtr.Zero);
        Pump(20);
    }

    private static ListBox Rail(Form form) => (ListBox)form.Controls.Find("lstRooms", true)[0];

    private static RichTextBox Rt(Form form) => (RichTextBox)form.Controls.Find("rtbChat", true)[0];

    private static void Pump(int beats)
    {
        for (var i = 0; i < beats; i++)
        {
            Application.DoEvents();
            Thread.Sleep(20);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    private const uint MouseEventLeftDown = 0x0002;
    private const uint MouseEventLeftUp = 0x0004;

    [DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(POINT point);

    [DllImport("user32.dll")]
    private static extern void mouse_event(uint flags, int dx, int dy, int data, UIntPtr extra);
}
