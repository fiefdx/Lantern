using Lantern.Core;
using Lantern.Storage;
using Lantern.Transport;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// T4.4: scenario 2 in clicks. Bob types a nickname, presses Scan, picks Alice and presses Join.
/// <para>
/// The transport is a fake, which is the point: a scan is a radio inquiry that takes seconds and may
/// never come back, and a suite cannot wait for hardware or pair laptops. What is under test is the
/// window's behaviour while that is happening — what is greyed out, what the button calls itself, what
/// the status bar says when nothing answers, and what gets remembered when something does.
/// </para>
/// </summary>
public class StartupScanUiTests
{
    [Fact]
    public void TheTransportIsStatedBeforeAnythingIsClicked()
    {
        Sta.Run(() =>
        {
            using var form = new StartupForm(new FakeTransport(when: "over the fake transport"));

            // A machine on loopback will never find a chat. If the window does not say so, the first
            // thing a person does is press Scan and wonder.
            Assert.Contains("over the fake transport", Status(form), StringComparison.Ordinal);
        });
    }

    [Fact]
    public void AScanFillsTheListAndSaysHowMany()
    {
        Sta.Run(() =>
        {
            var first = new ServerEndpoint("Kitchen Table", "AC86A3294B28", LanternProtocol.ServiceId);
            var second = new ServerEndpoint("Garden", "34885DBDCC01", LanternProtocol.ServiceId);
            var transport = new FakeTransport(when: "over Bluetooth");
            transport.Scan = _ => Task.FromResult<IReadOnlyList<ServerEndpoint>>(new[] { first, second });

            using var form = new StartupForm(transport);
            form.Show();

            Click(form, "btnScan");

            PumpUntil(() => Status(form).Contains("2 chat(s) found", StringComparison.Ordinal), "the scan to be reported");

            var list = Assert.IsType<ListBox>(Find(form, "lstServers"));
            Assert.Equal(
                new[] { "Kitchen Table", "Garden" },
                list.Items.Cast<ServerEndpoint>().Select(e => e.ServerName));

            // And the reason for the whole list: one row, selected, becomes a Join that works.
            list.SelectedIndex = 0;
            Assert.True(Assert.IsType<Button>(Find(form, "btnJoin")).Enabled);
            Assert.True(Assert.IsType<Button>(Find(form, "btnScan")).Enabled, "the window is usable again");
        });
    }

    [Fact]
    public void AScanSaysWhatToCheckWhenNothingAnswers()
    {
        Sta.Run(() =>
        {
            var transport = new FakeTransport(when: "over Bluetooth");
            transport.Scan = _ => Task.FromResult<IReadOnlyList<ServerEndpoint>>([]);

            using var form = new StartupForm(transport);
            form.Show();

            Click(form, "btnScan");
            PumpUntil(() => Status(form).Contains("no Lantern chat found", StringComparison.Ordinal), "the empty scan to be reported");

            // "Nothing found" is not actionable. The two reasons it is usually true are, and they are in
            // the sentence (docs/testing/bluetooth-pairing-how-to.md).
            Assert.Contains("paired", Status(form), StringComparison.OrdinalIgnoreCase);
            Assert.Empty(Assert.IsType<ListBox>(Find(form, "lstServers")).Items);
        });
    }

