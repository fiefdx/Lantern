using System.Runtime.InteropServices;
using Lantern.Core;
using Lantern.Domain;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// Where the transcript is standing after something arrives in it.
/// </summary>
/// <remarks>
/// A chat window ends every entry with a line break, so once a message has been written the caret is standing
/// on the empty line below the last word. RichTextBox's own <c>ScrollToCaret</c> - which is what the window
/// used to end an append with - brings <em>the caret's line</em> into view, and that is one line further down
/// than the scroll bar is willing to go. The window was therefore parked somewhere no hand could leave it:
/// turn the wheel, or drag the thumb down, and the whole column of words snapped by a line, so the line you
/// had been reading was not where you left it. Reported as the auto scroll and the manual scroll disagreeing
/// about the y offset - which they did, by a line: twenty pixels at 96 dots to the inch, and a line grows with
/// the text, so it is worse the further the screen is from 96.
///
/// So the property held here is not "the transcript is scrolled to the bottom". It is that the bottom the
/// window goes to <em>is the bottom the scroll bar has</em>, so that nothing moves when a hand touches it.
/// Measured through <see cref="RichTextBox.GetPositionFromCharIndex(int)"/>, which says where a character
/// actually is in the box, rather than through the scroll position: the scroll bar's reported range and
/// RichEdit's internal scroll disagree by a pixel on their own account, and that pixel is not the fault.
/// </remarks>
public class TranscriptScrollTests
{
    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    private const int WM_VSCROLL = 0x0115;
    private const int SB_BOTTOM = 7;

    /// <summary>
    /// How far the view may disagree with a hand and still be called the same place. Two pixels, because
    /// RichEdit re-measures a line after an inline picture lands in it - which is what a file's card and a
    /// photo are - and a view scrolled during the append can therefore settle a pixel away from where the same
    /// scroll asked for a moment later. The fault this file exists for is a <em>line</em>: twenty pixels at 96
    /// dots to the inch, and bigger everywhere else. A tolerance that small would not hide it, and a tolerance
    /// of nothing at all would have the suite chasing a pixel of RichEdit's own rounding.
    /// </summary>
    private const int Rounding = 2;

    [Fact]
    public void ANewMessageLeavesTheViewWhereScrollingDownByHandLeavesIt()
    {
        WithARoomFullOfWords((service, _, chat) =>
        {
            var afterTheMessage = NewestLineFromTheBottom(chat);
            ScrollDownByHand(chat);

            Assert.True(
                Math.Abs(afterTheMessage - NewestLineFromTheBottom(chat)) <= Rounding,
                $"a message left the newest line {afterTheMessage}px from the bottom of the box and scrolling " +
                $"down by hand puts it {NewestLineFromTheBottom(chat)}px: the view is not standing where a hand " +
                "leaves it, so the first turn of the wheel after it jumps the words by that much");
        });
    }

    [Fact]
    public void ATallPictureLeavesTheViewWhereScrollingDownByHandLeavesIt()
    {
        WithARoomFullOfWords((service, _, chat) =>
        {
            service.SimulateIncoming(new PictureMessage("User 2", "Room 1", "sunset.png", Pixel(160, 200)));
            Pump();

            var afterThePicture = NewestLineFromTheBottom(chat);
            ScrollDownByHand(chat);

            Assert.True(
                Math.Abs(afterThePicture - NewestLineFromTheBottom(chat)) <= Rounding,
                $"a picture left the newest line {afterThePicture}px from the bottom and scrolling by hand puts " +
                $"it {NewestLineFromTheBottom(chat)}px");
        });
    }

    [Fact]
    public void AFileLeavesTheViewWhereScrollingDownByHandLeavesIt()
    {
        WithARoomFullOfWords((service, _, chat) =>
        {
            service.SimulateIncomingFile("notes.txt", 4096);
            Pump();

            var afterTheFile = NewestLineFromTheBottom(chat);
            ScrollDownByHand(chat);

            Assert.True(
                Math.Abs(afterTheFile - NewestLineFromTheBottom(chat)) <= Rounding,
                $"a file left the newest line {afterTheFile}px from the bottom and scrolling by hand puts it " +
                $"{NewestLineFromTheBottom(chat)}px");
        });
    }

