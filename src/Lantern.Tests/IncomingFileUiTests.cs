using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

using Lantern.Core;
using Lantern.Domain;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// T5.4: the receiving half of F8. A file arrives whether or not anybody answers it - the bytes are already
/// on the way - so the window has to say so without stopping the person from typing, let them choose a
/// folder rather than a file name, show how far the file has got, and only put anything on disk once they
/// have said where and the last of it has turned up.
/// </summary>
/// <remarks>
/// <b>Where the answer lives.</b> It used to live in two places. The announcement wrote an entry in the
/// transcript, and an amber strip also rose above the columns with "Save to…" and "Decline" on it, holding the
/// oldest unanswered arrival and saying "1 more waiting" about the rest. The strip asked the same question the
/// entry under it asked, in a place where a file has no name of its own - so it had to retell the name - and it
/// could only hold one file at a time, so the second arrival in a minute was a file the window could not answer
/// until it had dealt with the first. Two ways of answering one question is two sets of rules about where a file
/// may be written, which is how they drifted apart: the strip knew about folders the entry had never been told of.
///
/// <para>
/// There is one way now, and it lives on the entry: the card's own button, or the same act on the right-click
/// menu. Which is also what makes these tests about the transcript rather than about a band of amber - and the
/// reason half of them ask that nothing else in the window appeared.
/// </para>
/// </remarks>
[Collection("One window at a time")]
public sealed class IncomingFileUiTests
{
    private const uint WmLButtonDown = 0x0201;

    private const uint WmLButtonUp = 0x0202;

    private const int MkLButton = 0x0001;

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(POINT pt);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;

