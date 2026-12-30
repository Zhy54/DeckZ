using System;
using System.Text.Json.Serialization;

namespace DeckZ.Classes;

public sealed record TabViewOptions
{
    [JsonPropertyName("mode")]
    public string Mode { get; init; } = "grid";

    [JsonPropertyName("listColumnWidth")]
    public double ListColumnWidth { get; init; } = 280;

    [JsonPropertyName("listAlignment")]
    public string ListAlignment { get; init; } = "left";

    [JsonPropertyName("listFontFamily")]
    public string ListFontFamily { get; init; } = "";

    [JsonPropertyName("listFontSize")]
    public double ListFontSize { get; init; } = 12;

    [JsonPropertyName("listIconSize")]
    public double ListIconSize { get; init; } = 20;

    [JsonPropertyName("icons")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IconGridOptions Icons { get; init; }

    internal bool IsFree => Mode == "free";
    internal bool IsList => Mode == "list";
    internal static TabViewOptions Default { get; } = new();

    internal TabViewOptions Normalize() => this with
    {
        Icons = Icons?.Normalize(),
        Mode = IsFree ? "free" : IsList ? "list" : "grid",
        ListAlignment = ListAlignment is "center" or "right" or "fill" ? ListAlignment : "left",
        ListColumnWidth = Valid(ListColumnWidth, 140, 1200, 280),
        ListFontSize = Valid(ListFontSize, 10, 32, 12),
        ListIconSize = Valid(ListIconSize, 12, 48, 20),
        ListFontFamily = ListFontFamily?.Trim() ?? ""
    };

    private static double Valid(double value, double min, double max, double fallback)
        => double.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;
}

// Older profiles have grid defaults in userSettings.json. A null block continues to
// inherit those settings (or the global icon options) until an icon field is edited.
public sealed record IconGridOptions
{
    public double Width { get; init; } = 120;
    public double GapX { get; init; } = 4;
    public double GapY { get; init; } = 4;
    public string Alignment { get; init; } = "Left";
    public string Font { get; init; } = "";
    public double Size { get; init; } = 12;
    public int Lines { get; init; } = 2;

    internal IconGridOptions Normalize() => this with
    {
        Width = Safe(Width, 80, 300, 120),
        GapX = Safe(GapX, 0, 96, 4),
        GapY = Safe(GapY, 0, 96, 4),
        Size = Safe(Size, 10, 24, 12),
        Lines = Lines == 1 ? 1 : 2,
        Alignment = Alignment is "Center" or "FixedColumns" ? Alignment : "Left",
        Font = Font?.Trim() ?? ""
    };

    private static double Safe(double n, double low, double high, double fallback) =>
        double.IsFinite(n) ? Math.Clamp(n, low, high) : fallback;

    internal double TileWidth(double zoom) => Width * Math.Sqrt(zoom);
    internal double Pitch(double zoom) => Math.Ceiling(TileWidth(zoom) + GapX);
}

internal static class ItemCaption
{
    // Newlines are part of the name, never of the link or its arguments.
    internal static string Inline(string value) =>
        (value ?? "").Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ');

    internal static string Display(string value, bool multiline)
    {
        if (!multiline) return Inline(value);
        // WinUI editors use CR. Keep the first explicit break and show any
        // further pasted lines as text on line two without changing the source.
        string text = (value ?? "").Replace("\r\n", "\n").Replace('\r', '\n');
        int split = text.IndexOf('\n');
        return split < 0 ? text : text[..(split + 1)] + Inline(text[(split + 1)..]);
    }

    internal static bool Matches(string value, string query)
    {
        string normalized = Inline(value);
        if (normalized.Contains(query ?? "", StringComparison.OrdinalIgnoreCase)) return true;
        return normalized.Replace(" ", "").Contains((query ?? "").Replace(" ", ""), StringComparison.OrdinalIgnoreCase);
    }
}

internal readonly record struct ListColumns(int Count, double Width, double Offset)
{
    internal const int Gap = 12;

    internal static ListColumns Measure(double available, double target, string alignment, double scale)
    {
        int gap = (int)Math.Round(Gap * scale);
        int usable = Math.Max(1, (int)Math.Floor(available * scale + .00001));
        int desired = (int)Math.Ceiling(target * scale - .00001);
        int count = Math.Max(1, (usable + gap) / (desired + gap));
        int maximum = (usable - (count - 1) * gap) / count;
        int width = alignment == "fill" ? maximum : Math.Min(desired, maximum);
        int spare = usable - count * width - (count - 1) * gap;
        int left = alignment == "right" ? spare : alignment == "center" ? spare / 2 : 0;
        return new(count, width / scale, left / scale);
    }
}
