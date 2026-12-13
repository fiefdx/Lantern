using System.Drawing;

namespace Lantern.UI;

/// <summary>
/// The colours of the new style, and what each one is allowed to do.
/// </summary>
/// <remarks>
/// <b>The source.</b> <c>docs/ui-design/Color palette@1x.png</c>: three core colours, five supporting ones, a
/// proportion ("neutrals 60%, Midnight 25%, blue 10%, amber about 5%: keep it rare so it stays distinctive")
/// and a set of status rules. The hexes here are that sheet's hexes, unchanged, and <c>PaletteTests</c> asserts
/// them as written so that a drift is caught by a test rather than noticed as a window that looks wrong.
/// <para>
/// <b>Why a class of its own.</b> A colour used in six places turns into six slightly different colours within a
/// month, and the new style is built out of pairs - a Paper window with white cards on it, an amber that may be
/// a surface but may not be an ink, a blue that means both "this is the button" and "this link is live". Those
/// are decisions, so they live in one place where a test can measure them and a person can argue with them.
/// </para>
/// <para>
/// <b>Names are the sheet's, not the system's.</b> <see cref="SystemColors"/> is not used anywhere in here on
/// purpose. It follows whatever theme the machine is set to, which is right for a folder window and wrong for a
/// brand: a room list painted Midnight cannot also follow a light-grey theme, and the pair (ink, surface) has to
/// be pinned together or contrast stops meaning anything - which is the same lesson F13 learned the hard way when
/// a read-only text area painted itself system grey inside a window that was otherwise white.
/// </para>
/// </remarks>
public static class Palette
{
    // ------------------------------------------------------------------ core
    //
    // The sheet's three. Everything else in the window is either one of these or a neutral.

    /// <summary><c>#0E1A2B</c>. "Primary · logo, headings, dark surfaces" - 17.5:1 on white.</summary>
    public static Color Midnight { get; } = Color.FromArgb(0x0E, 0x1A, 0x2B);

    /// <summary>
    /// <c>#F4A62A</c>. "Signature accent · the flame, highlights". A surface and a mark, never words on white:
    /// it is about 2.2:1 there, which is the sheet's own warning and is asserted in <c>PaletteTests</c>.
    /// </summary>
    public static Color LanternAmber { get; } = Color.FromArgb(0xF4, 0xA6, 0x2A);

    /// <summary><c>#1F5ED6</c>. "Interface · buttons, links, focus, selection" - 5.8:1 on white.</summary>
    public static Color SignalBlue { get; } = Color.FromArgb(0x1F, 0x5E, 0xD6);

    // ------------------------------------------------------------------ supporting

    /// <summary><c>#22385A</c>. "Secondary dark, sidebars" - the surface a selected row turns into.</summary>
    public static Color Harbor { get; } = Color.FromArgb(0x22, 0x38, 0x5A);

    /// <summary>
    /// <c>#8F5200</c>. "Amber for text, 6.2:1". The amber that is allowed to be an ink, and therefore the colour
    /// of a destructive action: the sheet has no red, and an amber-dark-enough-to-read says "careful" without
    /// borrowing a signal the palette does not own.
    /// </summary>
    public static Color Ember { get; } = Color.FromArgb(0x8F, 0x52, 0x00);

    /// <summary>
    /// The pale amber a word of the palette's own amber sits on - the ground of the role pill in the title band of
    /// <c>Chat window — redesign@1x.png</c>, measured there as #FDF1DC.
    /// </summary>
    public static Color AmberWash { get; } = Color.FromArgb(0xFD, 0xF1, 0xDC);

    /// <summary><c>#4A5568</c>. "Body and secondary text".</summary>
    public static Color Graphite { get; } = Color.FromArgb(0x4A, 0x55, 0x68);

    /// <summary><c>#DDE3EA</c>. "Borders, dividers" - and the ink of secondary text on a dark surface.</summary>
    public static Color Mist { get; } = Color.FromArgb(0xDD, 0xE3, 0xEA);

    /// <summary><c>#F6F7F9</c>. "App background".</summary>
    public static Color Paper { get; } = Color.FromArgb(0xF6, 0xF7, 0xF9);

    /// <summary><c>#FFFFFF</c>. "Cards, message bubbles" - a card only means anything on <see cref="Paper"/>.</summary>
    public static Color White { get; } = Color.FromArgb(0xFF, 0xFF, 0xFF);

    /// <summary>
    /// <c>#9299A5</c>. The one tone the sheet does not name, and it needs one: a placeholder, a disabled control
    /// and a secondary line on a dark surface all want an ink that is clearly quieter than body text without
    /// turning into a smudge. It is Graphite mixed 42% towards Paper rather than picked, so it stays in the same
    /// family: 2.9:1 on white against Graphite's 7.5:1, and 6.1:1 on Midnight.
    /// </summary>
    public static Color Haze { get; } = Color.FromArgb(0x92, 0x99, 0xA5);

    // ------------------------------------------------------------------ surfaces

    /// <summary>The window itself.</summary>
    public static Color AppBackground { get; } = Paper;

    /// <summary>Anything sitting on the window: the conversation, the box you type in, a list of servers.</summary>
    public static Color Card { get; } = White;

    /// <summary>The line around a card and the rule between two sections. A divider, not a stroke of ink.</summary>
    public static Color Hairline { get; } = Mist;

    /// <summary>A row picked out of a light list.</summary>
    public static Color SelectedOnLight { get; } = Mist;

    /// <summary>A row picked out of a dark list, and the dark list's header strip.</summary>
    public static Color SelectedOnDark { get; } = Harbor;

