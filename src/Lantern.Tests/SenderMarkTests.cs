using System.Text.RegularExpressions;
using Lantern.Core;
using Lantern.Domain;
using Lantern.UI;
using Xunit;

namespace Lantern.Tests;

/// <summary>
/// The mock gives every entry in the conversation a mark of its own before the sender's name: a filled disc in one
/// of the window's three blues, with the sender's initial in it. It is the same mark the people column already
/// draws, and the body of the entry already hangs in a gutter wide enough to hold it.
/// </summary>
public sealed class SenderMarkTests
{
    /// <summary>
    /// An entry that is only words brings a mark with it.
    /// </summary>
    [Fact]
    public void EveryEntryOpensWithAMark()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);

            form.Show();
            Rooms(form).SelectedIndex = 0;

            var chat = Rt(form);
            var before = Pictures(chat);

            service.SimulateIncoming(new TextMessage("User 2", "Room 1", "results are in"));
            service.SimulateIncoming(new TextMessage("User 3", "Room 1", "on the shared drive"));

            var after = Pictures(chat);

            Assert.True(
                after == before + 2,
                $"two entries arrived and the transcript went from {before} to {after} pictures: each one should open with the sender's mark");

            form.Dispose();
        });
    }

    /// <summary>
    /// The mark comes before the name, on the name's own line.
    /// </summary>
    [Fact]
    public void TheMarkOpensTheLineTheNameIsOn()
    {
        Sta.Run(() =>
        {
            var service = new FakeChatService("Haitao");
            using var form = new HostForm(service);

            form.Show();
            Rooms(form).SelectedIndex = 0;

            service.SimulateIncoming(new TextMessage("User 2", "Room 1", "results are in"));

            var chat = Rt(form);
            var headline = chat.GetLineFromCharIndex(chat.Text.LastIndexOf("User 2", StringComparison.Ordinal));
            var start = chat.GetFirstCharIndexFromLine(headline);
            var name = chat.Text.LastIndexOf("User 2", StringComparison.Ordinal);

            // One picture and one space stand between the start of the line and the name.
            Assert.True(
                name - start == 2,
                $"the line starts at {start} and the name at {name}: the mark should be the first thing on the line, with a space after it");

            form.Dispose();
        });
    }

    /// <summary>
    /// The mark is the sender's, drawn as the people column draws it.
    /// </summary>
    [Theory]
    [InlineData("Amara")]
    [InlineData("Bao")]
    [InlineData("Haitao")]
    [InlineData("User 2")]
    public void TheMarkIsTheSendersOwnColour(string nickname)
    {
        using var mark = PersonMark.Render(nickname);

        var centre = mark.GetPixel(PersonMark.Size / 2, 2);
        var expected = PersonMark.Of(nickname);

        Assert.True(
            Painting.Distance(centre, expected) <= 24,
            $"{nickname}'s mark is filled {Painting.Html(centre)} and the people column paints that person {Painting.Html(expected)}");

        // And the disc is round: the corner of its box is the empty air a picture is cut out of, not ink.
        var corner = mark.GetPixel(0, 0);

        Assert.True(
            corner.A < 40,
            $"the corner of the mark is {Painting.Html(corner)} with {corner.A} parts of opacity - a disc should have air at its corners");
    }

    /// <summary>
    /// Two people are not the same mark, and the initial is inside it.
    /// </summary>
    [Fact]
    public void TheMarkSaysWhoItIs()
    {
        using var amara = PersonMark.Render("Amara");
        using var bao = PersonMark.Render("Bao");

        Assert.True(
            Painting.Distance(amara.GetPixel(2, 11), bao.GetPixel(2, 11)) > 30,
            "two people landed on the same mark: the disc is meant to be one of the window's three blues, chosen by name");

        // The initial: light ink in the middle of a dark disc.
        var light = 0;

        for (var x = PersonMark.Size / 2 - 5; x < PersonMark.Size / 2 + 5; x++)
        {
            for (var y = 4; y < PersonMark.Size - 4; y++)
            {
                if (Painting.Distance(amara.GetPixel(x, y), Palette.OnDark) <= 24)
                {
                    light++;
                }
            }
        }

        Assert.True(
            light > 8,
            $"{light} pixels of the initial inside the mark: the letter should be readable at this size");
    }

    /// <summary>
    /// The mark is drawn at the dots of the screen it is going onto, and asked for in the box the design says.
    /// </summary>
    [Theory]
    [InlineData(1.0)]
    [InlineData(1.5)]
    public void TheMarkArrivesAtTheSizeTheControlWillDrawIt(double scale)
    {
        var rtf = PersonMark.InlineFor("Amara", scale);

        Assert.True(rtf is not null, $"no RTF was written for the mark at {scale:0.##} dots to the inch");

        var across = int.Parse(Regex.Match(rtf!, @"\\picwgoal(\d+)").Groups[1].Value);
        var down = int.Parse(Regex.Match(rtf!, @"\\pichgoal(\d+)").Groups[1].Value);

        Assert.True(
            across == PersonMark.Size * 15 && down == PersonMark.Size * 15,
            $"the mark is asked for in a box of {across / 15} by {down / 15} dots; the design says {PersonMark.Size} and the control resamples anything else");
    }

    private static int Pictures(RichTextBox chat)
        => Regex.Matches(chat.Rtf ?? string.Empty, @"\\pict").Count;

    private static RichTextBox Rt(Control form) => (RichTextBox)form.Controls.Find("rtbChat", true)[0];

    private static ListBox Rooms(Control form) => (ListBox)form.Controls.Find("lstRooms", true)[0];
}
