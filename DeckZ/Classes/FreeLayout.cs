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
    private string[] measuredIds;
    internal FreePoint this[string id] => positions[id];

    internal void Load(Dictionary<string, FreePoint> saved)
    {
        measuredIds = null;
        positions = saved?.Where(pair => !string.IsNullOrWhiteSpace(pair.Key) && pair.Value.Valid)
            .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal) ?? new();
    }

    internal Dictionary<string, FreePoint> Snapshot(IEnumerable<string> members)
    {
        var active = members.ToHashSet(StringComparer.Ordinal);
        var copy = positions.Where(pair => active.Contains(pair.Key)).ToDictionary();
        return copy.Count == 0 ? null : copy;
    }

    // Use simple scans for small boards. Above that size only points in the
    // same or adjacent unit cells can overlap. Several points can share a cell
    // near the .999999 tolerance, so retain the entire chain, even on import.
    private sealed class Occupancy
    {
        private readonly FreePoint[] points;
        private readonly Dictionary<(int X, int Y), int> heads;
        private readonly int[] previous;
        private int count;

        internal Occupancy(int capacity)
        {
            points = new FreePoint[capacity];
            if (capacity < 128) return;
            heads = new(capacity);
            previous = new int[capacity];
        }

        internal void Add(FreePoint point)
        {
            if (heads != null)
            {
                var key = ((int)point.X, (int)point.Y);
                previous[count] = heads.GetValueOrDefault(key, -1);
                heads[key] = count;
            }
            points[count++] = point;
        }

        internal bool Intersects(FreePoint point)
        {
            if (heads == null)
            {
                for (int i = 0; i < count; i++)
                    if (point.Intersects(points[i])) return true;
                return false;
            }

            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if (!heads.TryGetValue(((int)point.X + dx, (int)point.Y + dy), out int i)) continue;
                for (; i >= 0; i = previous[i])
                    if (point.Intersects(points[i])) return true;
            }
            return false;
        }

        internal FreePoint? Nearest(FreePoint target)
        {
            // Match the original stable order at ties: item order, then +X,
            // -X, +Y, -Y. Keep the other axis at the exact drop position.
            double best = double.PositiveInfinity;
            FreePoint? nearest = null;
            for (int i = 0; i < count; i++)
            {
                var p = points[i];
                Consider(new(p.X + 1, target.Y));
                Consider(new(p.X - 1, target.Y));
                Consider(new(target.X, p.Y + 1));
                Consider(new(target.X, p.Y - 1));
            }
            return nearest;

            void Consider(FreePoint candidate)
            {
                if (!candidate.Valid) return;
                double distance = Math.Pow(candidate.X - target.X, 2) + Math.Pow(candidate.Y - target.Y, 2);
                if (distance >= best || Intersects(candidate)) return;
                best = distance;
                nearest = candidate;
            }
        }
    }

    private bool AlreadyMeasured(IReadOnlyList<string> ids)
    {
        if (measuredIds == null || ids.Count != measuredIds.Length) return false;
        for (int i = 0; i < ids.Count; i++)
            if (measuredIds[i] != ids[i]) return false;
        return true;
    }

    internal void Arrange(IReadOnlyList<string> ids, int columns)
    {
        // Columns affect only unplaced tiles. Resize/zoom leaves saved points
        // untouched. Cache a copy only after a fully valid pass with no repairs.
        if (AlreadyMeasured(ids)) return;
        measuredIds = null;
        columns = Math.Clamp(columns, 1, 4096);
        var placed = new Occupancy(ids.Count);
        List<string> pending = null;
        foreach (var id in ids)
        {
            if (positions.TryGetValue(id, out var point) && point.Valid && !placed.Intersects(point))
                placed.Add(point);
            else (pending ??= new()).Add(id);
        }
        if (pending == null)
        {
            measuredIds = ids.ToArray();
            return;
        }
        int slot = 0;
        foreach (string id in pending)
        {
            FreePoint point;
            do
            {
                point = new FreePoint(slot % columns, slot / columns);
                slot++;
            } while (placed.Intersects(point));
            positions[id] = point;
            placed.Add(point);
        }
    }

    internal bool Move(string id, IReadOnlyList<string> ids, double x, double y)
    {
        if (!ids.Contains(id) || !positions.ContainsKey(id) || !double.IsFinite(x) || !double.IsFinite(y))
            return false;
        var target = new FreePoint(Math.Max(0, x), Math.Max(0, y));
        if (!target.Valid) return false;
        // Most drops are on empty space. Build a spatial index only when an
        // overlap actually requires comparing alternative drop positions.
        for (int i = 0; i < ids.Count; i++)
        {
            string key = ids[i];
            if (key == id || !positions.TryGetValue(key, out var point) || !target.Intersects(point)) continue;
            var others = new Occupancy(ids.Count);
            foreach (var other in ids)
                if (other != id && positions.TryGetValue(other, out var p)) others.Add(p);
            if (others.Nearest(target) is not { } candidate) return false;
            target = candidate;
            break;
        }
        measuredIds = null;
        positions[id] = target;
        return true;
    }
}
