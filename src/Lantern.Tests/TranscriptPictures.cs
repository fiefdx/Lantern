using System.Text.RegularExpressions;
using Lantern.UI;

namespace Lantern.Tests;

/// <summary>
/// What counts as a picture in the transcript, now that every entry opens with the sender's mark.
/// </summary>
/// <remarks>
/// <para>
/// A mark is a picture like a face, a thumbnail or a card is - it is written into the rich text box as a
/// <c>\pict</c> group and nothing else can put a round shape inside one. It is not, however, something the entry
/// <i>brought</i>: a claim about "the three faces in this message" or "the thumbnail this photograph arrived with"
/// means the pictures of the message, and it has to say so rather than quietly count one more than it meant.
/// </para>
/// <para>
/// A mark is known by the box it asks to be drawn in - <see cref="PersonMark.Size"/> dots, said in twips - which
/// is why <see cref="SenderMarkTests"/> insists the mark is asked for in that box whatever its pixels are: without
/// it, this distinction would rest on a size that changes with the screen.
/// </para>
/// <para>
/// <see cref="Opens"/> answers the other half of the same change: a picture is a place in the text rather than a
/// character, and the control hands back a space for it. A line that opens with a mark therefore reads as two
/// spaces and then the name, and a claim that "the line opens with who said it" has to set the mark aside first.
/// </para>
/// </remarks>
internal static class TranscriptPictures
{
    /// <summary>Every picture in the transcript, marks included.</summary>
    public static int All(RichTextBox chat)
        => Regex.Matches(chat.Rtf ?? string.Empty, @"\\pict").Count;

    /// <summary>The sender's marks - one per entry that has a sender.</summary>
    /// <remarks>
    /// A mark is known by the box it asks to be drawn in: 22 dots, said in twips, and the control writes the two
    /// goals back out side by side. Nothing else the transcript holds is asked for in that box - a face is as tall
    /// as the letters on its line and a card is 240 by 46 - so the box, not the bytes, is what tells them apart.
    /// </remarks>
    public static int Marks(RichTextBox chat)
        => Regex.Matches(chat.Rtf ?? string.Empty, "pichgoal" + Box + "[^0-9]").Count;

    /// <summary>The pictures the entries brought with them: faces, thumbnails, cards.</summary>
    public static int Content(RichTextBox chat)
        => All(chat) - Marks(chat);

    /// <summary>Is this decoded picture the sender's mark?</summary>
    public static bool IsMark(Image image)
        => image.Width == PersonMark.Size && image.Height == PersonMark.Size;

    /// <summary>A line of the transcript with the mark set aside, so a claim can be made about its words.</summary>
    public static string Opens(string line)
        => line.TrimStart(' ', '\uFFFC', '\u200B');

    /// <summary>Every line of a transcript, opened the same way.</summary>
    public static string[] Opened(string[] lines)
        => [.. lines.Select(Opens)];

    /// <remarks>
    /// The control words are matched without their backslashes: "picwgoal" appears nowhere else in a
    /// transcript, and leaving them out keeps this file free of a fight over how many of them a verbatim
    /// string needs.
    /// </remarks>

    private const int Box = PersonMark.Size * 15;
}
