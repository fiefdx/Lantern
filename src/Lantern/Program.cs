namespace Lantern;

internal static class Program
{
    /// <summary>
    /// Entry point (F1). Shows the startup window; the startup window decides
    /// whether this process becomes the host or a client.
    /// </summary>
    [STAThread]
    private static void Main()
    {
        // The window's words are English whatever machine it is opened on, so its culture is put on this thread
        // before the startup window asks for a single word. See UI.Ui.
        UI.Ui.ApplyCulture();

        ApplicationConfiguration.Initialize();
        Application.Run(new UI.StartupForm());
    }
}
