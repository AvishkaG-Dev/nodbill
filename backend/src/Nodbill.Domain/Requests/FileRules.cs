namespace Nodbill.Domain.Requests;

public static class FileRules
{
    public const long MaxBytes = 10 * 1024 * 1024;
    public const int MaxPerRequest = 10;

    // No HTML, SVG or programs: a browser or computer could run them.
    private static readonly Dictionary<string, string> Types = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf", [".png"] = "image/png", [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg", [".gif"] = "image/gif", [".webp"] = "image/webp",
        [".txt"] = "text/plain", [".csv"] = "text/csv",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        [".pptx"] = "application/vnd.openxmlformats-officedocument.presentationml.presentation",
    };

    /// <summary>The type for this name, or nothing when it is not allowed.</summary>
    public static string? ContentType(string name) => Types.GetValueOrDefault(Path.GetExtension(name));

    /// <summary>The name without folders or hidden characters. Long names keep their ending.</summary>
    public static string CleanName(string? name)
    {
        var last = (name ?? "").Split('/', '\\')[^1];
        // Direction marks can make "exe.pdf" look like something else.
        var clean = new string([.. last.Where(c => !char.IsControl(c) && char.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.Format)]).Trim();
        var ending = Path.GetExtension(clean);
        return clean.Length <= 200 || ending.Length > 10 ? clean[..Math.Min(clean.Length, 200)] : clean[..(200 - ending.Length)] + ending;
    }
}
