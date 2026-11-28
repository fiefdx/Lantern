using System.Globalization;
using System.Drawing;
using Lantern.Core;
using Lantern.Domain;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// The conversation is typeset, not concatenated (v1.8).
/// </summary>
/// <remarks>
/// <c>docs/ui-design/Chat window — redesign@1x.png</c> draws the biggest surface in the window as something
/// readable rather than as a log: a day named once where the day changes, an entry that opens with who said it and
/// then the clock, and the words of it standing under the name rather than against the edge. Notices - "breeze
/// opened the room · 16:52" - sit in the middle of the card, because they are not somebody talking.
/// <para>
/// The old transcript wrote <c>[2026-03-07 14:05] Amira</c> over the body, flush left, every line. The date on every
/// line was a decision, and a documented one: a chat stays open across an afternoon and "21:04" cannot say whether
/// that was today. The mockup answers the same question better - it says the day once, in the middle, where the day
/// changes - so the date moves rather than disappears, and that is asserted below.
/// </para>
/// </remarks>
public sealed class TranscriptTypesettingTests
{
    [Fact]
    public void AnEntryOpensWithWhoSaidItAndTheClockIsQuieter()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);
            var chat = Chat(form);

            form.Show();
            Pump();

            EnterRoom(form);
            Receive(service, new TextMessage("Amira", "Room 1", "Connected."));

            var body = BodyIndex(chat, "Connected.");
            var headline = LineAbove(chat, body);

            // The sender's mark stands before the name as a picture, which the control hands back as a space.
            Assert.True(
                TranscriptPictures.Opens(headline).StartsWith("Amira", StringComparison.Ordinal),
                $"the entry opens with \"{headline}\" rather than with who said it");

            var clock = headline.IndexOf(':');

            Assert.True(
                clock > "Amira".Length,
                $"the clock does not follow the name in \"{headline}\"");

            // The day belongs to the divider, not to every line.
            Assert.False(
                headline.Contains(DateTime.Now.Year.ToString(CultureInfo.CurrentCulture), StringComparison.Ordinal),
                $"the date is repeated on every entry: \"{headline}\"");

            var at = HeadlineIndex(chat, body);

            Assert.Equal(TranscriptStyle.NameColor, ColourAt(chat, at));
            Assert.Equal(TranscriptStyle.HeadlineColor, ColourAt(chat, at + clock));

            // The name is bold because the window decided so, and nothing else about the scaffolding is formatted:
            // a nickname that came out italic would look like the person shouting their own name.
            Assert.True(BoldAt(chat, at), "the sender's name is not set apart from the clock beside it");
            Assert.False(BoldAt(chat, at + clock), "the clock took the name's face");
        });
    }

    [Fact]
    public void TheDayIsNamedOnceAndAgainWhenTheDayChanges()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);
            var chat = Chat(form);

            EnterRoom(form);

            var firstDay = new DateTime(2026, 3, 7, 9, 0, 0);

            Receive(service, new TextMessage("Amira", "Room 1", "one", firstDay));
            Receive(service, new TextMessage("Amira", "Room 1", "two", firstDay.AddHours(3)));
            Receive(service, new TextMessage("Amira", "Room 1", "three", firstDay.AddDays(1)));

            var lines = chat.Text.Split('\n');

            Assert.True(
                lines.Count(line => line.Trim() == TranscriptStyle.Day(firstDay)) == 1,
                $"the day {TranscriptStyle.Day(firstDay)} should be named exactly once, not {lines.Count(line => line.Trim() == TranscriptStyle.Day(firstDay))} times");

            Assert.True(
                lines.Count(line => line.Trim() == TranscriptStyle.Day(firstDay.AddDays(1))) == 1,
                $"the day {TranscriptStyle.Day(firstDay.AddDays(1))} should be named once when it begins, not {lines.Count(line => line.Trim() == TranscriptStyle.Day(firstDay.AddDays(1)))} times");

            // And the clock still says what time it was, on the entry rather than in the divider.
            Assert.True(
                chat.Text.Contains("09:00", StringComparison.Ordinal) && chat.Text.Contains("12:00", StringComparison.Ordinal),
                $"the clock belongs on the entry as well as the day in the middle: [{chat.Text.Replace('\r', '|').Replace('\n', '|')}]");
        });
    }

    /// <summary>
    /// A notice is not somebody talking, so it does not stand where people's words stand.
    /// </summary>
    /// <remarks>
    /// The mockup puts "breeze opened the room · 16:52" in the middle of the card, in a chip. A rich text box cannot
    /// draw a chip behind a line, so this asks for the position rather than the shape: the words are centred, and a
    /// later increment that can paint a band behind them will not have to move them.
    /// </remarks>
    [Fact]
    public void ANoticeStandsInTheMiddleOfTheCard()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);
            var chat = Chat(form);

            form.Show();
            Pump();

            EnterRoom(form);

            Receive(service, SystemMessage.Join("Room 1", "breeze"));

            var atNotice = BodyIndex(chat, SystemMessage.JoinSuffix);
            var noticeAt = chat.GetPositionFromCharIndex(atNotice);

            Receive(service, new TextMessage("Amira", "Room 1", "Room is open."));

            var bodyAt = chat.GetPositionFromCharIndex(BodyIndex(chat, "Room is open."));

            Assert.True(
                noticeAt.X > bodyAt.X + 40,
                $"a notice begins at x={noticeAt.X} and a message body at x={bodyAt.X}: the notice is not in the middle of the card");

            Assert.True(
                noticeAt.X < chat.ClientSize.Width / 2,
                $"a notice begins at x={noticeAt.X} of {chat.ClientSize.Width}: it has gone past the middle rather than being centred on it");
        });
    }

    /// <summary>
    /// The centred lines - a day, a notice - keep their centring to themselves.
    /// </summary>
    /// <remarks>
    /// A rich text box takes a paragraph's alignment from what was set when its line break was written, so a line
    /// standing in the middle of the card hands its centring to the entry below it unless every entry asks for the
    /// edge by name. A conversation that drifts towards the middle of the card as it is read is one that lost the
    /// plot - which is what the window did the first time the day divider was written centred.
    /// </remarks>
    [Fact]
    public void ACentredLineDoesNotLeaveTheEntryUnderItCentred()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);
            var chat = Chat(form);

            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(40, 40);
            form.Show();

            EnterRoom(form);

            var monday = new DateTime(2026, 3, 2, 9, 0, 0);

            Receive(service, new TextMessage("Amira", "Room 1", "plain from the start", monday));
            Receive(service, new SystemMessage("Room 1", "breeze join this chat", monday.AddMinutes(1)));
            Receive(service, new TextMessage("Amira", "Room 1", "under a notice", monday.AddMinutes(2)));
            Receive(service, new TextMessage("Amira", "Room 1", "under a new day", monday.AddDays(1)));

            var drifted = new List<string>();

            foreach (var body in new[] { "plain from the start", "under a notice", "under a new day" })
            {
                var x = chat.GetPositionFromCharIndex(BodyIndex(chat, body)).X;

                // The gutter is where an entry's words are meant to hang; anything much further in has been
                // carried towards the middle by the line above it.
                if (x > TranscriptStyle.BodyGutter + 8)
                {
                    drifted.Add($"{body} at x={x}");
                }
            }

            Assert.True(drifted.Count == 0, $"these bodies drifted off the left edge: {string.Join(", ", drifted)}");
        });
    }

    [Fact]
    public void TheBodyStandsUnderTheNameAndNotAgainstTheEdge()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);
            var chat = Chat(form);

            form.Show();
            Pump();

            EnterRoom(form);

            // Long enough that it has to wrap in this window, because hanging indent is only visible on a second
            // line: one line of words could be flush with anything.
            var words = string.Join(" ", Enumerable.Range(1, 40).Select(i => $"word{i}"));

            Receive(service, new TextMessage("Amira", "Room 1", words));

            var body = BodyIndex(chat, words);
            var name = HeadlineIndex(chat, body);

            // HeadlineIndex already steps over the sender's mark (a picture the control hands back as a space) and
            // lands on the first letter of the name, which is the edge this claim is about.
            var nameAt = chat.GetPositionFromCharIndex(name);
            var bodyAt = chat.GetPositionFromCharIndex(body);

            // The body begins under the name, not a step further in. (It used to be asked for a step of 16-48
            // pixels, on the reading that the mock indents the body past the name; the window is asked to line the
            // two up instead, which is what the words of a conversation want.)
            Assert.True(
                Math.Abs(bodyAt.X - nameAt.X) <= 3,
                $"the body begins {bodyAt.X - nameAt.X} px right of the name's first letter; they are meant to begin together");

            // The first character of the second visual line. A wrapped line starts where the x goes backwards.
            var second = -1;
            var before = bodyAt;

            for (var at = body + 1; at < body + words.Length; at++)
            {
                var here = chat.GetPositionFromCharIndex(at);

                if (here.Y > before.Y && here.X < before.X)
                {
                    second = at;
                    break;
                }

                before = here;
            }

            Assert.True(second >= 0, "the words did not wrap, so the hanging indent cannot be seen");

            var wrapped = chat.GetPositionFromCharIndex(second);

            Assert.True(
                Math.Abs(wrapped.X - bodyAt.X) <= 3,
                $"the wrapped line begins at x={wrapped.X} while the first begins at x={bodyAt.X}: the second line does not hang where the first does");
        });
    }

    // ---------------------------------------------------------------- the transcript, read from outside

    private static RichTextBox Chat(Form form) => (RichTextBox)Find(form, "rtbChat")!;

    private static void EnterRoom(Form form) => ((ListBox)Find(form, "lstRooms")!).SelectedIndex = 0;

    private static void Receive(FakeChatService service, Message message) => service.SimulateIncoming(message);

    private static int BodyIndex(RichTextBox chat, string body)
    {
        var at = chat.Text.LastIndexOf(body, StringComparison.Ordinal);

        Assert.True(at >= 0, $"the transcript never showed \"{body}\"");

        return at;
    }

    /// <summary>Where the line above a body begins - the entry's scaffolding.</summary>
    private static int HeadlineIndex(RichTextBox chat, int bodyIndex)
    {
        var at = bodyIndex;

        // Over the break between the scaffolding and the words first, then back along the scaffolding's own line.
        while (at > 0 && (chat.Text[at - 1] == '\r' || chat.Text[at - 1] == '\n'))
        {
            at--;
        }

        while (at > 0 && chat.Text[at - 1] != '\n' && chat.Text[at - 1] != '\r')
        {
            at--;
        }

        // The sender's mark stands at the start of the line as a picture, which the control hands back as a space,
        // and the claims this index serves are about the words of the headline - who said it, and when.
        while (at < chat.TextLength && (chat.Text[at] == ' ' || chat.Text[at] == '\uFFFC'))
        {
            at++;
        }

        Assert.True(at < bodyIndex, $"there is no line above offset {bodyIndex} in the transcript");

        return at;
    }

    private static string LineAbove(RichTextBox chat, int bodyIndex)
    {
        var at = HeadlineIndex(chat, bodyIndex);
        var end = bodyIndex;

        while (end > at && chat.Text[end - 1] != '\n' && chat.Text[end - 1] != '\r')
        {
            end--;
        }

        var line = chat.Text[at..end];

        Assert.True(line.Length > 0, $"there is no line above offset {bodyIndex} in the transcript");

        return line.TrimEnd('\r', '\n');
    }

    private static Color ColourAt(RichTextBox chat, int index)
    {
        chat.Select(index, 1);

        return chat.SelectionColor;
    }

    private static bool BoldAt(RichTextBox chat, int index)
    {
        chat.Select(index, 1);

        return (chat.SelectionFont?.Style ?? FontStyle.Regular).HasFlag(FontStyle.Bold);
    }

    private static Control Find(Control parent, string name)
    {
        foreach (Control child in parent.Controls)
        {
            if (child.Name == name)
            {
                return child;
            }

            var deeper = Find(child, name);

            if (deeper != child)
            {
                return deeper;
            }
        }

        return parent;
    }

    private static void Pump()
    {
        for (var i = 0; i < 12; i++)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }
    }
}
