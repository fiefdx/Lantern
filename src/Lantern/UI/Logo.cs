namespace Lantern.UI;

/// <summary>
/// The program's own drawing, at the size it was drawn, for the one place that shows it large.
/// <para>
/// <see cref="AppIcon"/> is a picture for window corners: an <c>.ico</c> holds a 32-dot and a 48-dot copy, which
/// is exactly what a title bar and a taskbar button ask for and exactly what a 46-dot mark on a start window does
/// not. Read from there and stretched, the lantern arrives soft-edged. The artwork is kept beside the program as
/// it was drawn (<c>Media/icon_trans.png</c>), and this class is how a window gets it.
/// </para>
/// <para>
/// Like the icon and the two sounds, it is a file a person can replace without touching the code - and it may be
/// missing, which is the state the design surface is always in. <see cref="Current"/> is then <see langword="null"/>,
/// and a window told about it keeps whatever lesser picture it had.
/// </para>
/// </summary>
public static class Logo
{
    /// <summary>Where the drawing sits next to the program, which is where the build puts it.</summary>
    public static string FilePath => Path.Combine(AppContext.BaseDirectory, "Media", "icon_trans.png");

    /// <summary>
    /// The drawing at full size, or <see langword="null"/> when this machine was not given one. Read once: it is a
    /// megabyte-scale file and every window that shows the lantern asks for the same one.
    /// </summary>
    public static Bitmap? Current { get; } = Read();

    /// <summary>
    /// A copy that owns its pixels. The file is opened, painted into memory and let go again, so nothing has the
    /// picture locked for the length of a session - a program that cannot be re-run because it is holding its own
    /// artwork open is a program that wastes an afternoon.
    /// </summary>
    private static Bitmap? Read()
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                return null;
            }

            using var file = File.OpenRead(FilePath);
            using var opened = new Bitmap(file);

            return new Bitmap(opened);
        }
        catch (Exception e) when (e is IOException or ArgumentException or NotSupportedException or OutOfMemoryException)
        {
            return null;
        }
    }
}