        public int Y;
    }

    /// <summary>
    /// An arriving file is announced once, in the transcript, and does not also raise a band asking the same
    /// question a second time.
    /// </summary>
    [Fact]
    public void AnIncomingFileIsAnnouncedOnceAndNotAlsoInTheWayOfTheWindow()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new IncomingForm(service);

            form.Show();
            ((ListBox)Find(form, "lstRooms")!).SelectedIndex = 0;

            var before = PiecesOf(form);
            var showing = Showing(form);

            var job = service.SimulateIncomingFile("notes.txt", 4096);

            // The room is still there to be typed in. Nothing about a file arriving is worth taking the keyboard
            // away for, and nothing does now: the entry waits, and waiting needs no window.
            Assert.True(((RichTextBox)Find(form, "txtMessage")!).Enabled);
            Assert.True(((Button)Find(form, "btnSend")!).Enabled);

            // One entry, which is the announcement, the card, and the button that answers for it.
            var chat = (RichTextBox)Find(form, "rtbChat")!;

            Assert.True(
                TranscriptPictures.Content(chat) == 1,
                $"the file did not arrive as one entry: {TranscriptPictures.Content(chat)} pictures in the transcript, "
                + $"and it reads [{chat.Text.Replace((char)10, (char)32).Trim()}]");

            Assert.True(!chat.Text.Contains("[file]", StringComparison.Ordinal), "the entry carries the log marker");

            // And nothing else in the window woke up to say it. The offer strip used to: a panel across the top of
            // the columns, with a Save and a Decline on it, asking again what the card underneath asks.
            Assert.True(
                form.Controls.Find("pnlFileNotice", searchAllChildren: true).Length == 0,
                "a second way of answering an arriving file is standing in the window again");

            Assert.True(
                form.Controls.Find("btnFileDecline", searchAllChildren: true).Length == 0,
                "a window that asks twice answers twice, and the two answers do not have to agree");

            Assert.Equal(showing, Showing(form));

            Assert.Equal(before, PiecesOf(form));

            // Nothing has been written anywhere yet, and nothing will be until a folder is chosen.
            Assert.Empty(service.SaveRequests);
            Assert.Equal(1, form.FilesInFlight);
            Assert.False(job.IsComplete);

            form.Dispose();
        });
    }

    /// <summary>
    /// What a file arriving does to the window's layout: nothing at all.
    /// </summary>
    /// <remarks>
    /// The strip was docked to the top and appeared and disappeared with each offer, which is a shape the window
    /// only has while somebody is deciding - so the columns jumped twice per file, and a strip that got its docking
    /// order wrong lay across the top 45 pixels of the transcript. A window that never changes shape cannot get any
    /// of that wrong, which is worth pinning down rather than leaving to be re-broken.
    /// </remarks>
    [Fact]
    public void TheWindowKeepsItsShapeWhenAFileArrives()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new IncomingForm(service);

            form.Show();
            ((ListBox)Find(form, "lstRooms")!).SelectedIndex = 0;

            var before = Showing(form);
            var columns = ColumnsTop(form);

            service.SimulateIncomingFile("notes.txt", 4096);

            for (var settle = 0; settle < 12; settle++)
            {
                Application.DoEvents();
                Thread.Sleep(10);
            }

            Assert.Equal(before, Showing(form));

            Assert.True(
                columns == ColumnsTop(form),
                $"the columns moved from y={columns} to y={ColumnsTop(form)} when a file arrived - something has "
                + "been laid across the top of the window again");

            Pointer.AssertNoOverlap(form);

            form.Dispose();
        });
    }

    /// <summary>
    /// The card's own button, reached the way a pointer reaches it: a mouse message put down at the pixel the
    /// card claims the button is on.
    /// </summary>
    /// <remarks>
    /// Everything else in this file answers an arriving file by calling <c>SaveSharedAtAsync</c>, which asks the
    /// window to do the thing and reports back. That is the right amount of politeness for testing what saving
    /// <i>does</i>, and it is no test at all of whether a pointer can <i>reach</i> it - and this project has been
    /// bitten by that difference before (v1.7: the right third of every photograph in the transcript was dead, and
    /// every test in that file was clicking programmatically). It matters more now than it did: the button on the
    /// card is no longer one of two ways of answering a file, it is the way, and it lives inside an embedded picture
    /// in a RichTextBox, which is the least click-friendly object in the window.
    /// </remarks>
    [Fact]
    public void TheEntryOwnButtonIsReachedByAMouseAndAnswersForTheFile()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new IncomingForm(service);

            form.Show();
            ShowRoom(form);
            form.TopMost = true;
            form.BringToFront();
            form.Activate();

            form.Folder = NewFolder();

            var job = service.SimulateIncomingFile("notes.txt", 4096);
            service.AdvanceFile(job, 4096);

            Pump(20);

            var chat = (RichTextBox)Find(form, "rtbChat")!;
            var corner = chat.GetPositionFromCharIndex(CardUnder(chat, "User 2"));
            var each = chat.DeviceDpi / 96d;

            ClickWithMouse(
                form,
                chat,
                new Point(
                    corner.X + (int)Math.Round((FileCard.Button.Left + FileCard.Button.Width / 2d) * each),
                    corner.Y + (int)Math.Round((FileCard.Button.Top + FileCard.Button.Height / 2d) * each)));

            Pump(40);

            var request = Assert.Single(service.SaveRequests);
            Assert.Equal(job, request.Job);
            Assert.Equal(Path.Combine(form.Folder!, "notes.txt"), request.Path);

            var written = Path.Combine(form.Folder!, "notes.txt");

            Assert.True(File.Exists(written), $"the button was clicked and nothing was written; the bar says: {form.StatusText}");
            Assert.Equal("simulated payload for notes.txt", File.ReadAllText(written));

            form.Dispose();
        });
    }

    /// <summary>
    /// No folder chosen is not a refusal: nothing is written, nothing is cancelled, and the entry is still
    /// there afterwards to be answered properly.
    /// </summary>
    [Fact]
    public void NoFolderChosenWritesNothingAndLosesNothing()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new IncomingForm(service);

            form.Show();
            ShowRoom(form);
            form.Folder = null;

            var job = service.SimulateIncomingFile("notes.txt", 4096);

            var chat = (RichTextBox)Find(form, "rtbChat")!;

            form.SaveSharedAtAsync(Entry(chat, "User 2")).Wait();

            Assert.Empty(service.SaveRequests);
            Assert.False(job.Cancel.IsCancellationRequested);

            // Still answerable. An entry whose button does nothing because a folder box was closed once is an
            // entry with a dead button on it.
            Assert.True(
                form.CanSaveSharedAt(Entry(chat, "User 2")),
                "closing the folder box took the file away as surely as throwing it out would have");

            form.Dispose();
        });
    }

    [Fact]
    public Task AChosenFolderGetsTheFileWhenAllOfItHasArrived()
        => Sta.RunAsync(async () =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new IncomingForm(service);
            var folder = NewFolder();

            form.Show();
            ShowRoom(form);
            form.Folder = folder;

            var job = service.SimulateIncomingFile("notes.txt", 4096);

            var chat = (RichTextBox)Find(form, "rtbChat")!;

            // Asked for while the file is still arriving, which is the ordinary case and the reason this is not
            // awaited: a save asked for mid-transfer is not answered until the last of it turns up, and a test
            // waiting on it would be waiting on the line below.
            _ = form.SaveSharedAtAsync(Entry(chat, "User 2"));
            Pump(10);

            // The folder is the choice, and the file keeps its own name inside it - which is the only thing
            // that works when three files arrive in the same minute.
            var request = Assert.Single(service.SaveRequests);
            Assert.Equal(job, request.Job);
            Assert.Equal(Path.Combine(folder, "notes.txt"), request.Path);

            // Not yet written: it was asked for a place to put it, not told the file had finished.
            Assert.False(File.Exists(request.Path));

            service.AdvanceFile(job, 4096);

            await Watch.UntilAsync(() => File.Exists(request.Path), "the file to be written once it had all arrived");
            Assert.Equal("simulated payload for notes.txt", await ReadAfterAnyoneElseHasLetGoAsync(request.Path));

            try
            {
                // Patient on purpose. The write itself is waited for above, so by here the only thing outstanding
                // is the window being told, which is a message on a queue - and on a machine running four hundred
                // tests at once a queue can take longer than eight seconds. Every other run of this test says the
                // line, so the remedy is patience plus evidence, not a shorter fuse.
                await Watch.UntilAsync(
                    () => form.StatusText.Contains("saved notes.txt", StringComparison.Ordinal),
                    "the window to say where it put the file",
                    Watch.DefaultTimeoutMs * 3);
            }
            catch (TimeoutException)
            {
                throw new Xunit.Sdk.XunitException(
                    $"the window never said it had saved the file. The bar says: \"{form.StatusText}\"");
            }

            Assert.Contains(folder, form.StatusText, StringComparison.Ordinal);

            form.Dispose();
        });

    /// <summary>
    /// A file that arrived while nobody was looking is still there to be had afterwards.
    /// </summary>
    /// <remarks>
    /// The strip made this a race: it showed the oldest unanswered offer, and took itself down when the transfer
    /// was cancelled, so a file that came in while a person was typing had one moment to be noticed. The entry is
    /// not a moment. It is in the transcript with the rest of the conversation, and the bytes wait in Lantern's own
    /// area for as long as the window is open.
    /// </remarks>
    [Fact]
    public Task AFileThatArrivedWhileNobodyWasAnsweringIsStillThereToBeHad()
        => Sta.RunAsync(async () =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new IncomingForm(service);

            form.Show();
            ShowRoom(form);

            var chat = (RichTextBox)Find(form, "rtbChat")!;
            var job = service.SimulateIncomingFile("notes.txt", 4096);
            service.AdvanceFile(job, 4096);

            await Watch.UntilAsync(() => job.IsComplete, "the file to arrive");

            Pump(20);

            Assert.False(job.Cancel.IsCancellationRequested);
            Assert.Empty(service.SaveRequests);
            Assert.True(
                form.CanSaveSharedAt(Entry(chat, "User 2")),
                $"the file arrived and went: {TranscriptPictures.Content(chat)} entries, and the bar says {form.StatusText}");

            // And it can still be had: the offer is not a moment that passed.
            form.Folder = NewFolder();
            await form.SaveSharedAtAsync(Entry(chat, "User 2"));

            await Watch.UntilAsync(() => service.SaveRequests.Count == 1, "the late answer to be accepted");
            Assert.True(File.Exists(Path.Combine(form.Folder!, "notes.txt")));

            form.Dispose();
        });

    [Fact]
    public Task AFolderThatWontHaveItIsAskedAgainRatherThanLost()
        => Sta.RunAsync(async () =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new IncomingForm(service);

            // A folder that will not take the file, which is what a read-only share looks like from here: a
            // name Windows refuses to create because a folder of that name is standing in the way.
            var stubborn = NewFolder();
            Directory.CreateDirectory(Path.Combine(stubborn, "notes.txt"));

            var sensible = NewFolder();

            form.Show();
            ShowRoom(form);
            form.Folder = stubborn;

            var chat = (RichTextBox)Find(form, "rtbChat")!;
            var job = service.SimulateIncomingFile("notes.txt", 4096);
            service.AdvanceFile(job, 4096);

            var entry = Entry(chat, "User 2");

            await form.SaveSharedAtAsync(entry);

            // The reason, and the way back, said together. The strip used to take itself down and put the file
            // back in the queue, which meant the recovery depended on noticing a band of amber reappear; the entry
            // is where the file is, so the window says to come back to it.
            await Watch.UntilAsync(
                () => form.StatusText.Contains("click its button again", StringComparison.Ordinal),
                $"the window to say why the folder would not have it and what to do about it. It said: {form.StatusText}");

            Assert.Empty(form.FileProgressText);
            Assert.False(File.Exists(Path.Combine(stubborn, "notes.txt")));
            Assert.False(job.Cancel.IsCancellationRequested);

            Assert.True(
                form.CanSaveSharedAt(entry),
                "a folder that refused the file made the entry forget it had any bytes at all");

            form.Folder = sensible;
            await form.SaveSharedAtAsync(entry);

            var saved = Path.Combine(sensible, "notes.txt");
            await Watch.UntilAsync(() => File.Exists(saved), "the same file to land in a folder that would take it");
            Assert.Equal("simulated payload for notes.txt", await File.ReadAllTextAsync(saved));
            Assert.Equal(2, service.SaveRequests.Count);

            form.Dispose();
        });

    [Fact]
    public Task TheBarShowsHowMuchOfAFileHasArrived()
        => Sta.RunAsync(async () =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new IncomingForm(service);

            form.Show();
            form.Folder = NewFolder();

            var job = service.SimulateIncomingFile("notes.txt", 1000);

            // The transfer is moving, so there is something to stop, whether or not anybody has answered it.
            // Answering it is not what puts it on the bar; arriving does.
            Assert.True(form.CanStopFile, "a file is arriving and the bar offers no way to stop it");
            Assert.Contains("notes.txt", form.FileProgressText, StringComparison.Ordinal);
            Assert.Equal(0, form.FileProgressPercent);

            service.AdvanceFile(job, 500);

            // The bar is read from the job rather than driven by it, so it catches up on the next poll
            // rather than on the byte.
            await Watch.UntilAsync(() => form.FileProgressPercent == 50, "the bar to show half the file");
            Assert.Contains("50", form.FileProgressText, StringComparison.Ordinal);

            service.AdvanceFile(job, 500);

            await Watch.UntilAsync(() => form.FileProgressPercent == -1, "the bar to go when the file is over");
            Assert.False(form.CanStopFile);
            Assert.Equal(0, form.FilesInFlight);

            form.Dispose();
        });

    /// <summary>
    /// Turning a file down is stopping it, and stopping it is one button.
    /// </summary>
    /// <remarks>
    /// There used to be two words for this: "Decline" on the offer strip and "Stop" on the progress bar, both of
    /// which cancelled the transfer, and which one you pressed depended on which band of the window you happened
    /// to be looking at. One act, one button: what a person who does not want a file that is on its way does is
    /// press Stop, and what that does is throw the bytes away and tell the sender - which is the part that has
    /// always mattered, since a decline that only changes this window's screen leaves the other person pushing
    /// bytes into a machine that has already said no (F8).
    /// </remarks>
    [Fact]
    public void TurningAFileDownIsStoppingIt()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new IncomingForm(service);

            form.Show();

            var job = service.SimulateIncomingFile("big.iso", 4_000_000);
            service.AdvanceFile(job, 100_000);

            Pump(20);

            var stop = StopButton(form);

            Assert.True(stop.Available && stop.Visible, "the bar is not offering to stop a file that is arriving");

            stop.PerformClick();

            Assert.True(job.Cancel.IsCancellationRequested, "the button was pressed and nobody told the transfer");
            Assert.Contains("stopped big.iso", form.StatusText, StringComparison.Ordinal);
            Assert.Empty(service.SaveRequests);

            // And it stopped counting: a bar sitting at 2% of a file nobody wants reads as "still going".
            service.AdvanceFile(job, 1_000_000);
            Assert.Equal(0, form.FilesInFlight);
            Assert.Equal(-1, form.FileProgressPercent);

            form.Dispose();
        });
    }

    /// <summary>
    /// Two files arriving at once: two entries, one bar counting both.
    /// </summary>
    /// <remarks>
    /// The strip could hold one offer at a time, which is why it needed the words "1 more waiting" and why the
    /// second file had no button until the first was dealt with. Entries do not have that problem - there is one
    /// per file, each with its own button - so what is left to get wrong is the bar, which is a single control
    /// describing several transfers and has to say so.
    /// </remarks>
    [Fact]
    public void TwoFilesArrivingAtOnceAreTwoEntriesAndOneBar()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new IncomingForm(service);

            form.Show();
            ShowRoom(form);

            var chat = (RichTextBox)Find(form, "rtbChat")!;

            service.SimulateIncomingFile("notes.txt", 4096);
            service.SimulateIncomingFile("photo.zip", 8192, from: "Nadia");

            Assert.Equal(2, TranscriptPictures.Content(chat));

            // Two files moving, one bar - and the bar says there is more than one, so it is not read as the
            // progress of the file being looked at.
            Assert.Equal(2, form.FilesInFlight);
            Assert.Contains("(+1)", form.FileProgressText, StringComparison.Ordinal);

            // Each entry answers for its own file: the second is saveable while the first is still arriving.
            Assert.True(form.CanSaveSharedAt(Entry(chat, "Nadia")), "the second file has no answer while the first is on");

            // Stopping one leaves the other alone, and the bar stops claiming two are moving.
            form.StopCurrentFile();

            Assert.Equal(1, form.FilesInFlight);
            Assert.DoesNotContain("(+1)", form.FileProgressText, StringComparison.Ordinal);

            form.Dispose();
        });
    }

    [Fact]
    public Task AFileStoppedHalfwaySaysSoAndSavesNothing()
        => Sta.RunAsync(async () =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new IncomingForm(service);
            var folder = NewFolder();

            form.Show();
            ShowRoom(form);
            form.Folder = folder;

            var chat = (RichTextBox)Find(form, "rtbChat")!;
            var job = service.SimulateIncomingFile("notes.txt", 4096);

            _ = form.SaveSharedAtAsync(Entry(chat, "User 2"));
            Pump(10);

            service.AdvanceFile(job, 1000);
            service.SimulateFileStopped(job);

            await Watch.UntilAsync(() => form.FileProgressPercent == -1, "the bar to give up on it");

            // Asked for and never written: a half file in the folder, with the name of the real one on it,
            // is worse than no file.
            Assert.False(File.Exists(Path.Combine(folder, "notes.txt")));
            Assert.Single(service.SaveRequests);
            Assert.Contains("did not finish", form.StatusText, StringComparison.Ordinal);

            form.Dispose();
        });

    /// <summary>
    /// A transfer the sender gives up on takes the bar down, and the entry stays.
    /// </summary>
    /// <remarks>
    /// The strip used to have to take itself down at this moment - a Decline button pointed at a transfer that
    /// was already over is a button to nothing. There is no button to withdraw any more, so what is left to get
    /// wrong is the bar: it is the only thing in the window still claiming that something is happening. The entry
    /// stays, because the conversation had that file in it and the file was never the thing that ended.
    /// </remarks>
    [Fact]
    public Task TheBarComesDownWhenTheSenderGivesUp()
        => Sta.RunAsync(async () =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new IncomingForm(service);

            form.Show();

            var chat = (RichTextBox)Find(form, "rtbChat")!;
            var entries = TranscriptPictures.Content(chat);

            var job = service.SimulateIncomingFile("notes.txt", 4096);

            service.SimulateFileStopped(job);

            await Watch.UntilAsync(() => form.FileProgressPercent == -1, "the bar to come down");
            Assert.False(form.CanStopFile);
            Assert.False(job.IsComplete);
            Assert.Empty(service.SaveRequests);

            Assert.True(
                TranscriptPictures.Content(chat) == entries,
                "the sender gave up and the entry was scrubbed out of the transcript as well");

            form.Dispose();
        });

    [Fact]
    public Task AFileSentFromThisWindowUsesTheSameBar()
        => Sta.RunAsync(async () =>
        {
            var service = new FakeChatService("Haitao")
            {
                FilesCompleteImmediately = false,
            };

            using var form = new IncomingForm(service);
            var file = Write("deck.pdf", 2000);

            try
            {
                form.Show();
                ((ListBox)Find(form, "lstRooms")!).SelectedIndex = 0;
                form.Answer = file;

                Click(form, "btnShare");

                // One bar for both directions, because the question a person asks of it - "how far has it
                // got?" - is the same question whichever way the file is going.
                await Watch.UntilAsync(() => form.FileProgressPercent == 0, "the bar to appear for the outgoing file");
                Assert.Contains("deck.pdf", form.FileProgressText, StringComparison.Ordinal);
                Assert.True(form.CanStopFile);

                form.StopCurrentFile();

                await Watch.UntilAsync(() => form.FileProgressPercent == -1, "the bar to go when it is stopped");
            }
            finally
            {
                Delete(file);
                form.Dispose();
            }
        });

    // -------------------------------------------------------------------------- harness

    /// <summary>A window with a person's folder choice answered from outside instead of by a dialog.</summary>
    private sealed class IncomingForm : Lantern.UI.HostForm
    {
        public IncomingForm(IChatService service) : base(service)
        {
        }

        /// <summary>Where this imaginary person says to put it; null closes the box without choosing.</summary>
        public string? Folder;

        /// <summary>Their choice of something to share (T5.1's seam, reused for the outgoing bar).</summary>
        public string? Answer;

        protected override string? AskForFolder(string fileName) => Folder;

        protected override string? AskForAttachment() => Answer;
    }

    /// <summary>
    /// Puts the window in a room, which is where files arrive. Without it the announcement has no transcript to
    /// arrive in, and every question below about the entry becomes a question about an empty window.
    /// </summary>
    private static void ShowRoom(Control form)
    {
        ((ListBox)Find(form, "lstRooms")).SelectedIndex = 0;
        Pump(20);
    }

    private static void Click(Control form, string name)
    {
        var control = Find(form, name);

        // Show() first, or the click does nothing: a button that has never been given a handle does not
        // think it is on a window.
        ((Button)control).PerformClick();
    }

    /// <summary>
    /// Left-clicks a point inside a control with mouse messages, as a pointer does, rather than asking the
    /// control to do its job.
    /// </summary>
    /// <remarks>
    /// Two things are checked, because a click that works has two parts: who is actually at that pixel, and what
    /// happens when the message gets there. Windows does not pass a mouse message from a parent to a child - the
    /// message pump asks who owns the pixel and addresses the message to that window, in that window's own
    /// coordinates - so the messages below go to the control's handle, at the point asked for.
    /// </remarks>
    private static void ClickWithMouse(Form form, Control control, Point at)
    {
        form.Activate();
        Pump(4);

        var onScreen = control.PointToScreen(at);

        // Who Windows says owns that pixel. This is the one part of the test that needs the window to actually be
        // the window the person is looking at, so the form is put on top for the duration - and it is the part
        // worth the trouble, because a control the message pump never addresses is a control whose handler is
        // never asked, however correct that handler is.
        Assert.Equal(control.Handle, WindowFromPoint(new POINT { X = onScreen.X, Y = onScreen.Y }));

        var lParam = (IntPtr)(at.Y << 16 | (ushort)at.X);

        SendMessage(control.Handle, WmLButtonDown, (IntPtr)MkLButton, lParam);
        SendMessage(control.Handle, WmLButtonUp, IntPtr.Zero, (IntPtr)(at.Y << 16 | (ushort)at.X));

        Pump(20);
    }

    private static void Pump(int times)
    {
        for (var i = 0; i < times; i++)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
    }

    /// <summary>Anywhere inside the entry the file arrived in - the caret the menu and the card both resolve back to.</summary>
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

    /// <summary>
    /// Which pieces the window is made of, and where they begin - as one comparable value, so that a file
    /// arriving can be asked what it did to the window.
    /// </summary>
    /// <remarks>
    /// Positions and visibility rather than sizes. The status bar legitimately grows a pixel when a transfer puts
    /// a bar in it, and a test that fails on that is a test that will be loosened by the next person to touch it.
    /// What must not change is which pieces there are and where they start: that is how a band appearing across
    /// the top of the window would show up, and it is the thing this is watching for.
    /// </remarks>
    private static string PiecesOf(Control form)
        => string.Join(
            ", ",
            form.Controls.Cast<Control>()
                .Where(control => control.Name.Length > 0)
                .Select(control => control.Name)
                .OrderBy(name => name, StringComparer.Ordinal));

    /// <summary>What is showing, by name. A control waking up where none was is a band appearing.</summary>
    private static string Showing(Control form)
        => string.Join(
            ", ",
            form.Controls.Cast<Control>()
                .Where(control => control.Visible && control.Name.Length > 0)
                .Select(control => control.Name)
                .OrderBy(name => name, StringComparer.Ordinal));

    /// <summary>Where the three columns start - the one number that says whether something has been laid above them.</summary>
    private static int ColumnsTop(Control form) => Find(form, "tableLayout").Top;

    private static Control Find(Control parent, string name)
        => parent.Controls.Find(name, searchAllChildren: true).FirstOrDefault()
            ?? throw new InvalidOperationException($"no control named {name}");

    /// <summary>
    /// The Stop button on the status bar. Not a control - a strip holds its items rather than child windows -
    /// which is why it cannot be found the way everything else in this file is found.
    /// </summary>
    private static ToolStripButton StopButton(Control form)
        => ((StatusStrip)Find(form, "statusStrip"))
            .Items.OfType<ToolStripButton>().FirstOrDefault(item => item.Name == "btnFileStop")
            ?? throw new InvalidOperationException("the status bar has no Stop button on it");

    /// <summary>
    /// Reading a file that has just appeared on Windows means asking again. Something inspects a new file the
    /// moment it lands - antivirus, the search indexer, a thumbnailer - and holds it in a way that refuses a
    /// second reader for a moment. The program is done with it by then: the save is a rename out of the spool,
    /// and a rename cannot happen while the source is open. So this waits for whoever else was looking, and
    /// still fails on the bytes if the bytes are wrong.
    /// </summary>
    private static async Task<string> ReadAfterAnyoneElseHasLetGoAsync(string path)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(Watch.DefaultTimeoutMs * 2);

        while (true)
        {
            try
            {
                return await File.ReadAllTextAsync(path);
            }
            catch (IOException) when (DateTime.UtcNow < deadline)
            {
                await Task.Delay(50);
            }
        }
    }

    private static string NewFolder()
    {
        var folder = Path.Combine(Path.GetTempPath(), "lantern-t54-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        return folder;
    }

    private static string Write(string name, int size)
    {
        var folder = NewFolder();
        var path = Path.Combine(folder, name);
        File.WriteAllBytes(path, new byte[size]);
        return path;
    }

    private static void Delete(string path)
    {
        try
        {
            Directory.Delete(Path.GetDirectoryName(path)!, recursive: true);
        }
        catch (IOException)
        {
            // Leftover files in the temp folder are untidy, not a failure.
        }
    }
}
