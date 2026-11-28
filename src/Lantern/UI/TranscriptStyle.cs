using System.Globalization;
using Lantern.Domain;

namespace Lantern.UI;

/// <summary>
/// How one message is written in the transcript (F13): a <b>headline</b> that says when it was sent and who
/// sent it, then the message itself on the line below, in a different colour.
/// <para>
/// Both windows draw the transcript, the transcript is rebuilt from a room's history whenever somebody
/// switches rooms, and the file-transfer lines and notices are drawn by the same code as the lines people
/// type. So the shape of an entry lives in one place where all of them can be drawn from it and where a test
/// can ask what an entry looks like without a window, a caret or a colour picker - which is what this class
/// is for. <see cref="Lantern.UI.ChatForm"/> does the painting; this decides it.
/// </para>
/// <para>
/// The headline is on its own line because a group chat is read as a log: with the sender, the time and the
/// text on one line, a room full of people turns into a wall where nothing lines up and the eye cannot find
/// who said what. Two colours for the two parts so the scaffolding is visibly not the message - the parts
/// that are always there (when, who) recede, and what a person actually typed is what stands out.
/// </para>
/// </summary>
public static class TranscriptStyle
{
    /// <summary>
    /// The clock, without the date.
    /// </summary>
    /// <remarks>
    /// A group chat stays open across an afternoon, and a transcript that says only "21:04" cannot tell you whether
    /// that was today. The old answer was to print the whole date on every entry, which made the scaffolding louder
    /// than the conversation and buried the thing being asked. The mockup answers the same question once, where the
    /// day changes - see <see cref="Day"/> - so the date is still in the transcript and is no longer repeated forty
    /// times.
    /// </remarks>
    public const string ClockFormat = "HH:mm";

    /// <summary>The day as it is named in the transcript: "Saturday, 7 March".</summary>
    public const string DayFormat = "dddd, d MMMM";

    /// <summary>The words a day is named by, written once where the day changes.</summary>
    public static string Day(DateTime sentAt)
        => sentAt.ToString(DayFormat, Ui.Culture);

    /// <summary>
    /// Who said it. A notice has no sender, and that is why a notice is not written with a headline at all: the
    /// words and the time of a notice go on one centred line, because a notice is not somebody talking.
    /// </summary>
    public static string HeadlineName(Message message)
    {
        ArgumentNullException.ThrowIfNull(message);

        return message.SenderNickname;
    }

    /// <summary>When it was said, as the clock sees it.</summary>
    public static string HeadlineClock(Message message)
    {
        ArgumentNullException.ThrowIfNull(message);

        return message.SentAt.ToString(ClockFormat, Ui.Culture);
    }

    /// <summary>Who and when, in the order the mockup draws them: the name, then the clock.</summary>
    public static string Headline(Message message)
    {
        ArgumentNullException.ThrowIfNull(message);

        var name = HeadlineName(message);
        var clock = HeadlineClock(message);

        return name.Length == 0 ? clock : $"{name} {clock}";
    }

    /// <summary>
    /// What the message says, on the line below its headline. Multi-line text stays multi-line: it is the
    /// person's own line breaks, and a transcript is not the place to flatten them.
    /// </summary>
    public static string Content(Message message)
    {
        ArgumentNullException.ThrowIfNull(message);

        return message.Preview;
    }

    /// <summary>
    /// What a shared file is and how big it is, said under its name inside the card.
    /// </summary>
    /// <remarks>
    /// A shared file has no name in the transcript text: the card carries it, and a card is one character to a
    /// text control. That is the price of the mock row, and it is paid where the card is drawn.
    /// </remarks>
    /// </summary>
    /// <remarks>
    /// The mockup's attachment caption is <c>whiteboard.jpg · picture</c>: the name, a middle dot, and what the
    /// thing is. The old entry read <c>[file] deck.pdf (4,096 bytes)</c> - a log marker and a byte count, which is
    /// what the window looked like before it had a style to write in. The word for what it is is the extension,
    /// upper case, because it is the same word written on the page beside it and one rule for both is the only way
    /// they cannot disagree.
    /// </remarks>
    public static string FileNote(FileMessage file)
    {
        ArgumentNullException.ThrowIfNull(file);

        return $"{SizeInWords(file.SizeBytes)} · {KindWord(file.FileName)}";
    }

