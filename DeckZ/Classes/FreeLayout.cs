using System;
using System.Collections.Generic;
using System.Linq;

namespace DeckZ.Classes;

// Positions in tile pitches, not pixels or integer grid cells. Changing label
// height, zoom or DPI changes the pitch, not the saved free-form coordinates.
public readonly record struct FreePoint(double X, double Y)
{
    internal bool Valid => X >= 0 && X <= 4096 && Y >= 0 && Y <= 16384;
    internal bool Intersects(FreePoint other) =>
        Math.Abs(X - other.X) < .999999 && Math.Abs(Y - other.Y) < .999999;
}

internal sealed class FreeLayout
{
    private Dictionary<string, FreePoint> positions = new(StringComparer.Ordinal);
    internal FreePoint this[string id] => positions[id];

    internal void Load(Dictionary<string, FreePoint> saved)
    {
        positions = saved?.Where(pair => !string.IsNullOrWhiteSpace(pair.Key) && pair.Value.Valid)
            .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal) ?? new();
    }

    internal Dictionary<string, FreePoint> Snapshot(IEnumerable<string> members)
    {
        var active = members.ToHashSet(StringComparer.Ordinal);
        var copy = positions.Where(pair => active.Contains(pair.Key)).ToDictionary();
        return copy.Count == 0 ? null : copy;
    }

    internal void Arrange(IReadOnlyList<string> ids, int columns)
    {
        columns = Math.Clamp(columns, 1, 4096);
        var placed = new List<FreePoint>(ids.Count);
        var pending = new List<string>();
        foreach (var id in ids)
        {
            if (positions.TryGetValue(id, out var point) && point.Valid && !placed.Any(point.Intersects))
                placed.Add(point);
            else pending.Add(id);
        }
        int slot = 0;
        foreach (string id in pending)
        {
            FreePoint point;
            do
            {
                point = new FreePoint(slot % columns, slot / columns);
                slot++;
            } while (placed.Any(point.Intersects));
            positions[id] = point;
            placed.Add(point);
        }
    }

    internal bool Move(string id, IReadOnlyList<string> ids, double x, double y)
    {
        if (!ids.Contains(id) || !positions.ContainsKey(id) || !double.IsFinite(x) || !double.IsFinite(y))
            return false;
        var others = ids.Where(key => key != id && positions.ContainsKey(key)).Select(key => positions[key]).ToArray();
        var target = new FreePoint(Math.Max(0, x), Math.Max(0, y));
        if (!target.Valid) return false;
        if (others.Any(target.Intersects))
        {
            // Keep the user's drop axis whenever possible. Only the dragged
            // tile moves. The bottom edge of the last tile is always a candidate.
            var candidates = others.SelectMany(p => new[]
            {
                new FreePoint(p.X + 1, target.Y), new FreePoint(p.X - 1, target.Y),
                new FreePoint(target.X, p.Y + 1), new FreePoint(target.X, p.Y - 1)
            });
            var candidate = candidates.Where(p => p.Valid && !others.Any(p.Intersects))
                .OrderBy(p => Math.Pow(p.X - target.X, 2) + Math.Pow(p.Y - target.Y, 2))
                .Cast<FreePoint?>().FirstOrDefault();
            if (!candidate.HasValue) return false;
            target = candidate.Value;
        }
        positions[id] = target;
        return true;
    }
}
