using System.Globalization;

namespace Lantern.UI;

/// <summary>
/// The language the window's own words are written in.
/// </summary>
/// <remarks>
/// <para>
/// Every string in this program is English, and the mockups it is built from - <c>docs/ui-design/</c> - are English.
/// The one thing that was never said was what language the *machine* is allowed to lend, and it lent a lot: a
/// divider, a clock. Formatted with <see cref="CultureInfo.CurrentCulture"/>, an English conversation on a Chinese
/// Windows opened its day as 星期六, 28 十一月 - two languages on one card, in writing nobody chose.
/// </para>
/// <para>
/// So the window has a culture of its own, and the invariant one is what the design is written in: its day and month
/// names are the English ones the mockups show, and its digits are ASCII everywhere. It is applied to the thread the
/// window starts on, and asked for by name at the places that turn a date into words, so a test can pin the wording
/// without owning a machine in another language.
/// </para>
/// <para>
/// What this does not touch is the conversation. What people typed arrives in the language they typed it, and a
/// window that rewrote other people's messages to match its own chrome would be editing what they said.
/// </para>
/// </remarks>
public static class Ui
{
    /// <summary>The culture the window writes its own words in.</summary>
    public static CultureInfo Culture => CultureInfo.InvariantCulture;

    /// <summary>
    /// Put the window's culture on this thread, before anything is formatted or shown.
    /// </summary>
    /// <remarks>
    /// The thread rather than the process, because words are made on the thread that shows them. A background
    /// thread formats nothing the eye reads - the wire carries numbers in invariant form already, and the store does
    /// the same - and a process-wide default is a thing other code cannot undo.
    /// </remarks>
    public static void ApplyCulture()
    {
        CultureInfo.CurrentCulture = Culture;
        CultureInfo.CurrentUICulture = Culture;
    }
}