    [Fact]
    public void TheButtonThatStartedAScanIsTheOneThatStopsIt()
    {
        Sta.Run(() =>
        {
            var transport = new FakeTransport(when: "over Bluetooth");

            // An inquiry that never returns is the normal case for a friend whose machine is switched
            // off, and there is no Stop button in the figure to wait for.
            transport.Scan = async cancel =>
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, cancel);
                return [];      // never reached: the wait only ends when the person cancels
            };

            using var form = new StartupForm(transport);
            form.Show();

            Click(form, "btnScan");

            var scan = Assert.IsType<Button>(Find(form, "btnScan"));
            Assert.Equal("Scanning…", scan.Text);       // busy, and saying so
            Assert.True(scan.Enabled, "a scan in flight has to be clickable, because it is the cancel");
            Assert.False(Assert.IsType<Button>(Find(form, "btnStartServer")).Enabled, "and nothing else is");

            Click(form, "btnScan");

            PumpUntil(() => Status(form).Contains("scan stopped", StringComparison.Ordinal), "the cancelled scan to be reported");

            // A scan that was stopped part way is still a scan that was run: the next thing this button is
            // asked to do is look again.
            Assert.Equal("Scan again", scan.Text);
            Assert.True(Assert.IsType<Button>(Find(form, "btnStartServer")).Enabled);
        });
    }

    [Fact]
    public void AChatThatAnsweredIsRememberedForNextTime()
    {
        Sta.Run(() =>
        {
            var host = new ServerEndpoint("Kitchen Table", "AC86A3294B28", LanternProtocol.ServiceId);
            var transport = new FakeTransport(when: "over Bluetooth");
            transport.Scan = _ => Task.FromResult<IReadOnlyList<ServerEndpoint>>([host]);
            transport.Dial = _ => Task.FromResult<IClientLink>(new AnsweringLink());

            var known = new RecordingKnownHosts();

            using var form = new WatchingStartup(transport, known);
            form.Show();

            Click(form, "btnScan");
            PumpUntil(() => Status(form).Contains("1 chat(s) found", StringComparison.Ordinal), "the scan");

            var list = Assert.IsType<ListBox>(Find(form, "lstServers"));
            list.SelectedIndex = 0;
            Click(form, "btnJoin");

            PumpUntil(() => form.Opened is not null, "the chat window to be built");

            Assert.False(form.Visible, "the startup window gets out of the way");
            Assert.IsType<ClientForm>(form.Opened);
            Assert.Equal(new[] { host.DeviceAddress }, known.Remembered.Select(e => e.DeviceAddress));
        });
    }

    [Fact]
    public void AChatThatDidNotAnswerLeavesTheWindowAsItWas()
    {
        Sta.Run(() =>
        {
            var host = new ServerEndpoint("Kitchen Table", "AC86A3294B28", LanternProtocol.ServiceId);
            var transport = new FakeTransport(when: "over Bluetooth");
            transport.Scan = _ => Task.FromResult<IReadOnlyList<ServerEndpoint>>([host]);
            transport.Dial = _ => Task.FromException<IClientLink>(new IOException("AC86A3294B28 did not answer."));

            var known = new RecordingKnownHosts();

            using var form = new WatchingStartup(transport, known);
            form.Show();

            Click(form, "btnScan");
            PumpUntil(() => Status(form).Contains("1 chat(s) found", StringComparison.Ordinal), "the scan");

            Assert.IsType<ListBox>(Find(form, "lstServers")).SelectedIndex = 0;
            Click(form, "btnJoin");

            PumpUntil(() => Status(form).Contains("did not answer", StringComparison.Ordinal), "the failed join to be reported");

            // A machine that was not there is not a machine this laptop joined, and the next join list
            // is short enough without lies in it.
            Assert.Empty(known.Remembered);
            Assert.True(Assert.IsType<Button>(Find(form, "btnJoin")).Enabled, "so try the row again, or another one");
            Assert.Null(form.Opened);
            Assert.True(form.Visible, "and this window is still the one in front of them");
        });
    }

    [Fact]
    public void TheWindowActsOnTheTransportItWasGivenAndOnNoOther()
    {
        Sta.Run(() =>
        {
            var transport = new FakeTransport(when: "over Bluetooth");
            transport.Accept = _ => Task.FromResult<IClientLink?>(null);       // nobody joins this one

            using var form = new WatchingStartup(transport);
            form.Show();

            Click(form, "btnStartServer");

            PumpUntil(() => form.Hosting is not null, "this window to be hosting");

            Assert.Equal(Environment.MachineName, transport.Servers[0]);   // not a transport it was not given
            Assert.IsType<HostForm>(form.Opened);
            Assert.False(form.Visible);
        });
    }

    // ------------------------------------------------------------------ plumbing

    private static Control? Find(Control parent, string name)
        => parent.Controls.Find(name, searchAllChildren: true).FirstOrDefault();

    /// <summary>
    /// A radio inquiry takes seconds, and while it is in the air the window has to say that it is still looking.
    /// It says so in the word on the button: 'Scanning…' while the inquiry runs, and the word back again when the
    /// list has been reported.
    /// <para>
    /// There used to be a circle turning beside the word as well. It was asked for, and then asked to be taken
    /// away: a mark made the button look like a control of another kind, and the word already says what is
    /// happening. So the button carries no picture at any moment - not at rest, not while looking.
    /// </para>
    /// </summary>
    [Fact]
    public void WhileTheRadioIsLookingTheButtonSaysSoInItsWordAndWearsNoMark()
    {
        Sta.Run(() =>
        {
            var transport = new FakeTransport(when: "over Bluetooth");

            transport.Scan = cancel => Task.Delay(TimeSpan.FromSeconds(2), cancel)
                .ContinueWith(_ => (IReadOnlyList<ServerEndpoint>)[], TaskScheduler.Default);

            using var form = new StartupForm(transport);
            form.Show();

            Pump(12);

            var button = Assert.IsType<Button>(Find(form, "btnScan"));

            Assert.True(button.Image is null, "the scan button carries a picture, and the circle beside its word was asked to go");

            Click(form, "btnScan");
            Pump(6);

            Assert.Equal("Scanning…", button.Text);
            Assert.True(button.Image is null, "the button grew a mark while the radio was looking");

            PumpUntil(() => Status(form).Contains("no Lantern chat found", StringComparison.Ordinal), "the scan to be reported");

            Pump(10);

            Assert.True(button.Image is null, "the mark came back when the scan ended");
            Assert.Equal("Scan again", button.Text);

            form.Dispose();
        });
    }

    /// <summary>
    /// The button's word is its whole label, and it says whether this is the first look or another one: 'Scan'
    /// before anything has been clicked, 'Scan again' once a scan has been run. The second word is worth having
    /// because it says the button is not a one-shot thing that has already been used up.
    /// </summary>
    [Fact]
    public void TheScanButtonCallsItScanAndThenScanAgain()
    {
        Sta.Run(() =>
        {
            var transport = new FakeTransport(when: "over Bluetooth");
            transport.Scan = _ => Task.FromResult<IReadOnlyList<ServerEndpoint>>([]);

            using var form = new StartupForm(transport);
            form.Show();

            Pump(12);

            var button = Assert.IsType<Button>(Find(form, "btnScan"));

            Assert.Equal("Scan", button.Text);

            Click(form, "btnScan");
            PumpUntil(() => Status(form).Contains("no Lantern chat found", StringComparison.Ordinal), "the first scan to be reported");

            Assert.Equal("Scan again", button.Text);

            Click(form, "btnScan");
            PumpUntil(() => button.Text == "Scan again" && Status(form).Contains("no Lantern chat found", StringComparison.Ordinal), "the second scan to be reported");

            Assert.Equal("Scan again", button.Text);

            form.Dispose();
        });
    }

    private static void Pump(int beats)
    {
        for (var beat = 0; beat < beats; beat++)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
    }

    private static void Click(Form form, string name) => Assert.IsType<Button>(Find(form, name)).PerformClick();

    private static string Status(Control parent)
    {
        var strip = parent.Controls.OfType<StatusStrip>().Single();
        return strip.Items.Cast<ToolStripItem>().Single(item => item.Name == "lblStatus").Text ?? string.Empty;
    }

    /// <summary>
    /// Pumps the message loop while waiting. An <c>async void</c> click handler resumes on this thread's
    /// WinForms synchronization context, which means its continuations only run when the loop is pumped;
    /// blocking on a task here would hang the very thread the handler needs.
    /// </summary>
    /// <summary>
    /// The list of chats is pointed at: a click on a row chooses that chat, and a click on a different row moves
    /// the choice to it. Nothing else in the window says which one was picked from.
    /// </summary>
    /// <remarks>
    /// Written as mouse messages rather than <c>SelectedIndex = 1</c>, because the field being asked about is
    /// whether the pointer reaches the row at all: the message pump asks Windows who owns a pixel and addresses the
    /// message to that window, so a list that is covered, or disabled, or not where it thinks it is, selects nothing
    /// however correct its handlers are. Every earlier test here set <c>SelectedIndex</c> itself, which is the
    /// program agreeing to select something rather than a person asking it to.
    /// </remarks>
    [Fact]
    public void PointingAtARowChoosesThatChatAndMovesTheChoiceWhenItMoves()
    {
        Sta.Run(() =>
        {
            using var form = WindowWithChatsFound("Kitchen Table", "Garden");

            var list = Assert.IsType<ListBox>(Find(form, "lstServers"));
            var join = Assert.IsType<Button>(Find(form, "btnJoin"));

            Assert.Equal(-1, list.SelectedIndex);
            Assert.False(join.Enabled, "nothing is chosen yet, so there is nothing to join");

            PointAndClick(list, new Point(list.Width / 2, (list.ItemHeight * 1) + (list.ItemHeight / 2)));

            Assert.Equal(1, list.SelectedIndex);
            Assert.True(join.Enabled, "a chosen chat should make the Join button worth pressing");

            PointAndClick(list, new Point(list.Width / 2, list.ItemHeight / 2));

            Assert.Equal(0, list.SelectedIndex);
            Assert.True(join.Enabled, "and it stays worth pressing when the choice moves");

            // The ground moved with the choice, since the ground is the only thing that says it.
            using var shot = Painting.Painted(list);

            Assert.True(
                ChosenRows(shot, list.ItemHeight, list.Items.Count) == "0",
                "the chosen ground did not move to the row that was pointed at last");
        });
    }

    /// <summary>
    /// Pointing at a chat twice chooses it and joins nothing.
    /// </summary>
    /// <remarks>
    /// It used to join, and it was asked to stop. Joining puts this window away and opens a chat on the end of
    /// somebody else's radio, which is worth one deliberate press of the button that says Join, and not worth
    /// whatever the second click of an impatient pair of clicks was meant for. The row still takes the choice; what
    /// is gone is the door at the end of it.
    /// </remarks>
    [Fact]
    public void PointingAtAChatTwiceChoosesItAndJoinsNothing()
    {
        Sta.Run(() =>
        {
            var host = new ServerEndpoint("Kitchen Table", "AC86A3294B28", LanternProtocol.ServiceId);
            var transport = new FakeTransport(when: "over Bluetooth");
            transport.Scan = _ => Task.FromResult<IReadOnlyList<ServerEndpoint>>([host]);
            var dialed = 0;

            transport.Dial = _ =>
            {
                dialed++;
                return Task.FromResult<IClientLink>(new AnsweringLink());
            };

            using var form = new WatchingStartup(transport);
            form.TopMost = true;
            form.Show();

            Click(form, "btnScan");
            PumpUntil(() => Assert.IsType<ListBox>(Find(form, "lstServers")).Items.Count == 1, "the scan");

            var list = Assert.IsType<ListBox>(Find(form, "lstServers"));

            PointAndClick(list, new Point(list.Width / 2, list.ItemHeight / 2), twice: true);

            Pump(20);

            Assert.Equal(0, list.SelectedIndex);
            Assert.Equal(0, dialed);
            Assert.True(form.Opened is null, "a second click on a chat opened a chat window");
            Assert.True(form.Hosting is null, "a second click on a chat started a chat of its own instead");
            Assert.True(form.Visible, "and this window is still the one in front of them");
        });
    }

    /// <summary>
    /// Enter means the chat in front of the person, not the other button in the window.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The window's default button has always been “Start server”. While somebody is deciding what to do, that is
    /// right; once they have pointed at a chat in the list and pressed Enter, it is the wrong thing to do to answer
    /// that by starting a chat of their own on their own machine - a chat they then have to leave, in a window that
    /// asks whether they are sure, before they can join the one they meant.
    /// </para>
    /// <para>
    /// So the default follows the keyboard: while the list holds it, Enter is Join; the moment the list loses it,
    /// Enter is Start server again, which is what it means while the nickname box is being typed in.
    /// </para>
    /// </remarks>
    [Fact]
    public void EnterWhileTheListHoldsTheKeyboardJoinsTheChatItHolds()
    {
        Sta.Run(() =>
        {
            var host = new ServerEndpoint("Kitchen Table", "AC86A3294B28", LanternProtocol.ServiceId);
            var transport = new FakeTransport(when: "over Bluetooth");
            transport.Scan = _ => Task.FromResult<IReadOnlyList<ServerEndpoint>>([host]);
            transport.Dial = _ => Task.FromResult<IClientLink>(new AnsweringLink());

            using var form = new WatchingStartup(transport);
            form.Show();

            var start = Assert.IsType<Button>(Find(form, "btnStartServer"));
            var join = Assert.IsType<Button>(Find(form, "btnJoin"));
            var nickname = Assert.IsType<TextBox>(Find(form, "txtNickname"));

            Assert.Same(start, form.AcceptButton);

            Click(form, "btnScan");
            PumpUntil(() => Assert.IsType<ListBox>(Find(form, "lstServers")).Items.Count == 1, "the scan");

            var list = Assert.IsType<ListBox>(Find(form, "lstServers"));
            list.SelectedIndex = 0;

            list.Focus();
            Pump(6);

            Assert.True(list.Focused, "the test has to put the keyboard in the list for this to mean anything");
            Assert.Same(join, form.AcceptButton);

            // What the form does with Enter when the list has the keyboard is the default button being pressed.
            Assert.IsAssignableFrom<IButtonControl>(form.AcceptButton).PerformClick();

            PumpUntil(() => form.Opened is not null, "Enter to join");

            Assert.IsType<ClientForm>(form.Opened);
            Assert.Empty(transport.Servers);
            Assert.Null(form.Hosting);

            // And back where it was: the box for the name is not the list, and Enter there has meant this all along.
            nickname.Focus();
            Pump(6);

            Assert.Same(start, form.AcceptButton);
        });
    }

    /// <summary>
    /// One chat at a time, and the one that is chosen is the one under the pointer: point at this row and this row
    /// wears the chosen ground, point at another row and the ground moves there and leaves the first one behind.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Measured on the painted rows rather than on <c>SelectedIndex</c>, deliberately. The list can hold a selection
    /// perfectly happily and paint it in a ground nobody can see - which is what this corner of the window was
    /// doing: the chosen row was washed in the pale tint that the palette keeps for the square under a file card's
    /// mark, 1.17:1 against the white card it sits on, and a person clicking from one chat to the next could not see
    /// anything answer them. So the question here is not whether the window knows which row it holds, which it did,
    /// but whether the row says so.
    /// </para>
    /// <para>
    /// And it is asked of three rows rather than two, because “only ever one” is the half of the requirement that a
    /// two-row test cannot tell from “both”.
    /// </para>
    /// </remarks>
    [Fact]
    public void PointingAtAnotherChatMovesTheChoiceAndOnlyEverOneRowWearsIt()
    {
        Sta.Run(() =>
        {
            using var form = WindowWithChatsFound("Kitchen Table", "Garden", "Upstairs");

            var list = Assert.IsType<ListBox>(Find(form, "lstServers"));
            var heights = list.ItemHeight;

            // Row 1, then row 3, then row 2 - not in order, because a choice that only ever goes down the list is a
            // choice that looks like it is not moving when it goes up.
            foreach (var row in new[] { 0, 2, 1 })
            {
                PointAndClick(list, new Point(list.Width / 2, (row * heights) + (heights / 2)));

                Assert.Equal(row, list.SelectedIndex);

                using var shot = Painting.Painted(list);

                var wearing = ChosenRows(shot, heights, list.Items.Count);

                Assert.True(
                    wearing == $"{row}",
                    $"pointed at row {row}, the rows wearing the chosen ground are [{wearing}] - one row chosen means exactly one row painted");
            }
        });
    }

    /// <summary>
    /// A real pointer, a real press: the row it was over is the row the window chooses.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Everything else in this file posts <c>WM_LBUTTONDOWN</c> to the control's own handle, which is a message
    /// <em>about</em> a click. This one moves the pointer and presses the button, so the click goes through the
    /// window manager - activation, hit testing, whatever row Windows decides is under the cursor - which is the
    /// only way to find out whether a person's click reaches this row at all.
    /// </para>
    /// <para>
    /// <b>What it cannot see.</b> A painting that lags a click behind, which is the fault that was actually here.
    /// Both ways of looking at the rows afterwards - <c>DrawToBitmap</c> here, or reading the display, which wants a
    /// DPI-aware process and so cannot be done from this test runner at all - make the control paint itself again
    /// <em>now</em>, with the selection long since settled, and the broken code painted beautifully when it was
    /// forced. The lag is caught by <see cref="ARowTakesItsChosennessFromThePaintAndNotFromTheList"/>, which asks a
    /// row what it paints when the event and the list disagree.
    /// </para>
    /// </remarks>
    [Fact]
    public void ARealClickChoosesTheRowUnderIt()
    {
        Sta.Run(() =>
        {
            using var form = WindowWithChatsFound("Kitchen Table", "Garden");

            var list = Assert.IsType<ListBox>(Find(form, "lstServers"));
            var home = Cursor.Position;

            try
            {
                // 1, 2, 1 - the sequence as it was reported.
                foreach (var row in new[] { 0, 1, 0 })
                {
                    var at = new Point(list.ClientSize.Width / 2, (row * list.ItemHeight) + (list.ItemHeight / 2));

                    ClickForReal(form, list, at);

                    Assert.Equal(row, list.SelectedIndex);

                    using var shot = Painting.Painted(list);

                    var wearing = ChosenRows(shot, list.ItemHeight, list.Items.Count);

                    Assert.True(
                        wearing == row.ToString(),
                        $"pointed at row {row} and the rows wearing the chosen ground are [{wearing}]");
                }
            }
            finally
            {
                Cursor.Position = home;
            }
        });
    }

    /// <summary>
    /// A row takes its chosenness from the paint, not from what the list happens to hold chosen while it is being
    /// painted.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is the test for what was reported as “click the second chat and it still shows the first one chosen, and
    /// click the first again and then the second one shows selected”. The row used to work out whether it was chosen
    /// by asking the list - <c>ReferenceEquals(Items[e.Index], SelectedItem)</c> - and a row is painted while the
    /// list is part-way through changing its selection, so the answer it got was the one from <em>before</em> the
    /// click. Every row on the screen wore the previous choice: one click behind the pointer, for as long as anybody
    /// clicked. The selection itself was right all along, which is why no test that asked about <c>SelectedIndex</c>
    /// saw it, and why three tests about clicking rows went on passing while the window did this.
    /// </para>
    /// <para>
    /// The only question that tells the two ways of answering apart is the one asked here: paint a row that the
    /// event says is chosen while the list holds a <em>different</em> row chosen, and see which ground comes out.
    /// That disagreement is what a real click produces for a few milliseconds, and nothing outside can provoke it -
    /// by the time anything is able to look, the list has settled. So the handler is handed the arguments a list box
    /// hands it, which is the only way to ask a row what it does when the paint and the control disagree.
    /// </para>
    /// </remarks>
    [Fact]
    public void ARowTakesItsChosennessFromThePaintAndNotFromTheList()
    {
        Sta.Run(() =>
        {
            using var form = new StartupForm(new FakeTransport(when: "over Bluetooth"));

            var list = Assert.IsType<ListBox>(Find(form, "lstServers"));

            list.Items.Add(new ServerEndpoint("Kitchen Table", "AC86A3294B21", LanternProtocol.ServiceId));
            list.Items.Add(new ServerEndpoint("Garden", "34885DBDCC02", LanternProtocol.ServiceId));
            list.SelectedIndex = 0;

            var paint = typeof(StartupForm).GetMethod(
                "LstServers_DrawItem",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

            Assert.True(paint is not null, "the chat list's rows are no longer painted by LstServers_DrawItem");

            // The second row, told by the paint that it is chosen, while the list still holds the first one chosen.
            var chosen = PaintedGround(form, paint!, list, index: 1, state: DrawItemState.Selected);

            Assert.True(
                Painting.Same(chosen, Palette.ChosenRow),
                $"a row the paint says is chosen came out {Painting.Html(chosen)} while the list holds another row chosen - it is asking the list which row is chosen, and getting the answer from before this one");

            // And the same row, not chosen, on the card's own ground, so the assertion above is not simply watching
            // a row that is always blue.
            var plain = PaintedGround(form, paint!, list, index: 1, state: DrawItemState.None);

            Assert.True(
                Painting.Same(plain, Palette.Card),
                $"a row the paint says is not chosen came out {Painting.Html(plain)}");
        });
    }

    /// <summary>What colour the end of a row is wearing after it has been painted with these paint arguments.</summary>
    private static Color PaintedGround(
        StartupForm form,
        System.Reflection.MethodInfo paint,
        ListBox list,
        int index,
        DrawItemState state)
    {
        const int Width = 260;
        const int Height = 32;

        using var canvas = new Bitmap(Width, Height);

        using (var graphics = Graphics.FromImage(canvas))
        {
            // Start from a colour that is neither of the two grounds, so that whatever is found was painted here.
            graphics.Clear(Color.Magenta);

            var args = new DrawItemEventArgs(graphics, list.Font, new Rectangle(0, 0, Width, Height), index, state);

            paint.Invoke(form, new object?[] { list, args });
        }

        // Away from the mark and away from the words, at the end of the row, where nothing but the ground can be.
        return canvas.GetPixel(Width - 8, Height / 2);
    }

    /// <summary>
    /// Moves the real pointer and presses the real button, rather than sending the control a message about it.
    /// </summary>
    /// <remarks>
    /// It asks who owns the pixel before pressing anything, so that a test whose window has been covered by
    /// something else fails with a sentence instead of clicking somebody's spreadsheet.
    /// </remarks>
    private static void ClickForReal(Form form, Control control, Point at)
    {
        form.Activate();
        Pump(4);

        var onScreen = control.PointToScreen(at);

        Assert.Equal(control.Handle, WindowFromPoint(new POINT { X = onScreen.X, Y = onScreen.Y }));

        Cursor.Position = onScreen;
        Pump(6);

        mouse_event(MouseEventFLeftDown, 0, 0, 0, UIntPtr.Zero);
        Pump(3);
        mouse_event(MouseEventFLeftUp, 0, 0, 0, UIntPtr.Zero);
        Pump(20);
    }

    /// <summary>
    /// A start window that has found these chats, shown and on top. The caller is asked to dispose it: a window
    /// left open here sits on top of the next test's window, which is the one thing a test that asks Windows who
    /// owns a pixel cannot survive.
    /// </summary>
    private static StartupForm WindowWithChatsFound(params string[] names)
    {
        var found = new List<ServerEndpoint>();

        for (var i = 0; i < names.Length; i++)
        {
            found.Add(new ServerEndpoint(names[i], $"AC86A3294B2{i}", LanternProtocol.ServiceId));
        }

        var transport = new FakeTransport(when: "over Bluetooth");
        transport.Scan = _ => Task.FromResult<IReadOnlyList<ServerEndpoint>>(found);

        var form = new StartupForm(transport);
        form.TopMost = true;
        form.Show();

        Click(form, "btnScan");
        PumpUntil(() => Assert.IsType<ListBox>(Find(form, "lstServers")).Items.Count == names.Length, "the scan");

        Pump(6);

        return form;
    }

    /// <summary>Which rows of the list are painted on the ground a chosen row gets, named by number.</summary>
    private static string ChosenRows(Bitmap shot, int itemHeight, int rows)
    {
        var chosen = new List<string>();

        for (var row = 0; row < rows; row++)
        {
            var y = (row * itemHeight) + (itemHeight / 2);
            var ground = 0;

            for (var x = 0; x < shot.Width; x++)
            {
                if (Painting.Same(shot.GetPixel(x, y), Palette.ChosenRow))
                {
                    ground++;
                }
            }

            if (ground > shot.Width / 2)
            {
                chosen.Add(row.ToString());
            }
        }

        return string.Join(", ", chosen);
    }

    /// <summary>
    /// Left-clicks a point inside a control, with mouse messages, at the control's own handle - and first asks
    /// Windows who is standing at that pixel.
    /// </summary>
    /// <remarks>
    /// The address question is the point of the helper. A mouse message does not travel down a control tree: the
    /// pump asks who owns the pixel and posts the message to that window, in its own coordinates. So a list that a
    /// neighbour has painted over, or that is disabled, never even hears the click.
    /// </remarks>
    private static void PointAndClick(Control control, Point at, bool twice = false)
    {
        var onScreen = control.PointToScreen(at);

        Assert.Equal(control.Handle, WindowFromPoint(new POINT { X = onScreen.X, Y = onScreen.Y }));

        var lParam = (IntPtr)((at.Y << 16) | (at.X & 0xFFFF));

        SendMessage(control.Handle, WmLButtonDown, (IntPtr)MkLButton, lParam);
        SendMessage(control.Handle, WmLButtonUp, IntPtr.Zero, lParam);

        if (twice)
        {
            // Down, up, down again: which is what a second press of the same button is, and which is what Windows
            // sends - the double-click message standing in for the second press.
            SendMessage(control.Handle, WmLButtonDown, (IntPtr)MkLButton, lParam);
            SendMessage(control.Handle, WmLButtonDoubleClick, (IntPtr)(MkLButton | 0x0002), lParam);
            SendMessage(control.Handle, WmLButtonUp, IntPtr.Zero, lParam);
        }

        Pump(10);
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr WindowFromPoint(POINT point);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extra);

    private const uint MouseEventFLeftDown = 0x0002;
    private const uint MouseEventFLeftUp = 0x0004;

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    private const int WmLButtonDown = 0x0201;
    private const int WmLButtonUp = 0x0202;
    private const int WmLButtonDoubleClick = 0x0203;
    private const int MkLButton = 0x0001;

    private static void PumpUntil(Func<bool> condition, string because, int timeoutMs = 8000)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);

        while (DateTime.UtcNow < deadline)
        {
            if (condition())
            {
                return;
            }

            Application.DoEvents();
            Thread.Sleep(5);
        }

        throw new TimeoutException($"timed out after {timeoutMs} ms waiting for {because}");
    }

    /// <summary>
    /// The same window, keeping hold of the chat window it was told to step aside for. The alternative is
    /// hunting <c>Application.OpenForms</c>, which is one list shared by every test class running in
    /// parallel, and which would then have to be closed - a chat window asks before it closes.
    /// </summary>
    private sealed class WatchingStartup : StartupForm
    {
        public WatchingStartup(ITransportFactory transport, IKnownHosts? knownHosts = null)
            : base(transport, knownHosts)
        {
        }

        /// <summary>The chat window this window built, once it has built one.</summary>
        public ChatForm? Opened { get; private set; }

        protected override void ShowChat(ChatForm chat)
        {
            Opened = chat;
            Hide();     // deliberately not shown: building it and stepping aside is the part under test
        }
    }

    /// <summary>A transport that never touches a radio, and remembers what it was asked to do.</summary>
    private sealed class FakeTransport(string when) : ITransportFactory
    {
        public Func<CancellationToken, Task<IReadOnlyList<ServerEndpoint>>>? Scan { get; set; }

        public Func<ServerEndpoint, Task<IClientLink>>? Dial { get; set; }

        public Func<CancellationToken, Task<IClientLink?>>? Accept { get; set; }

        public List<string> Servers { get; } = [];

        public string Name => when.Contains("Bluetooth") ? "Bluetooth" : "test";

        public string Description => when;

        public IBtServer NewServer(string serverName)
        {
            Servers.Add(serverName);
            return new FakeServer(Accept);
        }

        public IBtClient NewClient() => new FakeClient(this);

        private sealed class FakeClient(FakeTransport owner) : IBtClient
        {
            public Task<IClientLink> ConnectAsync(ServerEndpoint endpoint, CancellationToken cancel = default)
                => owner.Dial is { } dial
                    ? dial(endpoint)
                    : Task.FromException<IClientLink>(new NotSupportedException("this fake has nothing to join"));

            public Task<IReadOnlyList<ServerEndpoint>> DiscoverAsync(TimeSpan timeout, CancellationToken cancel = default)
                => owner.Scan is { } scan
                    ? scan(cancel)
                    : Task.FromResult<IReadOnlyList<ServerEndpoint>>([]);
        }

        private sealed class FakeServer(Func<CancellationToken, Task<IClientLink?>>? accept) : IBtServer
        {
            private bool listening;

            public Task StartAsync(Guid serviceId)
            {
                listening = true;
                return Task.CompletedTask;
            }

            public Task<IClientLink?> AcceptAsync(CancellationToken cancel = default)
                => accept is { } a
                    ? a(cancel)
                    : Task.FromResult<IClientLink?>(null);

            public void Stop() => listening = false;

            public bool IsListening => listening;

            public ServerEndpoint Endpoint => new("fake", "FAKE", LanternProtocol.ServiceId);

            public ValueTask DisposeAsync()
            {
                listening = false;
                return ValueTask.CompletedTask;
            }
        }
    }

    /// <summary>
    /// A link that answers the Lantern handshake and then goes quiet, which is all a Join needs in order
    /// to have happened.
    /// </summary>
    private sealed class AnsweringLink : IClientLink
    {
        public AnsweringLink()
            => Input = new MemoryStream(FrameCodec.Encode(Frame.HelloAck("Haitao", "Kitchen Table")));

        public Stream Input { get; }

        public Stream Output { get; } = new MemoryStream();

        public string RemoteName => "Kitchen Table";

        public string ConnectionId => "answer-link";

        public event EventHandler<Exception?>? Closed;

        public void Close() => Closed?.Invoke(this, null);

        public void Dispose() => Close();
    }

    /// <summary>An <see cref="IKnownHosts"/> that only remembers, because that is the half being tested.</summary>
    private sealed class RecordingKnownHosts : IKnownHosts
    {
        public List<ServerEndpoint> Remembered { get; } = [];

        public event EventHandler<string>? SaveFailed
        {
            add { }
            remove { }
        }

        public IReadOnlyList<ServerEndpoint> Recent() => Remembered;

        public void Remember(ServerEndpoint endpoint) => Remembered.Add(endpoint);

        public Task SavesCompletedAsync() => Task.CompletedTask;
    }
}
