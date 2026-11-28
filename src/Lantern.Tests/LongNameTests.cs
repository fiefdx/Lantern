using System.Drawing;
using System.Globalization;
using Xunit;
using Lantern.Domain;
using Lantern.UI;

namespace Lantern.Tests;

/// <summary>
/// A name longer than the room it is written into. A card 240 dots wide has about 140 dots for words, which is
/// roughly twenty-five characters at the size the card uses; a photograph's caption is one line as well. Past that
/// the name is not information any more, so the window keeps the front of it and says the rest is missing.
/// </summary>
public static class LongNameTests
{
    private const string LongName = "quarterly-report-draft-final-v3.xlsx";

    [Fact]
    public static void ANameOverTwentyFiveCharactersKeepsTwentyFiveAndThreeDots()
    {
        var cut = TranscriptStyle.ShortenName(LongName);

        Assert.True(
            cut == LongName[..25] + "...",
            $"\"{LongName}\" came back as \"{cut}\"; the first twenty-five characters and three dots were asked for");
    }

    [Fact]
    public static void ANameOfTwentyFiveCharactersOrFewerIsLeftAlone()
    {
        Assert.True(TranscriptStyle.ShortenName("sunset.png") == "sunset.png", "a short name was touched");

        var exactly = new string('n', 25);

        Assert.True(
            TranscriptStyle.ShortenName(exactly) == exactly,
            "a name of exactly twenty-five characters grew dots it did not need");
    }

    [Fact]
    public static void AFaceCountsAsOneCharacterWhenANameIsCut()
    {
        // Twenty-nine of these, which is twenty-nine Unicode code points in sixty-two UTF-16 units (U+1F600 is a
        // surrogate pair). Cutting at a count of UTF-16 units would take sixteen and a half of them and leave half a
        // face behind, and the transcript has already learned that lesson once (see StyledRun and StringInfo).
        var faces = string.Concat(Enumerable.Repeat("😀", 29));

        var cut = TranscriptStyle.ShortenName(faces);
        var kept = cut[..^3];

        Assert.True(
            kept == string.Concat(Enumerable.Repeat("😀", 25)) && cut.EndsWith("...", StringComparison.Ordinal),
            $"{new StringInfo(kept).LengthInTextElements} faces survived the cut of a name made of faces");
    }

    [Fact]
    public static void APhotographIsCaptionedWithTheShortName()
    {
        var caption = TranscriptStyle.FileName(
            new PictureMessage("Amira", "Room 1", LongName, [1, 2, 3]));

        Assert.True(
            caption == LongName[..25] + "...",
            $"a photograph named \"{LongName}\" was captioned \"{caption}\"");
    }

    /// <summary>
    /// The card and the caption are the same rule applied twice, and a card that shortened a name its own way - the
    /// ellipsis its text layout already knows how to draw - would be a second measure of "how much of a name fits",
    /// which is how a name comes to be cut in three places at three different lengths.
    /// </summary>
    [Fact]
    public static void TheCardForALongNameIsTheCardForItsShortName()
    {
        Sta.Run(() =>
        {
            using var nameFace = new Font("Segoe UI", 9.75f);
            using var noteFace = new Font("Segoe UI", 8.25f);

            using var longCard = FileCard.Render(LongName, "12 KB · Excel workbook", nameFace, noteFace);
            using var shortCard = FileCard.Render(TranscriptStyle.ShortenName(LongName), "12 KB · Excel workbook", nameFace, noteFace);

            var different = 0;

            for (var y = 0; y < longCard.Height; y++)
            {
                for (var x = 0; x < longCard.Width; x++)
                {
                    if (longCard.GetPixel(x, y) != shortCard.GetPixel(x, y))
                    {
                        different++;
                    }
                }
            }

            Assert.True(
                different == 0,
                $"the card drawn from a {LongName.Length}-character name differs from the card drawn from its shortened form in {different} pixels: the card is cutting the name by its own rule");
        });
    }
}