    /// <summary>A photograph's name, which is the part of the entry a person reads.</summary>
    public static string FileName(PictureMessage picture)
    {
        ArgumentNullException.ThrowIfNull(picture);

        return ShortenName(picture.FileName);
    }

    /// <summary>How much of a name the window has room to write.</summary>
    public const int NameCharacters = 25;

    /// <summary>
    /// A name with its front kept and the rest announced by three dots.
    /// </summary>
    /// <remarks>
    /// A card 240 dots wide leaves about 140 dots for words, which is roughly twenty-five characters at the size the
    /// card writes them at; a photograph's caption is one line of the same order. Past that a name stops being
    /// information - the front of it says what the file is, the tail says which draft.
    ///
    /// Counted in text elements, not UTF-16 units, for the same reason the rest of the transcript counts that way:
    /// a face is two units and half a face is not a thing. One rule, applied where a name is written (the caption and
    /// the card), rather than a measure in each place, which is how one name comes to be cut three different ways.
    /// </remarks>
    public static string ShortenName(string name, int keep = NameCharacters)
    {
        if (string.IsNullOrEmpty(name))
        {
            return name;
        }

        if (new StringInfo(name).LengthInTextElements <= keep)
        {
            return name;
        }

        var elements = StringInfo.GetTextElementEnumerator(name);
        var cut = name.Length;

        for (var seen = 0; elements.MoveNext();)
        {
            seen++;

            if (seen == keep)
            {
                cut = elements.ElementIndex + elements.GetTextElement().Length;
                break;
            }
        }

        return name[..cut] + "...";
    }

    /// <summary>
    /// What a shared photograph is and how big it is. The mockup calls it <c>picture</c>, so this calls it
    /// <c>picture</c> rather than <c>PNG</c>: a person naming a photo says what it is, not what container it is in.
    /// </summary>
    public static string PictureNote(PictureMessage picture)
    {
        ArgumentNullException.ThrowIfNull(picture);

        return $" · picture · {SizeInWords(picture.SizeBytes)}";
    }

    /// <summary>
    /// What a file is, in words. The mock's row reads <c>48 KB · Excel workbook</c>, and a person who shares a
    /// spreadsheet says "spreadsheet", not "xlsx".
    /// </summary>
    /// <remarks>
    /// The names in the list are the ones the people on this project use out loud. Anything not in it keeps its
    /// own extension rather than being called "file" - a <c>deck.psd</c> is a "PSD file" - because a word nobody
    /// chose is still truer than a word nobody recognises.
    /// </remarks>
    public static string KindWord(string fileName)
    {
        var extension = Path.GetExtension(fileName ?? string.Empty).TrimStart('.').ToLowerInvariant();

        return extension switch
        {
            "pdf" => "PDF",
            "doc" or "docx" => "Word document",
            "xls" or "xlsx" => "Excel workbook",
            "csv" => "spreadsheet",
            "ppt" or "pptx" => "PowerPoint presentation",
            "txt" or "log" or "md" => "text file",
            "zip" or "rar" or "7z" or "tar" or "gz" => "archive",
            "png" or "jpg" or "jpeg" or "gif" or "bmp" or "webp" or "heic" => "picture",
            "mp3" or "wav" or "m4a" or "flac" => "audio",
            "mp4" or "mov" or "avi" or "mkv" or "webm" => "video",
            _ when extension.Length > 0 && extension.Length <= 5 && extension.All(char.IsLetterOrDigit)
                => $"{extension.ToUpperInvariant()} file",
            _ => "file",
        };
    }

    /// <summary>
    /// A size the way a person says it. Bytes are counted only when there are few enough to count.
    /// </summary>
    public static string SizeInWords(long bytes)
    {
        if (bytes < 1024)
        {
            return $"{bytes} bytes";
        }

        if (bytes < 1024 * 1024)
        {
            return $"{bytes / 1024.0:0.#} KB";
        }

        if (bytes < 1024L * 1024 * 1024)
        {
            return $"{bytes / (1024.0 * 1024.0):0.0} MB";
        }

        return $"{bytes / (1024.0 * 1024.0 * 1024.0):0.0} GB";
    }

