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

    internal bool IsFree => Mode == "free";
    internal bool IsList => Mode == "list";
    internal static TabViewOptions Default { get; } = new();

    internal TabViewOptions Normalize() => this with
    {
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
