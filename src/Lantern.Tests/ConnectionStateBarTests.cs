using System.Drawing;
using Lantern.Core;
using Lantern.Transport;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// T6.2: the status bar is the only place this program explains itself, so the state of the connection has to
/// be readable there - not only in a box that appears once and is dismissed. The words are the ones the
/// scenario list and the figure use: "server online" in the host's bar (scenario 1), a connection state in the
/// client's (the startup scenario).
/// </summary>
public sealed class ConnectionStateBarTests
{
    [Fact]
    public void AHostWindowOpensSayingTheServerIsOnline()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new Lantern.UI.HostForm(service);

            form.Show();

            // Scenario 1 ends with these words: "Room names saved from earlier sessions are loaded, and the
            // status bar shows 'server online'." A person who has just clicked Start a server should not have
            // to infer it from a room list that happens to be filled in.
            Assert.Equal("Status: server online", form.StatusText);

            form.Dispose();
        });
    }

    [Fact]
    public void AClientWindowOpensSayingItIsConnected()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Victory", isHost: false);
            using var form = new Lantern.UI.ClientForm(service);

            form.Show();

            // The figure's own word for this bar is "connected", which is also the shortest true thing that
            // can be said about a window that has just been opened by a join that worked.
            Assert.Equal("Status: connected", form.StatusText);

            form.Dispose();
        });
    }

    [Fact]
    public void TheWindowHasTheLastWordAboutItsOwnCondition()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");

            // What a real service does on the way in: it starts, and it says things while starting. Those
            // happen before the window exists, and they are not what a person should be reading when they look
            // up for the first time - the state of the connection is.
            service.SimulateStatus("3 rooms loaded");

            using var form = new Lantern.UI.HostForm(service);
            form.Show();

            Assert.Equal("Status: server online", form.StatusText);

            // Afterwards the bar goes back to being a bar: an answer to what the person just did takes it,
            // because that is what they are looking at then. The state is there to be returned to, not a sign
            // that cannot be talked over.
            ((ListBox)Find(form, "lstRooms")).SelectedIndex = 0;
            Application.DoEvents();
            Assert.Contains("room", form.StatusText, StringComparison.OrdinalIgnoreCase);

            form.Dispose();
        });
    }

    /// <summary>
    /// The start window's status line carries a blue dot beside its words, and the chat window's status line is
    /// the same part of the same program: the mark belongs there too. "The same" is measured, not admired - the
    /// dot is the same width, and it stands the same distance in from the strip's edge.
    /// </summary>
    [Fact]
    public void TheChatWindowsStatusLineCarriesTheSameDotAsTheStartWindow()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new Lantern.UI.HostForm(service);

            form.Show();
            Pump(10);

            using var shot = Painting.Painted(Find(form, "statusStrip"));

            var (first, widest) = Mark(shot, Palette.StatusConnected);

            Assert.True(first >= 0, "the chat window's status line has no mark in the connected colour beside its words");

            Assert.True(
                widest is >= 6 and <= 10,
                $"the mark is {widest} dots across, which is not the dot the start window wears");

            Assert.True(
                first >= 7,
                $"the mark starts {first} dots from the strip's left edge, where the start window's starts nine");

            form.Dispose();
        });
    }

    /// <summary>
    /// A blue dot that stays blue after the link has died is a mark that contradicts the sentence next to it. So
    /// the dot follows the state: the connected colour while the chat is up, and the offline colour the palette
    /// already owns once it is not - a dot and words saying the same thing.
    /// <para>
    /// The link is lost for real - a server stopping while a client's window is open - because that is the only way
    /// the state is reached; and the bar is photographed at the moment the window is told, because losing a link
    /// closes the window, and a closed window's status bar has no picture left to look at.
    /// </para>
    /// </summary>
    [Fact]
    public Task TheDotAgreesWithTheWordsWhenTheLinkIsLost()
        => Sta.RunAsync(async () =>
        {
            await using var server = new ChatServer(new BtLoopbackServer("Test Host"), "Test Host");
            await server.StartAsync();

            await using var cara = new ChatClient("Cara");
            await cara.ConnectAsync(server.Endpoint);
            await cara.JoinByNameWhenShownAsync("Room 1");

            using var form = new WatchingClient(cara);
            form.Show();

            await server.StopAsync();

            await Watch.UntilAsync(() => !form.Visible, "the window to step aside");

            // The words are what ConnectionLifecycleTests keeps; what is asked here is whether the mark beside
            // them changed its mind as well.

            var whenLost = Assert.Single(form.BarWhenLost);

            using (whenLost)
            {
                var (blue, _) = Mark(whenLost, Palette.StatusConnected);

                Assert.True(blue < 0, "the dot is still the connected colour while the bar says the link is gone");

                var (quiet, quietWidth) = Mark(whenLost, Palette.StatusOffline);

                Assert.True(
                    quiet >= 0 && quietWidth >= 4,
                    "the bar has lost its mark rather than saying the same thing in the offline colour");
            }
        });

    /// <summary>
    /// The client whose modals the test sits through - the box that says the link is gone, and the question about
    /// leaving the room that the window asks on its way out - and that photographs its own bar at the moment it is
    /// told, which is the last moment that bar exists.
    /// </summary>
    private sealed class WatchingClient : Lantern.UI.ClientForm
    {
        public WatchingClient(IChatService service)
            : base(service)
        {
        }

        /// <summary>The status line as painted, taken at each telling.</summary>
        public List<Bitmap> BarWhenLost { get; } = [];

        protected override void ShowConnectionLost(Exception error)
            => BarWhenLost.Add(Painting.Painted(Controls.Find("statusStrip", searchAllChildren: true).Single()));

        protected override bool ConfirmLeaveRoom(string roomName) => true;
    }

    /// <summary>
    /// Where the mark of one colour is in a status line: the first column holding it, and how wide it is at its
    /// widest.
    /// <para>
    /// The colour has to be asked for closely. The words beside the mark are dark ink on a pale strip, and their
    /// antialiased edges pass, on the way from ink to paper, through several colours that are not far from the
    /// saturated blue of the mark - measured, an eight-dot tolerance of 150 counted letters as a mark. Sixty is
    /// close enough that only the drawn mark answers.
    /// </para>
    /// </summary>
    private static (int First, int Widest) Mark(Bitmap shot, Color colour)
    {
        var first = -1;
        var widest = 0;

        for (var y = 0; y < shot.Height; y++)
        {
            var run = 0;

            for (var x = 0; x < Math.Min(40, shot.Width); x++)
            {
                if (Painting.Distance(shot.GetPixel(x, y), colour) > 60)
                {
                    run = 0;
                    continue;
                }

                run++;
                widest = Math.Max(widest, run);

                if (first < 0)
                {
                    first = x;
                }
            }
        }

        return (first, widest);
    }

    private static void Pump(int beats)
    {
        for (var beat = 0; beat < beats; beat++)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
    }

    private static Control Find(Control parent, string name)
        => parent.Controls.Find(name, searchAllChildren: true).FirstOrDefault()
            ?? throw new InvalidOperationException($"no control named {name}");
}
