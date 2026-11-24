using System.Reflection;

namespace Bibliotecaria;

internal static class Program
{
    public static string Version => typeof(Program).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0];

    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        var user = Environment.UserName;
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Bibliotecaria");
#if DEBUG
        if (Environment.GetEnvironmentVariable("BIBLIOTECARIA_TEST_FOLDER") is { Length: > 0 } testFolder)
        {
            folder = Path.GetFullPath(testFolder);
            user += ".Test." + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(folder.ToUpperInvariant())));
        }
#endif
        using var instance = new Mutex(true, $@"Local\RS.Bibliotecaria.{user}.Instance", out var first);
        using var reveal = new EventWaitHandle(false, EventResetMode.AutoReset, $@"Local\RS.Bibliotecaria.{user}.Reveal");
        if (!first)
        {
            reveal.Set();
            return;
        }

        var locations = new CatalogLocations(folder);
        CatalogPaths paths = new(locations.DefaultLocal);
        CatalogData data;
        try
        {
            paths = locations.Load();
            data = new Catalog(paths.Local).Load(allowMissing: CatalogLocations.SamePath(paths.Local, locations.DefaultLocal));
        }
        catch (Exception error) when (error is IOException or InvalidDataException or ArgumentException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            MessageBox.Show($"Non riesco a leggere le impostazioni o il catalogo locale. Nessun file è stato modificato.\n\n{error.Message}\n\nPuoi scegliere un altro percorso da Impostazioni.",
                "Bibliotecaria", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            using var recovery = new LibraryForm(locations, paths, new([]), reveal, localAvailable: false);
            Application.Run(recovery);
            return;
        }
        using var window = new LibraryForm(locations, paths, data, reveal);
        Application.Run(window);
    }
}
