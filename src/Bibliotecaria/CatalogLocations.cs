using System.Text.Json;

namespace Bibliotecaria;

internal sealed record CatalogPaths(string Local, string? Shared = null);

internal sealed class CatalogLocations(string folder)
{
    public string DefaultLocal => Path.Combine(folder, "catalogo.json");
    private string SettingsPath => Path.Combine(folder, "impostazioni.json");

    public CatalogPaths Load()
    {
        try
        {
            using var file = File.OpenRead(SettingsPath);
            var paths = JsonSerializer.Deserialize<CatalogPaths>(file)
                ?? throw new InvalidDataException("Impostazioni non valide.");
            return Normalize(paths);
        }
        catch (FileNotFoundException) { return new(DefaultLocal); }
        catch (DirectoryNotFoundException) { return new(DefaultLocal); }
    }

    public void Save(CatalogPaths paths) => Catalog.SaveJson(SettingsPath, Normalize(paths));

    public string ExportPath(string path, string local)
    {
        var target = NormalizePath(path);
        if (SamePath(target, local) || SamePath(target, SettingsPath))
            throw new InvalidDataException("Scegli un file diverso dal catalogo locale e dalle impostazioni.");
        return target;
    }

    public CatalogPaths Normalize(CatalogPaths paths)
    {
        var local = NormalizePath(paths.Local);
        var shared = string.IsNullOrWhiteSpace(paths.Shared) ? null : NormalizePath(paths.Shared);
        if (SamePath(local, SettingsPath) || SamePath(shared, SettingsPath) || SamePath(local, shared))
            throw new InvalidDataException("Scegli file distinti per catalogo locale, catalogo condiviso e impostazioni.");
        return new(local, shared);
    }

    public static bool SamePath(string? first, string? second) => first is not null && second is not null &&
        string.Equals(first, second, StringComparison.OrdinalIgnoreCase);

    private static string NormalizePath(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || !Path.IsPathFullyQualified(value) ||
            !string.Equals(Path.GetExtension(value), ".json", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Seleziona un percorso assoluto a un file .json.");
        return Path.GetFullPath(value);
    }
}
