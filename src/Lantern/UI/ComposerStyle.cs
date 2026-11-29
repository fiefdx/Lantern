using Lantern.Domain;

namespace Lantern.UI;

/// <summary>
/// The strip above the message box: what its tools look like when they are on, and what they have to offer.
/// <para>
/// The message box is a text editor now, so it has a row of tools, and a row of tools is full of decisions that
/// have nothing to do with chat: which colours are on offer, in what order the sizes come round, what shade says
/// "this one is doing something". All of that lives here so the window can be about messages and a test can ask
/// what the tools will do without one.
/// </para>
/// <para>
/// The palette is short on purpose: six colours and automatic, which is what a person wants to shout about in a
/// chat, and every one of them is dark enough to read on the white of the message box. They are offered as a menu
/// now rather than cycled through one click at a time - a cycle hides five sixths of what is on offer behind a
/// guess - and the menu is built from <see cref="Palette"/> itself, so what is on offer and what is listed cannot
/// come apart. <see langword="null"/> is in the list and means <i>automatic</i>: whatever colour this window already
/// writes messages in.
/// </para>
/// </summary>
/// <param name="Name">What the menu calls this choice, and what a person reads out to someone else.</param>
/// <param name="Color">The colour, or <see langword="null"/> for the window's own.</param>
public static class ComposerStyle
{
    /// <summary>The colour of the word in an empty box (see <see cref="MessageInput.Hint"/>). Grey against the
    /// box's white, so it reads as a prompt and not as something somebody typed.</summary>
    public static Color HintColor { get; } = Color.FromArgb(0x9A, 0x9A, 0x9A);

    /// <summary>The colour of a tool that is doing something.</summary>
    public static Color ToolOnColor { get; } = Color.FromArgb(0xD6, 0xE6, 0xF5);

    /// <summary>
    /// The colour of a tool that is not doing anything. It is the surface the tools stand on, so "off" is the absence
    /// of a mark rather than a shade of its own. v1.8 moved that surface from the window's grey onto the card's white,
    /// and this follows it: a grey tool on a white card looks disabled.
    /// </summary>
    public static Color ToolOffColor { get; } = Lantern.UI.Palette.Card;

    /// <summary>One choice the colour tool offers: a name to read and a colour to wear.</summary>
    public sealed record Ink(string Name, Color? Color);

    /// <summary>
    /// The colours the colour tool offers, in the order its menu lists them, ending with automatic.
    /// <para>
    /// Every one of them is dark enough to read on the white of the message box, which rules out the yellows and
    /// the cyans - and every one of them is expressible as <c>#RRGGBB</c>, which is all the wire can say about
    /// colour anyway (T12.1). No opacity, no gradients, nothing that would arrive as something else.
    /// </para>
    /// <para>
    /// The names are part of the entry rather than a second list, because a palette and a list of names are two
    /// things that can be edited separately and then disagree, and the disagreement is a menu that says Green over a
    /// colour that arrives red.
    /// </para>
    /// </summary>
    public static IReadOnlyList<Ink> Palette { get; } =
    [
        // Black first, because it is what the box writes words in when nothing has been chosen. The word
        // "Automatic" used to stand in this list, at the front and later at the end, which made one offering of a
        // colour tool a statement about the machine rather than a colour a person could see: choosing it put
        // nothing on the wire, and what the words then looked like was settled by whichever window read them. The
        // absence is still real - a run may arrive saying nothing about colour, and StyledTranscriptTests says what
        // a window does then - but it is not something to reach for from a menu of colours.
        new Ink("Black", Color.FromArgb(0x00, 0x00, 0x00)),
        new Ink("Red", Color.FromArgb(0xC0, 0x00, 0x00)),
        new Ink("Orange", Color.FromArgb(0xC0, 0x60, 0x00)),
        new Ink("Green", Color.FromArgb(0x00, 0x80, 0x00)),
        new Ink("Blue", Color.FromArgb(0x00, 0x00, 0xC0)),
        new Ink("Purple", Color.FromArgb(0x70, 0x30, 0xA0)),
        new Ink("Pink", Color.FromArgb(0xC0, 0x00, 0x80)),
    ];

    /// <summary>The colour the tool is on before anybody chooses one.</summary>
    public static Ink Default => Palette[0];