    // -------------------------------------------------------------- colours
    //
    // Every colour here is chosen against the surface below, and the surface is decided here too. That is not
    // fastidiousness: a read-only RichTextBox paints itself with SystemColors.Control - the window's grey - so
    // "leave it to the system" produced a grey chat area in a window whose room list and message box were white,
    // and a colour that follows the theme is only safe next to a background that follows the same theme. Pin one
    // and you have to pin the other. TranscriptLayoutTests measures the pair rather than trusting the intent.

    /// <summary>
    /// The surface every entry is written on: a white card, on a Paper window. A read-only text area does
    /// <b>not</b> default to this - it defaults to the window's grey - and the new style makes the conversation a
    /// card sitting on the window rather than a hole cut in it, so the card is pinned here and asserted there.
    /// </summary>
    public static Color BackgroundColor { get; } = Palette.Card;

    /// <summary>
    /// Who and when: Graphite, the sheet's "body and secondary text". Deliberately not the colour of the message -
    /// the scaffolding of a transcript (when, who) should recede so the eye can find what was said.
    /// </summary>
    public static Color HeadlineColor { get; } = Palette.Body;

    /// <summary>
    /// The sender's name: the same Midnight as the words themselves, set apart from the clock beside it by being
    /// bold rather than by being another colour. Two inks where there should be one is how a transcript starts to
    /// look like a config file.
    /// </summary>
    public static Color NameColor { get; } = Palette.Heading;

    /// <summary>
    /// How far the words of an entry stand in from the edge, so that they hang under the name above them instead of
    /// against the margin. Pixels, because that is what a rich text box asks for: far enough to clear a short name,
    /// not so far that a narrow window loses a quarter of every line.
    /// </summary>
    /// <remarks>
    /// The gutter holds three things now: the sender's mark (22 dots), the space the name stands on (4), and the
    /// step the words take past the name (22). It was 26 before the mark arrived - and when the mark was added
    /// without asking for it again, the words ended up exactly under the name rather than a step past it, which is
    /// the one thing a hanging indent is for. <c>Chat window — redesign@1x.png</c> keeps that step: its names sit at
    /// 52 and the words under them at 68.
    /// </remarks>
    /// <remarks>
    /// It was made wider than this once - the mock steps the body a further line-length past the name - and that
    /// reading was wrong for the window: a body standing that far in from its own name reads as a quotation rather
    /// than as what that person said. The gutter is the mark and the space after it, so the name and its words
    /// begin on one line down the page.
    /// </remarks>
    public const int BodyGutter = PersonMark.Size + 4;

    /// <summary> Not black, because the new style has no black in it - the darkest ink it owns is
    /// the Midnight of headings and dark surfaces, and a message on a white card is the most important text in the
    /// window. 17.4:1 on the card, which is more readable than the black it replaces.
    /// </summary>
    public static Color ContentColor { get; } = Palette.Heading;

    /// <summary>
    /// A join or leave notice is not a person talking. Its time is Harbor and its words Graphite: quieter than a
    /// message at a glance, and still a different colour from each other, because the shape of an entry does not
    /// change from message to message - one rule, read without thinking.
    /// </summary>
    public static Color NoticeHeadlineColor { get; } = Palette.Harbor;

    /// <summary>The notice's own words, in the ink of everything that is scaffolding.</summary>
    public static Color NoticeContentColor { get; } = Palette.Body;

    /// <summary>
    /// The ink for what an entry is rather than what it says: a file's kind and size, the way the clock beside a
    /// name is quieter than the name.
    /// </summary>
    public static Color NoteColor { get; } = Palette.Quiet;

    /// <summary>The colour this message's headline is painted in.</summary>
    public static Color HeadlineColorFor(Message message)
    {
        ArgumentNullException.ThrowIfNull(message);

        return message.Kind == MessageKind.JOIN_LEAVE_NOTICE ? NoticeHeadlineColor : HeadlineColor;
    }

