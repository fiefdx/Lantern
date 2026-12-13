using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Lantern.Core;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// The left column: a dark rail of rooms, with the room you are in picked out of it.
/// </summary>
/// <remarks>
/// <b>The mockup.</b> <c>docs/ui-design/Chat window — redesign@1x.png</c> draws the room list as something else
/// entirely: a Midnight column running the height of the window, its rooms listed in light ink, the chosen one a
/// rounded Harbor band with an amber "#" and white bold words. That is not decoration - it is how the picture says
/// "this column is the plumbing, that one is the conversation", and it is the single biggest difference between
/// the old three-identical-white-columns layout and the new one.
/// <para>
/// What the picture also draws, and this program has nothing to draw it with: a count on each room. Those digits
/// in the mockup are unread messages, and nothing in the domain counts messages that arrived in a room you are
/// not standing in. So there is no badge, rather than a badge that says nothing - recorded in
/// <c>docs/notes/the-new-style.md</c> with the other things the mockups ask for that are features, not styling.
/// </para>
/// </remarks>
[Collection("One window at a time")]
public class RoomRailTests
{
    /// <summary>How tall a row is, once the list is being drawn by hand.</summary>
    private const int RowHeight = 26;

    [Fact]
    public void TheRailIsDarkAndItIsFlushWithTheWindow()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));
            form.Show();

            // Midnight, and the header a step quieter than the rooms themselves: the mockup's "ROOMS" is a label
            // over a list, not a heading competing with the room names under it.
            AssertSame(Palette.Midnight, Ink(form, "pnlRooms").Back, "the rail");
            AssertSame(Palette.Midnight, Ink(form, "lstRooms").Back, "the list itself");
            AssertSame(Palette.Quiet, Ink(form, "lblRoomsHeader").Fore, "the Rooms header, on a dark surface");

            // Flush: the mockup's column touches the left, top and bottom of the window, and a column with three
            // pixels of paper around it is a card, which is the wrong thing for the plumbing to be.
            var rail = Control(form, "pnlRooms");
            var window = form.RectangleToScreen(form.ClientRectangle);
            var edge = OnScreen(rail);

            Assert.True(edge.Left == window.Left, $"the rail starts {edge.Left - window.Left} px in from the window's left edge");
            // Below the menu bar, and down to the top of the status strip: the rail is the full height of what is
            // left once the window has said its two standing lines.
            var menu = OnScreen(Control(form, "menuStrip"));

            Assert.True(edge.Top == menu.Bottom, $"the rail starts {edge.Top - menu.Bottom} px below the menu bar");

            var strip = OnScreen(Control(form, "statusStrip"));

            Assert.True(
                edge.Bottom == strip.Top,
                $"the rail stops {strip.Top - edge.Bottom} px above the status strip");

            form.Dispose();
        });
    }

    [Fact]
    public void TheChosenRoomIsAPartOfTheRailRatherThanABoxAroundSomeWords()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));
            form.Show();

            var rooms = (ListBox)Control(form, "lstRooms");

            // Drawn by hand, because a list drawn by Windows puts a square blue band behind the words, and the
            // mockup's band is a rounded one with an amber mark at its left edge.
            Assert.Equal(DrawMode.OwnerDrawFixed, rooms.DrawMode);
            Assert.True(rooms.ItemHeight >= RowHeight, $"a row is {rooms.ItemHeight} px tall; the mockup's has room for a word and a mark in it");

            // A window that has not entered a room has no chosen row - the rail is dark and every name is the
            // same ink - so "picked out" means something here rather than being a decoration that is always on.
            using var asItOpens = new Bitmap(rooms.Width, rooms.Height);
            rooms.DrawToBitmap(asItOpens, new Rectangle(0, 0, rooms.Width, rooms.Height));

            Assert.True(LongestRun(asItOpens, RowMiddle(rooms, 0), Palette.Harbor) <= 4, "a band is painted before any room is chosen");

            rooms.SelectedIndex = 0;

            using var shot = new Bitmap(rooms.Width, rooms.Height);
            rooms.DrawToBitmap(shot, new Rectangle(0, 0, rooms.Width, rooms.Height));

            var chosen = RowMiddle(rooms, 0);
            var other = RowMiddle(rooms, 1);

            // A band, not a scattering: measured as the longest unbroken stretch of Harbor across the row. This
            // is not pedantry - the anti-aliased edge of a light letter on a dark rail passes within a whisker of
            // Harbor, so a pixel count says "band" for ink alone. A band is wide, and only a band is wide.
            var across = LongestRun(shot, chosen, Palette.Harbor);
            var elsewhere = LongestRun(shot, other, Palette.Harbor);

            Assert.True(
                across > rooms.Width / 2,
                $"the chosen row's band is {across} px across a list {rooms.Width} px wide");

            Assert.True(elsewhere <= 4, $"the row that is not chosen has a {elsewhere} px band of Harbor in it");

            // The amber mark belongs to the chosen row only: in the mockup the "#" of the room you are in is the
            // accent, and every other room's is grey like its name.
            Assert.True(Count(shot, chosen, Palette.LanternAmber) > 8, "the chosen row has no amber mark at its left edge");
            Assert.True(Count(shot, other, Palette.LanternAmber) == 0, "a room you are not in has an amber mark, which is the mark that means chosen");

            // And the words are still the point: light ink on the dark rail, and whiter still on the chosen row.
            // Measured as "how much of this row is brighter than the rail", not as a count of the ink's exact
            // colour: text is drawn with subpixel colour fringes, so the pixels of a letter are not the colour the
            // code asked for, and a test that compared channels would be reading the rasteriser.
            Assert.True(Lit(shot, other, 120) > 60, "the name of an unchosen room is barely drawn");
            Assert.True(Lit(shot, chosen, 190) > 40, "the name of the chosen room is not drawn in white bold");

            form.Dispose();
        });
    }

    /// <summary>The room list still says which room is which, after all the painting.</summary>
    [Fact]
    public void PaintingTheRowsByHandHasNotLostTheRooms()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);
            form.Show();

            var rooms = (ListBox)Control(form, "lstRooms");

            Assert.Equal(3, rooms.Items.Count);
            Assert.Equal("Room 1", rooms.Items[0].ToString());

            // Picking a row still picks the room, not the pixels: a row is a Room, and that is what the rest of
            // the window acts on.
            rooms.SelectedIndex = 2;
            Assert.Equal("Room 3", rooms.SelectedItem!.ToString());

            // A room added while the window is open appears in the rail, drawn like the others.
            service.CreateRoomAsync("Field trip").GetAwaiter().GetResult();

            Assert.Equal(4, rooms.Items.Count);
            Assert.Contains("Field trip", rooms.Items.Cast<object>().Select(row => row.ToString()));

            form.Dispose();
        });
    }

    /// <summary>
    /// The buttons in the top of the rail are where a pointer can reach them.
    /// </summary>
    /// <remarks>
    /// <b>This one was written after the fix, not before it.</b> The room buttons - the host's New and Delete,
    /// the client's Leave - were anchored to the right edge of a header strip whose width they were pinned past,
    /// so they sat outside the strip they belonged to: created, enabled, reachable from the Edit menu and from
    /// Ctrl+N and Ctrl+D, and not one pixel of them on the screen. Four tests asked whether they existed and none
    /// asked whether they could be seen, which is the difference a suite can keep missing until a mockup with a
    /// "+" drawn in that corner turns up. So the assertion is the one that would have failed: the button is inside
    /// the strip, and a click at the middle of it lands on it.
    /// </remarks>
    [Fact]
    public void TheButtonsAtTheTopOfTheRailCanBePointedAt()
    {
        Sta.Run(() =>
        {
            Check(new HostForm(new FakeChatService("Haitao")), "btnNew", "btnRename", "btnDelete");
            Check(new ClientForm(new FakeChatService("Haitao")), "btnLeave");
        });
    }

    /// <summary>
    /// The rail's room buttons are marks rather than words.
    /// </summary>
    /// <remarks>
    /// <c>Chat window — redesign@1x.png</c> puts a "+" in a rounded square at the right of the ROOMS heading -
    /// filled #22385A (<see cref="Palette.SelectedOnDark"/>) on the Midnight rail, the mark in #DDE3EA
    /// (<see cref="Palette.OnDark"/>). Two reasons the mock is right and the words were wrong: the rail is a narrow
    /// column with two buttons in a row of it, where "New" and "Delete" take the room a room name needs; and a
    /// button that says "New" in English says it in the machine's language, which is the one thing the window
    /// stopped doing when it chose its own culture. The words have not gone - they are where a person who cannot
    /// see the screen and a person hovering the pointer both get them: <see cref="Control.AccessibleName"/> and the
    /// tooltip.
    /// </remarks>
    [Theory]
    [InlineData("btnNew")]
    [InlineData("btnRename")]
    [InlineData("btnDelete")]
    public void TheRoomButtonsSayNothing(string name)
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));

            form.Show();
            Settle(form);

            var button = (Button)Control(form, name);

            Assert.True(
                button.Text.Length == 0,
                $"{name} still reads \"{button.Text}\": the rail's buttons are drawn as marks");

            Assert.True(
                !string.IsNullOrWhiteSpace(button.AccessibleName),
                $"{name} has no AccessibleName - a button with no words has to say what it does somewhere a screen reader can read it");
        });
    }

    /// <summary>
    /// The mark on the add button is a plus: two arms crossing at the middle of the button.
    /// </summary>
    [Fact]
    public void TheAddButtonIsDrawnAsAPlus()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));

            form.Show();
            Settle(form);

            var button = (Button)Control(form, "btnNew");

            using var shot = Shot(button);

            var middleX = button.Width / 2;
            var middleY = button.Height / 2;

            Assert.True(
                IsLight(shot.GetPixel(middleX, middleY)),
                $"the middle of the add button is #{shot.GetPixel(middleX, middleY).ToArgb() & 0xFFFFFF:X6}: a plus crosses there");

            Assert.True(
                RowRun(shot, middleY) >= 8,
                $"the add button's horizontal arm is {RowRun(shot, middleY)} dots across");

            Assert.True(
                ColumnRun(shot, middleX) >= 8,
                $"the add button's vertical arm is {ColumnRun(shot, middleX)} dots down");
        });
    }

    /// <summary>
    /// The mark on the remove button is a bin: a lid across the top and hollow beneath it, so it cannot be
    /// mistaken for the plus beside it.
    /// </summary>
    [Fact]
    public void TheRemoveButtonIsDrawnAsABin()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));

            form.Show();
            Settle(form);

            var button = (Button)Control(form, "btnDelete");

            using var shot = Shot(button);

            var middleX = button.Width / 2;
            var middleY = button.Height / 2;

            Assert.True(
                !IsLight(shot.GetPixel(middleX, middleY)),
                $"the middle of the remove button is lit: #new and #delete would look alike at a glance in a narrow rail");

            // The lid: ink across a row in the upper half of the button. The mark is drawn at its own size in the
            // middle of the button, so the row it lands on is the mark's business, not this claim's.
            var lid = 0;

            for (var y = button.Height / 5; y < button.Height / 2; y++)
            {
                lid = Math.Max(lid, RowRun(shot, y));
            }

            Assert.True(lid >= 7, $"the remove button has no lid across its top: its widest lit run up there is {lid} dots");

            // The body: ink down each side, and air between them.
            var left = 0;
            var right = 0;

            for (var x = button.Width / 4; x < button.Width * 3 / 4; x++)
            {
                if (IsLight(shot.GetPixel(x, middleY)))
                {
                    if (x < middleX)
                    {
                        left++;
                    }
                    else
                    {
                        right++;
                    }
                }
            }

            Assert.True(
                left > 0 && right > 0,
                $"the remove button's body has {left} dots of ink on its left and {right} on its right - a bin has sides");
        });
    }

    /// <summary>
    /// The add button stands out from the rail it is cut into, as the mock has it.
    /// </summary>
    [Fact]
    public void TheAddButtonIsFilledAsTheMockFillsIt()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));

            form.Show();
            Settle(form);

            var button = (Button)Control(form, "btnNew");

            using var shot = Shot(button);

            // The fill has to be the most common thing in the square, which is how a mark, a focus ring and four
            // rounded corners are all allowed to be in the way of a single pixel.
            var filled = Count(shot, new Rectangle(0, 0, button.Width, button.Height), Palette.SelectedOnDark);

            Assert.True(
                filled >= button.Width * button.Height / 3,
                $"of the {button.Width * button.Height} pixels in the add button, {filled} are the mock's fill #{Palette.SelectedOnDark.ToArgb() & 0xFFFFFF:X6} - the rail it is cut into is #{Palette.Midnight.ToArgb() & 0xFFFFFF:X6}");
        });
    }

    /// <summary>
    /// Where the two management buttons stand. The mock puts its "+" in the corner at the right of the ROOMS
    /// heading, and the pair arrived left-grouped inside a strip that is itself docked to the right: fifty-four
    /// dots of empty strip to their right, which reads as if they belonged to the label rather than to the column,
    /// and on the client's narrower strip it pushed the Leave button towards the middle of the window.
    /// </summary>
    [Fact]
    public void TheRoomButtonsStandInTheRightHandCornerOfTheRail()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));
            form.Show();
            Settle(form);

            var added = OnScreen(Control(form, "btnNew"));
            var bin = OnScreen(Control(form, "btnDelete"));
            var rooms = OnScreen(Control(form, "lstRooms"));

            // The pair ends where the list under it ends. Within a few pixels, because the strip and the list are
            // inset from the rail by their own margins and nobody is asking those two insets to be identical.
            Assert.True(
                Math.Abs(rooms.Right - bin.Right) <= 4,
                $"the bin ends {bin.Right} and the room list ends {rooms.Right}: the buttons are {rooms.Right - bin.Right} px short of the right side of the column they manage");

            Assert.True(
                added.Right <= bin.Left + 1,
                $"the plus (right edge {added.Right}) and the bin (left edge {bin.Left}) are not side by side");
        });
    }

    /// <summary>The client's strip holds one mark, and it belongs in the same corner.</summary>
    [Fact]
    public void TheLeaveButtonStandsInTheRightHandCornerOfTheRail()
    {
        Sta.Run(() =>
        {
            using var form = new ClientForm(new FakeChatService("Haitao"));
            form.Show();
            Settle(form);

            var leave = OnScreen(Control(form, "btnLeave"));
            var rooms = OnScreen(Control(form, "lstRooms"));

            Assert.True(
                Math.Abs(rooms.Right - leave.Right) <= 4,
                $"the Leave button ends {leave.Right} and the room list ends {rooms.Right}: it is {rooms.Right - leave.Right} px short of the right side of the column it manages");
        });
    }

    /// <summary>
    /// The client's one room action is a mark too, in the same square the host's marks are.
    /// </summary>
    /// <remarks>
    /// The host's rail chose marks a while ago - a plus, a pencil, a bin - and the client's kept the word “Leave” in
    /// a chip of its own, so the same corner of the same window was drawn two ways depending on which end of the
    /// cable somebody is sitting at. It was also the last English left in a window that sets its own culture: a
    /// client on a machine in another language had a button nobody there could read the name of. The words have not
    /// gone - they are the <see cref="Control.AccessibleName"/> and the tooltip, exactly as they are for the host's.
    /// </remarks>
    [Fact]
    public void TheLeaveButtonIsAMarkAndNotAWord()
    {
        Sta.Run(() =>
        {
            using var form = new ClientForm(new FakeChatService("Haitao"));

            form.Show();
            Settle(form);

            var leave = (Button)Control(form, "btnLeave");

            Assert.True(
                leave.Text.Length == 0,
                $"btnLeave still reads \"{leave.Text}\": the room buttons on the rail are drawn as marks");

            Assert.True(
                !string.IsNullOrWhiteSpace(leave.AccessibleName),
                "btnLeave has no AccessibleName - a button with no words has to say what it does somewhere a screen reader can read it");

            Assert.NotNull(leave.Image);

            // The same square the host's three are, so the corner of the rail is one shape whatever somebody is
            // allowed to do in the room.
            Assert.Equal(leave.Height, leave.Width);

            // And the mark is actually on the button rather than merely assigned to it. A doorway has ink on its
            // left - the jamb - and ink on its right - the head of the arrow going out through the opening - and a
            // button that had painted nothing at all has neither.
            using var shot = Shot(leave);

            var left = 0;
            var right = 0;

            for (var y = 0; y < shot.Height; y++)
            {
                for (var x = 0; x < shot.Width; x++)
                {
                    if (!IsLight(shot.GetPixel(x, y)))
                    {
                        continue;
                    }

                    if (x < shot.Width / 2)
                    {
                        left++;
                    }
                    else
                    {
                        right++;
                    }
                }
            }

            Assert.True(
                left > 4 && right > 4,
                $"btnLeave paints {left} pixels of mark on its left half and {right} on its right - a doorway is a jamb on one side and an arrow head on the other");
        });
    }


    /// <summary>
    /// The pencil for renaming stands between the plus that makes a room and the bin that removes one.
    /// </summary>
    /// <remarks>
    /// The three things a host does to a room, in the order somebody reaches for them: make one, change its name,
    /// destroy it. Renaming already existed in the Edit menu and nowhere else, which is how a room called "New
    /// Room" stayed called that.
    /// <para>
    /// It sits between the other two rather than after them because the bin is the destructive end of the row: a
    /// pencil slipped in at the right hand end puts it one pixel from the thing that deletes the room, and the
    /// order of controls in a flow strip is also the order Tab walks them in.
    /// </para>
    /// </remarks>
    [Fact]
    public void ThePencilStandsBetweenThePlusAndTheBin()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));

            form.Show();
            Settle(form);

            var added = OnScreen(Control(form, "btnNew"));
            var pencil = OnScreen(Control(form, "btnRename"));
            var bin = OnScreen(Control(form, "btnDelete"));

            Assert.True(
                pencil.Left >= added.Right - 1 && pencil.Right <= bin.Left + 1,
                $"the pencil runs {pencil.Left}-{pencil.Right}, the plus ends at {added.Right} and the bin starts at {bin.Left}: it is not between them");

            // One of these, not a fourth shape: the same dots as its neighbours, so the row of them reads as a set.
            Assert.True(
                pencil.Width == added.Width && pencil.Height == added.Height,
                $"the pencil is {pencil.Width} by {pencil.Height} and its neighbours are {added.Width} by {added.Height}");
        });
    }

    /// <summary>
    /// What stands on the rename button is a pencil: a body with width, narrowing to a writing point at the lower
    /// left, with a flat end at the upper right.
    /// </summary>
    /// <remarks>
    /// The mark used to be a line with two ticks across it. Measured, it was a diagonal, and the test was satisfied;
    /// seen, it was a slash, and a slash in a toolbar means nothing or means "no". So the claims here are about the
    /// things that make the shape a pencil rather than about it being diagonal: that it has a body thick enough to
    /// hold, that the body narrows towards one end, that ink reaches both ends of the diagonal, and that the two
    /// corners off the diagonal are empty - which is also what keeps it from being the bin, or a wedge.
    /// <para>
    /// Nothing here compares the mark against a picture of a pencil. The claims are the ones that would fail if the
    /// mark were unreadable, and they survive being drawn again by hand.
    /// </para>
    /// </remarks>
    [Fact]
    public void ThePencilIsDrawnAsAPencil()
    {
        Sta.Run(() =>
        {
            using var form = new HostForm(new FakeChatService("Haitao"));

            form.Show();
            Settle(form);

            var button = (Button)Control(form, "btnRename");

            using var shot = Shot(button);

            var box = InkBounds(shot);

            // Long, and along the diagonal. The length is what tells this mark apart from the plus it stands beside,
            // so the pencil is drawn across its button rather than inside it.
            Assert.True(
                box.Width >= 10 && box.Height >= 10,
                $"the mark is {box.Width} by {box.Height} dots of ink: a pencil is drawn across its button");

            // The writing point at one end of the diagonal and the flat end at the other.
            Assert.True(
                LitNear(shot, new Point(box.Left, box.Bottom - 1), 2),
                "the mark holds no ink at its lower left, where a pencil's point is");

            Assert.True(
                LitNear(shot, new Point(box.Right - 1, box.Top), 2),
                "the mark holds no ink at its upper right, where the pencil's end is");

            // Not a wedge, and not the bin: the corners off the diagonal are empty.
            Assert.True(
                !LitNear(shot, new Point(box.Left, box.Top), 2) && !LitNear(shot, new Point(box.Right - 1, box.Bottom - 1), 2),
                "the mark holds ink at the corners off its diagonal, which a pencil does not");

            // A body rather than a hairline, and one that narrows. Both are measured along the row, because a row
            // is where whole dots live: the mark runs at forty-five degrees, and a pencil five dots wide lies seven
            // dots across any row it crosses, while a line from corner to corner lies two or three and reads as a
            // slash. The same row is read a sixth of the mark's height above the writing point, where a pencil has
            // narrowed and a slash has not - measured two dots above the bottom of the mark, which is where the
            // point has already begun and a straight line has not.
            var widest = 0;

            for (var y = box.Top; y < box.Bottom; y++)
            {
                widest = Math.Max(widest, RowRun(shot, y));
            }

            var atThePoint = RowRun(shot, box.Bottom - 2);

            Assert.True(
                widest >= 5,
                $"the widest the mark ever lies is {widest} dots across a row: that is a stroke, not the body of a pencil");

            // Two dots of narrowing, not more to be asked for: at sixteen dots across the whole point of the
            // pencil is four rows tall, and antialiasing spends a dot of that on each edge.
            Assert.True(
                atThePoint <= widest - 2,
                $"the mark is {widest} dots across at its widest and {atThePoint} near its point: it does not narrow, so it is a slash rather than a pencil");

            // Not the plus: a cross is widest along its middle row, and that row runs the whole width of the mark.
            var middleRow = (box.Top + box.Bottom) / 2;

            Assert.True(
                !(IsLight(shot.GetPixel(box.Left + 1, middleRow)) && IsLight(shot.GetPixel(box.Right - 2, middleRow))),
                "the mark's middle row runs its whole width, which is how a plus sits in its button");
        });
    }

    /// <summary>The box the mark's own ink fills - the mark's size, whatever the button's is.</summary>
    private static Rectangle InkBounds(Bitmap shot)
    {
        var left = shot.Width;
        var top = shot.Height;
        var right = -1;
        var bottom = -1;

        for (var y = 0; y < shot.Height; y++)
        {
            for (var x = 0; x < shot.Width; x++)
            {
                if (!IsLight(shot.GetPixel(x, y)))
                {
                    continue;
                }

                left = Math.Min(left, x);
                right = Math.Max(right, x);
                top = Math.Min(top, y);
                bottom = Math.Max(bottom, y);
            }
        }

        Assert.True(right >= left, "the rename button carries no mark at all");

        return Rectangle.FromLTRB(left, top, right + 1, bottom + 1);
    }

    /// <summary>Whether any ink lies within a few dots of a place.</summary>
    private static bool LitNear(Bitmap shot, Point place, int slack)
    {
        for (var dy = -slack; dy <= slack; dy++)
        {
            for (var dx = -slack; dx <= slack; dx++)
            {
                var x = place.X + dx;
                var y = place.Y + dy;

                if (x >= 0 && y >= 0 && x < shot.Width && y < shot.Height && IsLight(shot.GetPixel(x, y)))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static void Settle(Form form)
    {
        form.BringToFront();
        form.Activate();

        for (var i = 0; i < 20; i++)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
    }

    private static Bitmap Shot(Button button)
    {
        var shot = new Bitmap(button.Width, button.Height);
        button.DrawToBitmap(shot, new Rectangle(0, 0, button.Width, button.Height));

        return shot;
    }

    private static bool IsLight(Color colour) => colour.G >= 150 && colour.B >= 140;

    private static int RowRun(Bitmap shot, int y)
    {
        var best = 0;
        var run = 0;

        for (var x = 0; x < shot.Width; x++)
        {
            run = IsLight(shot.GetPixel(x, y)) ? run + 1 : 0;
            best = Math.Max(best, run);
        }

        return best;
    }

    private static int ColumnRun(Bitmap shot, int x)
    {
        var best = 0;
        var run = 0;

        for (var y = 0; y < shot.Height; y++)
        {
            run = IsLight(shot.GetPixel(x, y)) ? run + 1 : 0;
            best = Math.Max(best, run);
        }

        return best;
    }

    private static void Check(Form form, params string[] names)
    {
        using (form)
        {
            form.TopMost = true;
            form.Show();
            form.BringToFront();
            form.Activate();

            // Let the layout finish. A form that has just been shown has not been through a layout pass yet, and
            // reading bounds before it says things like "the button sits 84 px to the left of its own container" -
            // which is a fault of the test, not of the window.
            for (var i = 0; i < 20; i++)
            {
                Application.DoEvents();
                Thread.Sleep(10);
            }

            var strip = Control(form, "pnlRoomActions");
            var stripOnScreen = OnScreen(strip);

            foreach (var name in names)
            {
                var button = (Button)Control(form, name);
                var onScreen = OnScreen(button);

                Assert.True(button.Visible, $"{name} is not visible at all");
                Assert.True(
                    stripOnScreen.Contains(onScreen),
                    $"{name} is at x={onScreen.Left}..{onScreen.Right}, outside its strip at {stripOnScreen.Left}..{stripOnScreen.Right}");

                Pointer.AssertReachable(button);
            }

            form.Hide();
        }
    }

    /// <summary>
    /// A control's outer rectangle on the screen. Its <c>Bounds</c> are in its <em>parent's</em> coordinates, so
    /// they are mapped by the parent - mapping them by the control itself counts the control's own offset twice,
    /// and a test that does that has measured a window that does not exist.
    /// </summary>
    private static Rectangle OnScreen(Control control)
        => Pointer.OnScreen(control);

    // ------------------------------------------------------------------ helpers

    /// <summary>The middle band of a row, inside the rounded one, where the words and the mark are.</summary>
    private static Rectangle RowMiddle(ListBox rooms, int index)
        => new(2, (index * rooms.ItemHeight) + 2, rooms.Width - 6, rooms.ItemHeight - 4);

    /// <summary>
    /// The longest unbroken stretch of this colour across any row of the area. A band is wide; a stray mixed
    /// pixel from anti-aliasing is one pixel wide.
    /// </summary>
    private static int LongestRun(Bitmap shot, Rectangle area, Color colour)
    {
        var best = 0;

        for (var y = area.Top; y < area.Bottom; y++)
        {
            var run = 0;

            for (var x = area.Left; x < area.Right; x++)
            {
                run = Close(shot.GetPixel(x, y), colour) ? run + 1 : 0;
                best = Math.Max(best, run);
            }
        }

        return best;
    }

    /// <summary>How many pixels of an area are at least this bright - which is how "a word is drawn here" is asked.</summary>
    private static int Lit(Bitmap shot, Rectangle area, int brightness)
    {
        var lit = 0;

        for (var y = area.Top; y < area.Bottom; y++)
        {
            for (var x = area.Left; x < area.Right; x++)
            {
                if (shot.GetPixel(x, y).G >= brightness)
                {
                    lit++;
                }
            }
        }

        return lit;
    }

    private static int Count(Bitmap shot, Rectangle area, Color colour)
    {
        var matching = 0;

        for (var y = area.Top; y < area.Bottom; y++)
        {
            for (var x = area.Left; x < area.Right; x++)
            {
                if (Close(shot.GetPixel(x, y), colour))
                {
                    matching++;
                }
            }
        }

        return matching;
    }

    /// <summary>
    /// Close enough to be the same colour. Anti-aliased text and rounded corners produce every mixture between
    /// the ink and the surface it sits on, so a test that demanded exact equality would only be testing the
    /// rasteriser - while still telling us whether the ink is there at all.
    /// </summary>
    private static bool Close(Color actual, Color wanted)
        => Math.Abs(actual.R - wanted.R) <= 24
            && Math.Abs(actual.G - wanted.G) <= 24
            && Math.Abs(actual.B - wanted.B) <= 24;

    private static void AssertSame(Color expected, Color actual, string what)
        => Assert.True(
            expected.ToArgb() == actual.ToArgb(),
            $"{what} is #{actual.ToArgb() & 0xFFFFFF:X6}, the mockup says #{expected.ToArgb() & 0xFFFFFF:X6}");

    private static Paint Ink(Control parent, string name)
    {
        var control = Control(parent, name);

        return new Paint(control.BackColor, control.ForeColor);
    }

    private static Control Control(Control parent, string name)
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

            var deeper = SomewhereIn(control, name);

            if (deeper is not null)
            {
                return deeper;
            }
        }

        throw new Xunit.Sdk.XunitException($"nothing named {name} in a window called {parent.Name}");
    }

    private static Control? SomewhereIn(Control parent, string name)
    {
        try
        {
            return Control(parent, name);
        }
        catch (Xunit.Sdk.XunitException)
        {
            return null;
        }
    }

    private readonly record struct Paint(Color Back, Color Fore);
}