    /// <summary>
    /// The three sizes the size tool offers, smallest first: the order a menu reads in, which is not the order a
    /// cycle used to go round in.
    /// </summary>
    public static IReadOnlyList<int> Sizes { get; } = [StyledRun.Small, StyledRun.Normal, StyledRun.Large];

    /// <summary>What the size tool calls one of the three sizes on the wire.</summary>
    public static string SizeName(int size) => size switch
    {
        StyledRun.Small => "Small",
        StyledRun.Large => "Large",
        _ => "Normal",
    };

    /// <summary>
    /// The colour as the wire says it, or null for "nothing claimed". Null rather than an empty string because
    /// absence is what the protocol was built on: a run with no colour field is a run in the window's own colour.
    /// </summary>
    public static string? Hex(Color? colour)
        => colour is null ? null : $"#{colour.Value.R:X2}{colour.Value.G:X2}{colour.Value.B:X2}";

    /// <summary>
    /// The colour a run asks for, or null when it asks for none or asks for something this machine cannot make
    /// out. The same leniency as the transcript's (see <see cref="TranscriptStyle.RunColour"/>): a colour that
    /// cannot be parsed must not be allowed to take the sentence down with it.
    /// </summary>
    public static Color? Colour(string? hex) => TranscriptStyle.RunColour(new StyledRun(0, Color: hex));

    /// <summary>
    /// A font at one of the three sizes, against the box's own font.
    /// <para>
    /// The sizes themselves are decided by <see cref="TranscriptStyle"/>, the code that draws a received message,
    /// and not here: a word made large in the box has to come out the same size in the room, and two definitions of
    /// "large" is how a message arrives smaller than it was typed.
    /// </para>
    /// </summary>
    public static Font SizeFont(Font baseFont, int size)
    {
        ArgumentNullException.ThrowIfNull(baseFont);

        return TranscriptStyle.RunFont(baseFont, new StyledRun(0, Size: size)) ?? baseFont;
    }

    /// <summary>
    /// The size the size tool's own word is drawn at, which is a smaller step than the words themselves move by.
    /// <para>
    /// The tool demonstrates a size rather than being it. Its word used to be set at the size it offers, so choosing
    /// Large grew it from nine points to thirteen and needed a button eighteen dots wider to hold the result; that is
    /// how the two tools that open lists became the widest things on the card, and how the colour tool - whose word
    /// never changes - came to carry a band of blank card on each side of one letter. The half step is the one the
    /// reading side already uses, and it still reads: measured in the box's own font, "Aa" is 21 dots small, 23
    /// normal and 28 large, which is enough for a tool to say which way it is about to set the words without taking
    /// the strip with it.
    /// </para>
    /// <para>
    /// The menu keeps the sizes exactly as they are, because a dropdown has room for the truth, and it is the menu
    /// that says what the next words will actually be wearing.
    /// </para>
    /// </summary>
    public static Font ToolSizeFont(Font baseFont, int size)
    {
        ArgumentNullException.ThrowIfNull(baseFont);

        var delta = size switch
        {
            StyledRun.Small => TranscriptStyle.SmallDelta / 2f,
            StyledRun.Large => TranscriptStyle.LargeDelta / 2f,
            _ => 0f,
        };

        return new Font(
            baseFont.Name,
            baseFont.Size + delta,
            baseFont.Style,
            baseFont.Unit,
            baseFont.GdiCharSet,
            baseFont.GdiVerticalFont);
    }

    /// <summary>
    /// The side of a tool button that is a picture rather than a word - the face of the emoji tool and the page of
    /// the share tool - measured so that the whole of the picture is inside the whole of the button.
    /// <para>
    /// WinForms neither scales a button's <see cref="Button.Image"/> nor grows the button: it draws what it is given
    /// and the parts outside are cut, without a word of complaint. So the picture has to be chosen against the space
    /// it will be drawn in, which is the button's client area less a pixel of air at each edge - and that is also
    /// what makes a face look like a face rather than like a chin.
    /// </para>
    /// </summary>
    public static int PicturePixels(Control tool)
    {
        ArgumentNullException.ThrowIfNull(tool);

        return Math.Max(12, Math.Min(tool.ClientSize.Width, tool.ClientSize.Height) - 4);
    }
}