    /// <summary>The other half, without which the three tests above could be satisfied by a window that never
    /// scrolls at all.</summary>
    [Fact]
    public void TheNewestWordsAreInTheViewWhenTheyArrive()
    {
        WithARoomFullOfWords((service, _, chat) =>
        {
            service.SimulateIncoming(new TextMessage("User 2", "Room 1", "the last thing said"));
            Pump();

            var atTheBottom = chat.GetCharIndexFromPosition(new Point(4, chat.ClientSize.Height - 4));

            Assert.True(
                atTheBottom >= chat.TextLength - 2,
                $"the bottom of the box is showing character {atTheBottom} of {chat.TextLength}: the newest " +
                "words are not in view");
        });
    }

    /// <summary>
    /// <c>ScrollToCaret</c> scrolls to wherever the <em>selection</em> is, not to where the content ends. With a
    /// paragraph highlighted part-way up a room, the next message arriving scrolled the window to the highlight.
    /// </summary>
    [Fact]
    public void WordsSomebodyHighlightedDoNotDecideWhereTheNextMessagePutsTheView()
    {
        WithARoomFullOfWords((service, _, chat) =>
        {
            service.SimulateIncoming(new TextMessage("User 2", "Room 1", "one more, from nobody in particular"));
            Pump();
            ScrollDownByHand(chat);

            var atTheBottom = NewestLineFromTheBottom(chat);
            var partWayUp = chat.Text.Length / 3;

            chat.Select(partWayUp, 40);
            Pump();

            service.SimulateIncoming(new TextMessage("User 2", "Room 1", "arrived while something was selected"));
            Pump();

            Assert.True(
                Math.Abs(NewestLineFromTheBottom(chat) - atTheBottom) <= Rounding,
                "a message arriving while text was highlighted left the view somewhere other than its bottom");
        });
    }

    /// <summary>Sends exactly what a thumb dragged to the bottom, or a wheel turned with the view already
    /// there, sends.</summary>
    private static void ScrollDownByHand(RichTextBox chat)
    {
        SendMessage(chat.Handle, WM_VSCROLL, (IntPtr)SB_BOTTOM, IntPtr.Zero);
        Pump();
    }

    /// <summary>How far the newest line of the transcript stands above the bottom edge of the box.</summary>
    private static int NewestLineFromTheBottom(RichTextBox chat)
    {
        var last = Math.Max(0, chat.TextLength - 1);
        return chat.ClientSize.Height - chat.GetPositionFromCharIndex(last).Y;
    }

    private static void Pump()
    {
        for (var i = 0; i < 6; i++)
        {
            Application.DoEvents();
            Thread.Sleep(20);
        }
    }

    private static byte[] Pixel(int w, int h)
    {
        using var bmp = new Bitmap(w, h);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.DeepSkyBlue);
        using var ms = new MemoryStream();
        bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
        return ms.ToArray();
    }

    /// <summary>
    /// A window on a room long enough that the transcript does not fit in the box - without which there is
    /// nothing to scroll, and every assertion here is true of an empty window for the wrong reason.
    /// </summary>
    private static void WithARoomFullOfWords(Action<FakeChatService, HostForm, RichTextBox> body)
    {
        var service = new FakeChatService("Test");
        using var form = new HostForm(service);

        ((ListBox)Painting.Require(form, "lstRooms")).SelectedIndex = 0;
        Pump();

        var chat = (RichTextBox)Painting.Require(form, "rtbChat");

        for (var i = 1; i <= 25; i++)
        {
            service.SimulateIncoming(new TextMessage("User 2", "Room 1",
                string.Concat(Enumerable.Repeat($"line {i} ", 12))));
        }

        Pump();

        Assert.True(
            chat.GetPositionFromCharIndex(0).Y < 0,
            "the fixture's transcript still shows its first line, so the box is not scrolled and there is " +
            "nothing here to measure");

        body(service, form, chat);
    }
}
