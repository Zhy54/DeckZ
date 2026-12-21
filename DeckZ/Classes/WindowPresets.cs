using System;
using System.IO;
using System.Text.Json;

namespace DeckZ.Classes;

internal sealed record WindowPreset(int Width, int Height, bool Locked = false);

internal sealed class WindowPresets
{
    internal const int Count = 5;
    private readonly string path;
    private WindowPreset[] slots = new WindowPreset[Count];
    internal WindowPreset this[int index] => slots[index];
    internal bool Unreadable { get; private set; }
    internal int Free => Array.IndexOf(slots, null);

    internal WindowPresets(string path)
    {
        this.path = path;
        try
        {
            var data = JsonSerializer.Deserialize<WindowPreset[]>(File.ReadAllText(path));
            if (data?.Length != Count || Array.Exists(data, p => p is { Width: <= 0 } or { Height: <= 0 }))
                throw new JsonException();
            slots = data;
        }
        catch (FileNotFoundException) { }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            Unreadable = true;
        }
    }

    internal bool Save(int width, int height)
    {
        int i = Free;
        if (i < 0 || width <= 0 || height <= 0) return false;
        return Change(s => s[i] = new WindowPreset(width, height));
    }

    internal bool SetWidth(int i, int width) => width > 0 && slots[i] is { Locked: false } preset &&
        Change(s => s[i] = preset with { Width = width });

    internal bool ToggleLock(int i) => slots[i] is WindowPreset p &&
        Change(s => s[i] = p with { Locked = !p.Locked });

    internal bool Delete(int i) => slots[i] is { Locked: false } && Change(s => s[i] = null);

    internal bool Swap(int i, int j) => i != j && slots[i] is { Locked: false } &&
        slots[j]?.Locked != true && Change(s => (s[i], s[j]) = (s[j], s[i]));

    private bool Change(Action<WindowPreset[]> edit)
    {
        if (Unreadable) return false;
        var next = (WindowPreset[])slots.Clone();
        edit(next);
        string temp = path + ".tmp";
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(next));
            File.Move(temp, path, true);
            slots = next;
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}

internal static class BalancedColumns
{
    internal static (int Columns, double Pitch, double Left) Measure(double width, double tile, double dpi, int previous = 0)
    {
        const double gap = 4;
        double pitch = Math.Ceiling(tile + gap);
        // At 120 DIP, five nominal slots plus 60 DIP fill a 722 DIP window.
        // Prefer a new column beyond this point, without squeezing very wide tiles too far.
        int wanted = (int)Math.Ceiling((width - tile / 2) / pitch);
        // Keep a newly gained column through small reverse movements of the resize handle.
        if (previous == wanted + 1 && width > wanted * pitch + tile / 2 - 8)
            wanted = previous;
        int fit = (int)Math.Floor((width - 8) / (pitch * 0.86));
        int columns = Math.Max(1, Math.Min(wanted, fit));
        double actual = Math.Min(pitch, Math.Floor((width - 8) * dpi / columns) / dpi);
        actual = Math.Max(gap + 1, actual);
        double left = Math.Max(0, Math.Floor((width - columns * actual + gap) * dpi / 2) / dpi);
        return (columns, actual, left);
    }
}