    /// <summary>The colour this message's content is painted in.</summary>
    public static Color ContentColorFor(Message message)
    {
        ArgumentNullException.ThrowIfNull(message);

        return message.Kind == MessageKind.JOIN_LEAVE_NOTICE ? NoticeContentColor : ContentColor;
    }

    // -------------------------------------------------------------- runs
    //
    // A run off the wire says bold, italic, underline, one of three sizes, maybe a colour. That is a description of
    // ink rather than ink: somebody still has to say what "large" is in points, next to this font, on this machine.
    // Decided here, so that the window drawing it and the test measuring it agree on one answer, and so that the
    // answer can change without anything on the link changing with it - the wire says "large", and only this file
    // knows what large looks like.

    /// <summary>How much smaller than the room's own font a small run is, in points.</summary>
    public const float SmallDelta = -2f;

    /// <summary>
    /// How much larger than the room's own font a large run is. Not the mirror of <see cref="SmallDelta"/>: text
    /// that is merely small reads as a footnote, and emphasis that is merely big reads as emphasis.
    /// </summary>
    public const float LargeDelta = 4f;

    /// <summary>
    /// The font one run is written in, or null when the run asks for nothing and the control's own font should be
    /// used. Null rather than a copy of the base font because the caller then knows not to allocate or dispose
    /// anything for the overwhelmingly common case of an unstyled line.
    /// </summary>
    public static Font? RunFont(Font baseFont, StyledRun run)
    {
        ArgumentNullException.ThrowIfNull(baseFont);

        var style = FontStyle.Regular;

        if (run.Bold)
        {
            style |= FontStyle.Bold;
        }

        if (run.Italic)
        {
            style |= FontStyle.Italic;
        }

        if (run.Underline)
        {
            style |= FontStyle.Underline;
        }

        var size = run.Size switch
        {
            StyledRun.Small => baseFont.Size + SmallDelta,
            StyledRun.Large => baseFont.Size + LargeDelta,
            _ => baseFont.Size,
        };

        // Never smaller than the smallest thing worth drawing: a peer from another machine could claim a size this
        // font has no room for, and invisible text is worse than text the wrong size.
        if (size < 4f)
        {
            size = baseFont.Size;
        }

        if (style == FontStyle.Regular && size == baseFont.Size)
        {
            return null;
        }

        if (size == baseFont.Size)
        {
            // The common case, and the only reason a run that is merely bold does not go looking for a font family:
            // Font(Font, FontStyle) copies the family and size it is given.
            return new Font(baseFont, style);
        }

        // Rescaling has to name a family, which is the one place this could fail on a machine without the
        // transcript's font - so the size is applied first and the style copied off the result, and the intermediate
        // font is handed back before anything is drawn with it.
        using var rescaled = new Font(baseFont.Name, size, baseFont.Style, baseFont.Unit, baseFont.GdiCharSet, baseFont.GdiVerticalFont);

        return new Font(rescaled, style);
    }

    /// <summary>
    /// The colour a run asked for, or null when it asked for none. Anything unparseable reads as "none" rather than
    /// throwing: a colour this machine cannot make must not be allowed to take the sentence down with it.
    /// </summary>
    public static Color? RunColour(StyledRun run)
    {
        if (run.Color is not { Length: 7 } colour || colour[0] != '#')
        {
            return null;
        }

        var rgb = new int[3];

        for (var part = 0; part < 3; part++)
        {
            var high = Digit(colour[1 + (part * 2)]);
            var low = Digit(colour[2 + (part * 2)]);

            if (high < 0 || low < 0)
            {
                return null;
            }

            rgb[part] = (high * 16) + low;
        }

        return Color.FromArgb(rgb[0], rgb[1], rgb[2]);
    }

    private static int Digit(char c) => c switch
    {
        >= '0' and <= '9' => c - '0',
        >= 'a' and <= 'f' => c - 'a' + 10,
        >= 'A' and <= 'F' => c - 'A' + 10,
        _ => -1,
    };
}
