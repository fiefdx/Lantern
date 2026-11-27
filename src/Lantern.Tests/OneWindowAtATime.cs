using Xunit;

namespace Lantern.Tests;

/// <summary>
/// The tests that aim a pointer at the screen run one collection at a time, with nothing else on the desktop.
/// </summary>
/// <remarks>
/// <b>Why this exists.</b> <c>WindowFromPoint</c> answers a question about the real desktop: which window is on top
/// at this pixel. It does not know which window a test cares about. xUnit runs different test classes side by side,
/// and this suite opens windows - chat windows, dialogs, a picture viewer - so a test that clicks the middle of a
/// button is competing with every other test's window that happens to be sitting there. That is not a fault of the
/// window under test, and a keeper test that fails for that reason stops being a keeper test.
/// <para>
/// A collection marked <see cref="CollectionDefinitionAttribute.DisableParallelization"/> runs alone, which is what
/// these need: the pixel is the instrument, and an instrument that reads the whole desktop cannot be read twice at
/// once. Tests that measure a control's own drawing (<c>DrawToBitmap</c>) are not in here - they do not care what
/// is on top of it, and they run in parallel as usual.
/// </para>
/// <para>
/// This came from watching <c>DialogStyleTests</c> pass on its own and fail in a full run: a window from another
/// class lay across the button it was pointing at. The same exposure exists in <c>RoomRailTests</c> and
/// <c>IncomingFileUiTests</c>, which had been passing by luck of where Windows put their windows.
/// </para>
/// </remarks>
[CollectionDefinition("One window at a time", DisableParallelization = true)]
public sealed class OneWindowAtATimeCollection
{
    // The marker holds the definition; the classes that want it carry [Collection("One window at a time")].
}