    // ------------------------------------------------------------------ inks

    /// <summary>A heading, and what somebody typed.</summary>
    public static Color Heading { get; } = Midnight;

    /// <summary>Ordinary text, and anything that is scaffolding rather than content.</summary>
    public static Color Body { get; } = Graphite;

    /// <summary>A hint, a placeholder, a secondary line on a dark surface.</summary>
    public static Color Quiet { get; } = Haze;

    /// <summary>Words on a dark surface.</summary>
    public static Color OnDark { get; } = Mist;

    /// <summary>A menu, a card, an outline button: a control that is there but is not asking.</summary>
    public static Color Outline { get; } = White;

    /// <summary>What is written on an outline button.</summary>
    public static Color OnOutline { get; } = Graphite;

    // ------------------------------------------------------------------ actions

    /// <summary>The one primary action in a window: Send, Start server, Join, Create room.</summary>
    public static Color Primary { get; } = SignalBlue;

    /// <summary>Words on the primary action. White on Signal Blue is 4.8:1.</summary>
    public static Color PrimaryText { get; } = White;

    /// <summary>The action that cannot be taken back: Delete room.</summary>
    public static Color Destructive { get; } = Ember;

    /// <summary>Words on a destructive action.</summary>
    public static Color DestructiveText { get; } = White;

    /// <summary>The accent as a surface: the flame, a badge, one word of highlight.</summary>
    public static Color Accent { get; } = LanternAmber;

    /// <summary>The accent as an ink.</summary>
    public static Color AccentInk { get; } = Ember;

    /// <summary>
    /// The accent thinned to a ground: the disc a warning shape sits on. It is not for writing on and not for
    /// writing with - it is the sheet's accent at about a seventh of its strength, which is what the mockups use
    /// it for.
    /// </summary>
    public static Color AccentWash { get; } = Color.FromArgb(0xFD, 0xEE, 0xD6);

    /// <summary>
    /// The wash under the row a person has chosen in a list of many.
    /// </summary>
    /// <remarks>
    /// A tint of the primary blue rather than of the accent. The accent's wash belongs to a warning - it is what
    /// the destructive dialog puts behind its triangle - and a list that paints its selection in the same colour
    /// makes an ordinary choice look like something being warned about. Both are pale washes, which is why the
    /// difference is written down next to them.
    /// </remarks>
    public static Color SelectedWash { get; } = Color.FromArgb(0xE7, 0xEE, 0xFB);

    /// <summary>
    /// The ground of the one row a person has chosen in a light list, when the ground is the only thing saying it:
    /// Signal Blue at thirty percent over Card, measured 1.65:1 against the white it sits on.
    /// </summary>
    /// <remarks>
    /// <para>
    /// It is not <see cref="SelectedWash"/>, and the difference is the whole reason there are two. That one is a
    /// tint so pale - 1.17:1 on white - that it can only ever be the ground <em>under something else</em>: the file
    /// card's tile, where the mock draws the pale square and the blue rune standing on it does the telling. Used as
    /// the sole mark of a chosen row it says nothing at all: the start window's chat list painted its selected row
    /// with it, and clicking from one chat to another changed a band of colour that nobody, least of all the person
    /// who had just clicked, could see happening. A state that cannot be seen is a state that did not happen.
    /// </para>
    /// <para>
    /// Nor is it <see cref="SelectedOnLight"/>, which is Mist and belongs to the member column, where the chosen row
    /// turns pale grey because everything around it is Midnight.
    /// </para>
    /// <para>
    /// Thirty percent is where a band stops being a tint and becomes a choice without turning into the blue bar a
    /// ListBox draws for itself. The words on it stay the heading ink of the window - Midnight on this is 10.6:1 -
    /// so the row gets louder without its name getting quieter.
    /// </para>
    /// </remarks>
    public static Color ChosenRow { get; } = Color.FromArgb(0xB2, 0xCB, 0xF1);

    // ------------------------------------------------------------------ status
    //
    // "Use Signal Blue for connected, Ember for a pending transfer and Graphite for offline. Always pair a
    // colour with a label or icon." The pairing is the drawing code's job, and it is tested where the drawing
    // happens; what lives here is the vocabulary, so that "pending" is the same amber in the member list, the
    // file strip and the status line.

    /// <summary>Live: connected to a server, or the server is up and reachable.</summary>
    public static Color StatusConnected { get; } = SignalBlue;

    /// <summary>A transfer in progress, or any state that will change by itself in a moment.</summary>
    public static Color StatusPending { get; } = Ember;

    /// <summary>Not live, and not an error - nothing is wrong, there is simply nothing there.</summary>
    public static Color StatusOffline { get; } = Graphite;

    /// <summary>
    /// The WCAG contrast ratio of one colour against another: (lighter + 0.05) over (darker + 0.05), each
    /// channel on a linear scale. Part of this class because "is this ink usable on that surface" is a question
    /// about the palette, not about a control, and a pair chosen here should be checkable here.
    /// </summary>
    public static double Contrast(Color ink, Color surface)
    {
        var first = Luminance(ink);
        var second = Luminance(surface);

        var lighter = Math.Max(first, second);
        var darker = Math.Min(first, second);

        return (lighter + 0.05) / (darker + 0.05);
    }

    private static double Linear(double channel)
        => channel <= 0.03928 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);

    private static double Luminance(Color colour)
        => (0.2126 * Linear(colour.R / 255.0))
            + (0.7152 * Linear(colour.G / 255.0))
            + (0.0722 * Linear(colour.B / 255.0));
}
