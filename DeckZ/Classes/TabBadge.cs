using System;
using System.IO;
using System.Linq;
using System.Text.Json.Serialization;

namespace DeckZ.Classes;

// Only built-in identifiers and the file names produced by KeepIcon are saved.
// Never follow external paths supplied by an imported tab definition.
public sealed record TabBadge
{
    [JsonPropertyName("art")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string Art { get; init; }

    [JsonPropertyName("hidden")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Hidden { get; init; }

    internal static readonly (string Id, string Glyph)[] Symbols =
    {
        ("Home", "\uE80F"), ("Folder", "\uE8B7"), ("Star", "\uE735"),
        ("Games", "\uE7FC"), ("Edit", "\uE70F"), ("Work", "\uE821")
    };

    internal static string Glyph(string key) => Array.Find(Symbols, x => x.Id == key).Glyph;
    internal static bool IsLocalArt(string value)
    {
        if (string.IsNullOrEmpty(value) || value.Length is < 68 or > 69 ||
            value[64] != '.' || !value.Take(64).All(Uri.IsHexDigit)) return false;
        return value[64..].ToLowerInvariant() is ".ico" or ".jpg" or ".jpeg" or ".bmp" or ".png" or ".gif";
    }

    internal static string FilePath(string settings, string value)
    {
        if (!IsLocalArt(value)) return null;
        string path = Path.Combine(settings, "Icons", value);
        return File.Exists(path) ? path : null;
    }

    internal TabBadge Normalize(bool special)
    {
        if (special) return Hidden ? new() { Hidden = true } : null;
        return Glyph(Art) != null || IsLocalArt(Art) ? this : null;
    }

    internal static int Space(bool color, bool badge) => (color ? 15 : 0) + (badge ? 21 : 0);
}
