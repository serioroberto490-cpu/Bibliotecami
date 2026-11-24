using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Bibliotecaria;

internal enum ReferenceKind { Folder, Maps, Web }
internal sealed record Reference(ReferenceKind Kind, string Label, string Target, string? Notes = null);
internal sealed record Contact(string Name, string Role, string Phone, string Email);
internal sealed record Book(Guid Id, string Title, string[] Tags, Reference[] References,
    int Visits = 0, DateTimeOffset? LastVisit = null, string? Category = null, Contact[]? Contacts = null);
internal sealed record CatalogData(Book[] Books, bool CloseToTray = true, int Schema = 1);

internal sealed class Catalog(string path)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public CatalogData Load(bool allowMissing = true)
    {
        try
        {
            using var stream = File.OpenRead(path);
            var data = JsonSerializer.Deserialize<CatalogData>(stream, JsonOptions);
            if (data is null || data.Schema != 1 || data.Books is null ||
                data.Books.Any(b => b is null || b.Id == Guid.Empty || string.IsNullOrWhiteSpace(b.Title) ||
                    b.Visits < 0 || b.Tags is null || b.Tags.Length == 0 || b.Tags.Any(string.IsNullOrWhiteSpace) ||
                    b.References is null || b.References.Length == 0 ||
                    b.References.Any(r => r is null || r.Label is null || !IsValid(r.Kind, r.Target)) ||
                    b.Contacts?.Any(c => c is null || string.IsNullOrWhiteSpace(c.Name) ||
                        c.Role is null || c.Phone is null || c.Email is null) == true) ||
                data.Books.Select(b => b.Id).Distinct().Count() != data.Books.Length)
                throw new InvalidDataException("Il catalogo non è valido o usa un formato non supportato.");
            return data;
        }
        catch (FileNotFoundException) when (allowMissing) { return new([]); }
        catch (DirectoryNotFoundException) when (allowMissing) { return new([]); }
    }

    public void Save(CatalogData data)
    {
        SaveJson(path, data);
    }

    internal static void SaveJson<T>(string path, T data, bool replace = true)
    {
        var folder = Path.GetDirectoryName(Path.GetFullPath(path))!;
        Directory.CreateDirectory(folder);
        var temporary = Path.Combine(folder, $".{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew))
            {
                JsonSerializer.Serialize(stream, data, JsonOptions);
                stream.Flush(flushToDisk: true);
            }
            if (replace && File.Exists(path))
                File.Replace(temporary, path, null);
            else
                File.Move(temporary, path);
        }
        finally
        {
            if (File.Exists(temporary))
                File.Delete(temporary);
        }
    }

    private const CompareOptions Comparison = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
    private static readonly CompareInfo Text = CultureInfo.GetCultureInfo("it-IT").CompareInfo;
    private static bool Contains(string source, string word) => Text.IndexOf(source, word, Comparison) >= 0;
    private static bool Equal(string a, string b) => Text.Compare(a, b, Comparison) == 0;

    public static string[] CategoryNames(IEnumerable<Book> books) => books
        .Select(b => b.Category?.Trim()).OfType<string>().Where(s => s.Length > 0)
        .GroupBy(s => s, StringComparer.Create(CultureInfo.GetCultureInfo("it-IT"), Comparison))
        .Select(g => g.First()).OrderBy(s => s, StringComparer.CurrentCultureIgnoreCase).ToArray();

    public static Book[] Search(IEnumerable<Book> books, string query, string? category = null)
    {
        var phrase = query.Trim();
        var terms = phrase.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return books
            .Where(b => category is null ||
                (category.Length == 0 ? string.IsNullOrWhiteSpace(b.Category) : Equal(b.Category?.Trim() ?? "", category)))
            .Where(b => terms.All(t => Contains(b.Title, t) || b.Tags.Any(tag => Contains(tag, t)) ||
                Contains(b.Category ?? "", t)))
            .OrderByDescending(b => terms.Length == 0 ? 0 :
                Equal(b.Title, phrase) ? 5 : Equal(b.Category ?? "", phrase) ? 4 : b.Tags.Any(tag => Equal(tag, phrase)) ? 3 :
                Text.IsPrefix(b.Title, phrase, Comparison) ? 2 : Contains(b.Title, phrase) ? 1 : 0)
            .ThenByDescending(b => b.Visits)
            .ThenByDescending(b => b.LastVisit)
            .ThenBy(b => b.Title, StringComparer.Create(CultureInfo.GetCultureInfo("it-IT"), true))
            .ToArray();
    }

    public static Book Consult(Book book, DateTimeOffset now) =>
        book with { Visits = book.Visits == int.MaxValue ? int.MaxValue : book.Visits + 1, LastVisit = now };

    public static string[] ParseTags(string input) => input.Split(new[] { ',', ';' },
        StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
        .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    public static bool IsValid(ReferenceKind kind, string? target)
    {
        if (string.IsNullOrWhiteSpace(target) || target.Any(char.IsControl)) return false;
        if (kind == ReferenceKind.Folder)
        {
            // Absolute drive paths or ordinary UNC shares; never device paths or shell targets.
            return Regex.IsMatch(target,
                """\A(?:[A-Za-z]:\\[^<>:"|?*/]*|\\\\[^\\<>:"|?*/.][^\\<>:"|?*/]*\\[^\\<>:"|?*/]+(?:\\[^<>:"|?*/]*)?)\z""");
        }
        if (target.Contains('\\') || !Uri.TryCreate(target, UriKind.Absolute, out var uri) ||
            uri.Host.Length == 0 || uri.UserInfo.Length != 0) return false;
        if (kind == ReferenceKind.Web) return uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps;
        if (kind != ReferenceKind.Maps || uri.Scheme != Uri.UriSchemeHttps || !uri.IsDefaultPort) return false;
        var host = uri.IdnHost.ToLowerInvariant();
        var path = uri.AbsolutePath;
        bool MapsPath() => path.Equals("/maps", StringComparison.OrdinalIgnoreCase) ||
                           path.StartsWith("/maps/", StringComparison.OrdinalIgnoreCase);
        return host switch
        {
            "maps.app.goo.gl" => path.Length > 1,
            "goo.gl" => path.StartsWith("/maps/", StringComparison.OrdinalIgnoreCase),
            "maps.google.com" or "maps.google.it" => true,
            "google.com" or "www.google.com" or "google.it" or "www.google.it" => MapsPath(),
            _ => false
        };
    }

    public static ReferenceKind? InferReferenceKind(string target) =>
        IsValid(ReferenceKind.Folder, target) ? ReferenceKind.Folder :
        IsValid(ReferenceKind.Maps, target) ? ReferenceKind.Maps :
        IsValid(ReferenceKind.Web, target) ? ReferenceKind.Web : null;
}
