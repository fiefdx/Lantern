using System.Drawing;
using System.Windows.Forms;
using Lantern.Core;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// The right-hand column: the people in the room, each drawn as a person rather than as a word.
/// </summary>
/// <remarks>
/// <b>The mockup.</b> <c>docs/ui-design/Chat window — redesign@1x.png</c> gives the member list a disc with the
/// person's initial, their name in the darkest ink the palette owns, and something on the right that says how they
/// are doing: a blue dot for connected, "Receiving" in the darker amber for a file in flight, "Offline" in grey.
/// The colour sheet's status rule is the reason the last two are words and not only colours - "always pair a colour
/// with a label or icon" - and it is asserted here because it is the part a later change is most likely to drop.
/// <para>
/// What the mockup asks for that this program is not told: which of the people in a room is the host, and whether
/// anybody is offline. The member list is the list of connected people, so a member who is offline is not in it at
/// all; and nothing on the link says which participant owns the server. So there is no "Offline" row, and the
/// amber "HOST" word appears only in the host's own window, about the host - the one case where it is known rather
/// than guessed. Both are written up in <c>docs/notes/the-new-style.md</c>.
/// </para>
/// </remarks>
public class MemberColumnTests
{
    [Fact]
    public void EachMemberIsADiscANameAndALineUnderneath()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));
            form.Show();

            var members = (ListBox)Find(form, "lstMembers");

            Assert.Equal(DrawMode.OwnerDrawFixed, members.DrawMode);
            Assert.True(members.ItemHeight >= 30, $"a member row is {members.ItemHeight} px tall, which is not room for a disc and a name");

            using var shot = Paint(members);

            for (var row = 0; row < members.Items.Count; row++)
            {
                if (Lantern.UI.MemberGroups.IsGroup(members.Items[row]))
                {
                    // One of the two words the column is divided by. It wears no disc and no dot, and
                    // MemberGroupsTests asks about that on purpose.
                    continue;
                }

                var area = RowOf(members, row);

                // The disc: a solid shape at the left of the row, wide enough to be a disc and not a smudge. The
                // colour of it is chosen from the name, which is why the test asks about its width rather than its
                // exact hue - a different person may land on a different colour, and that is allowed.
                var disc = new Rectangle(area.Left, area.Top, 34, area.Height);

                Assert.True(
                    LongestRun(shot, disc, notPaper: true) >= 16,
                    $"row {row} ({members.Items[row]}) has no disc at its left edge");

                // The initial inside it: something bright enough to read against a dark disc.
                Assert.True(Lit(shot, disc, 190) > 8, $"row {row} has no initial in its disc");

                // And the name, to the right of the disc.
                var words = new Rectangle(area.Left + 38, area.Top, area.Width - 78, area.Height);

                Assert.True(Lit(shot, words, 120) > 60, $"row {row} has no name drawn in it");
            }

            // The rows are divided by hairlines rather than framed, which is how the mockup keeps a list of
            // people on the window's own paper from looking like a stack of cards.
            // Under the first *person*, not the first row: the word over them is not divided from the person it
            // is over, and a line there would make the heading look like another member with no name.
            var firstPerson = Enumerable.Range(0, members.Items.Count)
                .First(index => !Lantern.UI.MemberGroups.IsGroup(members.Items[index]));

            Assert.True(
                LongestRun(shot, new Rectangle(8, RowOf(members, firstPerson).Bottom - 2, members.Width - 16, 3), notPaper: false, colour: Palette.Mist) > members.Width / 2,
                "there is no hairline under the first member");

            form.Dispose();
        });
    }

    [Fact]
    public void EveryMemberSaysTheyAreThereWithoutRelyingOnColourAlone()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));
            form.Show();

            var members = (ListBox)Find(form, "lstMembers");
            using var shot = Paint(members);

            for (var row = 0; row < members.Items.Count; row++)
            {
                if (Lantern.UI.MemberGroups.IsGroup(members.Items[row]))
                {
                    continue;
                }

                // Connected is the plain state, and the mockup marks it with a dot rather than a word: a dot is
                // an icon, so the sheet's "pair a colour with a label or icon" is met, and the fifteen members of
                // a room do not each need the word "connected" spelled out.
                var right = new Rectangle(RowOf(members, row).Right - 40, RowOf(members, row).Top, 40, RowOf(members, row).Height);

                Assert.True(
                    Count(shot, right, Palette.StatusConnected) >= 6,
                    $"row {row} ({members.Items[row]}) has no mark saying this person is here");
            }

            form.Dispose();
        });
    }

    [Fact]
    public void APersonSendingAFileIsNamedInAmberWordsNotJustAPatchOfColour()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);
            form.Show();

            ((ListBox)Find(form, "lstRooms")).SelectedIndex = 0;

            // Joining a room is a request, and the window answers it on the way round the message loop.
            for (var i = 0; i < 20; i++)
            {
                Application.DoEvents();
                Thread.Sleep(10);
            }

            var members = (ListBox)Find(form, "lstMembers");
            var sender = RowIndexOf(members, "User 2");
            var idle = RowIndexOf(members, "User 3");

            Assert.True(sender >= 0 && idle >= 0, "the test's own room does not hold the two people it is about");

            // Before: nothing amber about anybody.
            using (var before = Paint(members))
            {
                Assert.True(Count(before, RowOf(members, sender), Palette.AccentInk) == 0, "amber before anything is in flight");
            }

            service.SimulateIncomingFile("spreadsheet.xlsx", 20_480, from: "User 2");

            using var after = Paint(members);

            Assert.True(
                Count(after, RowOf(members, sender), Palette.AccentInk) > 20,
                $"the row for {members.Items[sender]} says nothing about the file coming from that person");

            Assert.True(
                Count(after, RowOf(members, idle), Palette.AccentInk) == 0,
                "a person with no file in flight is wearing the pending colour too");

            // The amber is the sheet's pending colour, and it is the darker one: the bright accent is a surface and
            // would not be readable as a word.
            Assert.True(
                Palette.Contrast(Palette.AccentInk, Palette.Card) >= 4.5,
                "the pending word is not readable on the surface it is written on");

            form.Dispose();
        });
    }

    /// <summary>Painting the column has not changed what the column is for: the people in the room.</summary>
    [Fact]
    public void TheColumnStillNamesEverybodyInTheRoom()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);
            form.Show();

            ((ListBox)Find(form, "lstRooms")).SelectedIndex = 0;

            // Joining a room is a request, and the window answers it on the way round the message loop.
            for (var i = 0; i < 20; i++)
            {
                Application.DoEvents();
                Thread.Sleep(10);
            }

            var members = (ListBox)Find(form, "lstMembers");

            // Three people, which is not the same number as rows in the column: the column is divided by who is
            // hosting, and the two words it divides them with are rows too (MemberGroupsTests counts those).
            var listed = MemberGroups.People(members.Items.Cast<object>().ToList()).Count;

            Assert.Equal(3, listed);
            Assert.Contains("Haitao (you)", members.Items.Cast<object>().Select(row => row.ToString()));
            Assert.Contains("User 2", members.Items.Cast<object>().Select(row => row.ToString()));

            // The header says how many there are, which is the one number a person wants from that column.
            var header = Find(form, "lblMembersHeader").Text;
            Assert.Equal("Members (3)", header);

            // And a member leaving takes their row with it: the painting reads the same list the window does.
            var leaving = 0;

            for (var i = 0; i < service.Members.Count; i++)
            {
                if (service.Members[i].Nickname == "User 3")
                {
                    leaving = i;
                }
            }

            service.Members.RemoveAt(leaving);

            for (var i = 0; i < 10; i++)
            {
                Application.DoEvents();
                Thread.Sleep(10);
            }

            Assert.Equal(2, MemberGroups.People(members.Items.Cast<object>().ToList()).Count);
            Assert.DoesNotContain("User 3", members.Items.Cast<object>().Select(row => row.ToString()));

            // The header counts them, which is the one number anybody wants from that column.
            Assert.Equal("Members (2)", Find(form, "lblMembersHeader").Text);

            form.Dispose();
        });
    }

    /// <summary>
    /// The suffix that says which row is yours. It is set apart from the name by ink, not repeated beside it: the
    /// list holds the whole phrase once and the column writes the name and the suffix in two passes.
    /// </summary>
    [Fact]
    public void TheFactThatARowIsYoursIsSaidOnceAndMoreQuietlyThanTheName()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));
            form.Show();

            ((ListBox)Find(form, "lstRooms")).SelectedIndex = 0;

            for (var i = 0; i < 20; i++)
            {
                Application.DoEvents();
                Thread.Sleep(10);
            }

            var members = (ListBox)Find(form, "lstMembers");
            var row = RowIndexOf(members, "Haitao (you)");

            Assert.True(row >= 0, "the column does not say which row is the one using this window");

            using var shot = Paint(members);
            var area = RowOf(members, row);

            // The band the suffix stands in, measured the way the column measures it.
            var disc = new Rectangle(area.Left + 8, area.Top + ((area.Height - 22) / 2), 22, 22);
            var nameWidth = TextRenderer.MeasureText("Haitao", members.Font, Size.Empty, TextFormatFlags.NoPrefix).Width;
            var suffix = new Rectangle(
                disc.Right + 8 + nameWidth + 5,
                area.Top,
                TextRenderer.MeasureText("(you)", members.Font, Size.Empty, TextFormatFlags.NoPrefix).Width + 6,
                area.Height);

            Assert.True(
                Count(shot, suffix, Palette.Quiet) >= 8,
                "nothing in the quiet ink a suffix is written in stands where it belongs, after the name");

            var dark = 0;

            for (var y = suffix.Top; y < Math.Min(suffix.Bottom, shot.Height); y++)
            {
                for (var x = suffix.Left; x < Math.Min(suffix.Right, shot.Width); x++)
                {
                    var pixel = shot.GetPixel(x, y);

                    if ((pixel.R + pixel.G + pixel.B) / 3 < 120)
                    {
                        dark++;
                    }
                }
            }

            Assert.True(
                dark <= 4,
                $"the band where the suffix stands holds {dark} dots as dark as the name, which is the suffix written twice");

            form.Dispose();
        });
    }

    // ------------------------------------------------------------------ helpers

    private static Bitmap Paint(ListBox members)
    {
        var shot = new Bitmap(members.Width, members.Height);
        members.DrawToBitmap(shot, new Rectangle(0, 0, members.Width, members.Height));

        return shot;
    }

    /// <summary>
    /// The two words the column is divided by are headings over the people under them, so they have to begin where
    /// the discs begin. A heading placed by a text layout rather than by the same measurement picks up the padding
    /// that layout adds around a word, and "Host" and "Clients" end up standing several dots to the right of the
    /// people they introduce - which reads as a third column rather than as a label over this one.
    /// </summary>
    [Fact]
    public void TheWordsThatDivideTheColumnBeginWhereTheDiscsDo()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));
            form.Show();

            var members = (ListBox)Find(form, "lstMembers");

            using var shot = Paint(members);

            var heading = -1;
            var person = -1;

            for (var row = 0; row < members.Items.Count; row++)
            {
                var entry = members.Items[row];

                if (heading < 0 && MemberGroups.IsGroup(entry))
                {
                    heading = row;
                }

                if (person < 0 && !MemberGroups.IsGroup(entry))
                {
                    person = row;
                }
            }

            Assert.True(heading >= 0 && person >= 0, "the column has no heading and a person to line it up with");

            var whereTheWordStarts = FirstInk(shot, RowOf(members, heading), members.BackColor);
            var whereTheDiscStarts = FirstInk(shot, RowOf(members, person), members.BackColor);

            // Three dots, not zero: the disc is a circle drawn with antialiasing, so its ink reaches a dot or two
            // outside the box it is given, and no heading can be expected to bleed the same way.
            Assert.True(
                Math.Abs(whereTheWordStarts - whereTheDiscStarts) <= 3,
                $"'{members.Items[heading]}' starts at x={whereTheWordStarts} but the disc of the person under it starts at x={whereTheDiscStarts}");
        });
    }

    /// <summary>The first column of a row that holds any ink at all, or -1 when the row is empty.</summary>
    private static int FirstInk(Bitmap shot, Rectangle row, Color paper)
    {
        for (var x = row.Left; x < Math.Min(row.Right, shot.Width); x++)
        {
            for (var y = row.Top; y < Math.Min(row.Bottom, shot.Height); y++)
            {
                var pixel = shot.GetPixel(x, y);

                if (Math.Abs(pixel.R - paper.R) > 20 || Math.Abs(pixel.G - paper.G) > 20 || Math.Abs(pixel.B - paper.B) > 20)
                {
                    return x;
                }
            }
        }

        return -1;
    }

    private static Rectangle RowOf(ListBox members, int index)
        => new(0, index * members.ItemHeight, members.Width, members.ItemHeight);

    private static int RowIndexOf(ListBox members, string nickname)
    {
        for (var i = 0; i < members.Items.Count; i++)
        {
            if (string.Equals(members.Items[i]?.ToString(), nickname, StringComparison.Ordinal))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>The longest unbroken stretch across an area of either "not the paper" or one exact colour.</summary>
    private static int LongestRun(Bitmap shot, Rectangle area, bool notPaper, Color colour = default)
    {
        var best = 0;

        for (var y = area.Top; y < Math.Min(area.Bottom, shot.Height); y++)
        {
            var run = 0;

            for (var x = area.Left; x < Math.Min(area.Right, shot.Width); x++)
            {
                var pixel = shot.GetPixel(x, y);

                var matches = notPaper
                    ? Math.Abs(pixel.G - Palette.Paper.G) > 18
                    : Close(pixel, colour, 12);

                run = matches ? run + 1 : 0;
                best = Math.Max(best, run);
            }
        }

        return best;
    }

    private static int Count(Bitmap shot, Rectangle area, Color colour)
    {
        var matching = 0;

        for (var y = area.Top; y < Math.Min(area.Bottom, shot.Height); y++)
        {
            for (var x = area.Left; x < Math.Min(area.Right, shot.Width); x++)
            {
                if (Close(shot.GetPixel(x, y), colour, 20))
                {
                    matching++;
                }
            }
        }

        return matching;
    }

    private static int Lit(Bitmap shot, Rectangle area, int brightness)
    {
        var lit = 0;

        for (var y = area.Top; y < Math.Min(area.Bottom, shot.Height); y++)
        {
            for (var x = area.Left; x < Math.Min(area.Right, shot.Width); x++)
            {
                if (shot.GetPixel(x, y).G >= brightness)
                {
                    lit++;
                }
            }
        }

        return lit;
    }

    private static bool Close(Color actual, Color wanted, int tolerance)
        => Math.Abs(actual.R - wanted.R) <= tolerance
            && Math.Abs(actual.G - wanted.G) <= tolerance
            && Math.Abs(actual.B - wanted.B) <= tolerance;

    private static Control Find(Control parent, string name)
        => Search(parent, name) ?? throw new Xunit.Sdk.XunitException($"nothing named {name} anywhere under {parent.Name}");

    /// <summary>Says nothing when the control is not in this branch - a miss is normal while searching, not an answer.</summary>
    private static Control? Search(Control parent, string name)
    {
        foreach (var child in parent.Controls)
        {
            if (child is not Control control)
            {
                continue;
            }

            if (control.Name == name)
            {
                return control;
            }

            if (Search(control, name) is { } deeper)
            {
                return deeper;
            }
        }

        return null;
    }
}
