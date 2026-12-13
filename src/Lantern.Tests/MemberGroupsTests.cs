using System.Drawing;
using System.Runtime.InteropServices;
using Lantern.Core;
using Lantern.Domain;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// The members column, grouped. <c>docs/ui-design/Chat window — redesign@1x.png</c> writes two small quiet words in
/// that column - <c>Host</c> over the one person running the chat, <c>Clients</c> over the rest - which is the
/// fastest way a window can say who to ask when something is wrong, and the reason a list of four identical rows
/// is not enough.
/// </summary>
/// <remarks>
/// <b>How a client knows.</b> The host holds a connection of its own and it is named: <see
/// cref="LocalParticipant.Id"/> is "the id reserved for the host's own window", and a member list travels with
/// those ids in it. So the grouping does not need anyone's permission or a new field on the wire - the person who
/// hosts a room is the member holding that connection, wherever the window asking happens to be. On the host's own
/// window the same fact is known locally, and both readings are allowed for.
/// </remarks>
[Collection("One window at a time")]
public class MemberGroupsTests
{
    [Fact]
    public void TheColumnIsGroupedByWhoIsHosting()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);

            Show(form);
            ((ListBox)form.Controls.Find("lstRooms", true)[0]).SelectedIndex = 0;
            Settle(form);

            var members = (ListBox)form.Controls.Find("lstMembers", true)[0];
            var labels = members.Items.Cast<object>().Select(item => item.ToString()).ToList();

            Assert.True(
                string.Join(" | ", labels) == "Host | Haitao (you) | Clients | User 2 | User 3",
                $"the members column reads: {string.Join(" | ", labels)}");
        });
    }

    /// <summary>The people are still all there - a grouping that swallowed a row would be worse than no grouping.</summary>
    [Fact]
    public void GroupingTheColumnDoesNotLoseAPerson()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);

            Show(form);
            ((ListBox)form.Controls.Find("lstRooms", true)[0]).SelectedIndex = 0;
            Settle(form);

            var members = (ListBox)form.Controls.Find("lstMembers", true)[0];
            var people = MemberGroups.People(members.Items.Cast<object>().ToList());

            Assert.True(people.Count == 3, $"the column lists {people.Count} people where three are in the room");

            Assert.True(
                people.All(person => !MemberGroups.IsGroup(person)),
                "a group label was counted as a person");
        });
    }

    /// <summary>Who the window takes to be hosting, including on a client window, which was not told.</summary>
    [Fact]
    public void TheHostIsTheMemberHoldingTheHostsOwnConnection()
    {
        var fromTheRoom = new User(LocalParticipant.Id, "Amira");
        var anotherClient = new User("peer2", "User 3");

        Assert.True(
            MemberGroups.HostsTheRoom(fromTheRoom, ownConnectionId: "self", localIsHost: false),
            "a member holding the host's own connection was not taken to be hosting");

        Assert.False(
            MemberGroups.HostsTheRoom(anotherClient, ownConnectionId: "self", localIsHost: false),
            "an ordinary client was taken to be hosting");

        // The same person, seen from the window that is doing the hosting: it knows its own connection.
        Assert.True(
            MemberGroups.HostsTheRoom(new User("self", "Bree"), ownConnectionId: "self", localIsHost: true),
            "the host's own window did not count itself as the host");
    }

    /// <summary>
    /// Two people who happen to be called the same thing are told apart by their connections, which is the only
    /// thing about them that is different — including the awkward pair, where the host is one of them.
    /// </summary>
    /// <remarks>
    /// Asked of the host's own window, because that is where it went wrong: the host used to recognise itself, and
    /// the other person, by name. A client called the same thing as the person hosting the room was therefore
    /// listed under the word <c>Host</c>, in a room where the one thing the column is for is saying who to ask.
    /// </remarks>
    [Fact]
    public void TwoPeopleOfOneNameAreNotTheSamePersonToTheWindow()
    {
        var host = new User("self", "Bree");
        var namesake = new User("peer1", "Bree");

        Assert.True(
            MemberGroups.HostsTheRoom(host, ownConnectionId: "self", localIsHost: true),
            "the host was not recognised among two people of its own name");

        Assert.False(
            MemberGroups.HostsTheRoom(namesake, ownConnectionId: "self", localIsHost: true),
            "a client sharing the host's name was taken to be hosting the room");

        // A window that does not know its own connection yet - not connected, or connected to a host older than
        // this - has only the name to go on. Said out loud as an expectation, because it is the one case where the
        // answer is deliberately the weak one.
        Assert.False(
            MemberGroups.HostsTheRoom(namesake, ownConnectionId: null, localIsHost: false),
            "a client window with no id of its own took an ordinary member to be the host");
    }

    [Fact]
    public void AGroupLabelIsQuietWordsAndWearsNoDisc()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);

            Show(form);
            ((ListBox)form.Controls.Find("lstRooms", true)[0]).SelectedIndex = 0;
            Settle(form);

            var members = (ListBox)form.Controls.Find("lstMembers", true)[0];

            using var shot = new Bitmap(members.Width, members.Height);
            members.DrawToBitmap(shot, new Rectangle(0, 0, members.Width, members.Height));

            var groups = Enumerable.Range(0, members.Items.Count).Where(row => MemberGroups.IsGroup(members.Items[row])).ToList();

            Assert.True(groups.Count == 2, $"the column carries {groups.Count} group labels; two were asked for");

            foreach (var row in groups)
            {
                var band = new Rectangle(0, row * members.ItemHeight, members.Width, members.ItemHeight);
                var words = Count(shot, band, Palette.Quiet);

                Assert.True(
                    words >= 12,
                    $"the group label on row {row} shows {words} dots of the quiet ink a label is written in");

                // No disc: the people below wear one, and a label that wore a disc would read as a person with no
                // name - which is the confusion the grouping exists to prevent.
                var discs = 0;

                foreach (var colour in new[] { Palette.Midnight, Palette.Harbor, Palette.SignalBlue })
                {
                    discs += Count(shot, new Rectangle(0, band.Top, 40, band.Height), colour);
                }

                Assert.True(discs == 0, $"the group label on row {row} wears {discs} dots of disc colour at its left edge");
            }

            form.Dispose();
        });
    }

    [Fact]
    public void AGroupLabelCannotBeChosen()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);

            Show(form);
            ((ListBox)form.Controls.Find("lstRooms", true)[0]).SelectedIndex = 0;
            Settle(form);

            var members = (ListBox)form.Controls.Find("lstMembers", true)[0];
            var group = Enumerable.Range(0, members.Items.Count).First(row => MemberGroups.IsGroup(members.Items[row]));

            var within = new Point(members.Width / 2, (group * members.ItemHeight) + (members.ItemHeight / 2));
            var lParam = (IntPtr)((within.Y << 16) | (within.X & 0xFFFF));

            SendMessage(members.Handle, WmLButtonDown, (IntPtr)0x0001, lParam);
            Pump(3);
            SendMessage(members.Handle, WmLButtonUp, IntPtr.Zero, lParam);
            Pump(3);

            Assert.True(
                members.SelectedIndex != group,
                $"pointing at the group label on row {group} chose it: the list is on row {members.SelectedIndex}");

            form.Dispose();
        });
    }

    // ------------------------------------------------------------------ helpers

    private const int WmLButtonDown = 0x0201;
    private const int WmLButtonUp = 0x0202;

    private static void Show(Form form)
    {
        form.TopMost = true;
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(60, 40);
        form.Show();
        form.BringToFront();
        form.Activate();

        Pump(12);
    }

    private static void Settle(Form form)
    {
        Pump(12);
    }

    private static void Pump(int beats)
    {
        for (var i = 0; i < beats; i++)
        {
            Application.DoEvents();
            Thread.Sleep(15);
        }
    }

    private static int Count(Bitmap shot, Rectangle area, Color colour)
    {
        var found = 0;

        for (var y = area.Top; y < Math.Min(area.Bottom, shot.Height); y++)
        {
            for (var x = area.Left; x < Math.Min(area.Right, shot.Width); x++)
            {
                var pixel = shot.GetPixel(x, y);

                if (Math.Abs(pixel.R - colour.R) <= 12 && Math.Abs(pixel.G - colour.G) <= 12 && Math.Abs(pixel.B - colour.B) <= 12)
                {
                    found++;
                }
            }
        }

        return found;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
}
