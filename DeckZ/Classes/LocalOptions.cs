using System;
using System.IO;
using System.Text.Json;

namespace DeckZ.Classes;

internal sealed record LocalOptions(bool SizeLocked = false, bool Developer = false, bool Bounds = false, bool SnapGrid = false,
    int SnapCapture = 15, int SnapRelease = 30, bool? WinXShortcut = null)
{
    private static string FileName => Path.Combine(UserSettingsClass.SettingsDir, "localOptions.json");
    internal static LocalOptions Current { get; private set; } = Read();
    internal static void Receive(LocalOptions snapshot) => Current = snapshot;
    private static LocalOptions Read()
    {
        try
        {
            var o = JsonSerializer.Deserialize<LocalOptions>(File.ReadAllText(FileName)) ?? new();
            return o.SnapCapture is >= 5 and <= 30 && o.SnapRelease >= o.SnapCapture + 5 && o.SnapRelease <= 45
                ? o : o with { SnapCapture = 15, SnapRelease = 30 };
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { return new(); }
    }

    internal bool Store()
    {
        try
        {
            SettingsFiles.Check(SettingsFiles.Local);
            File.WriteAllText(FileName + ".tmp", JsonSerializer.Serialize(this));
            File.Move(FileName + ".tmp", FileName, true);
            SettingsFiles.Written(SettingsFiles.Local);
            Current = this;
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }
}

// The machine-specific cache path is never taken from an imported settings archive.
internal sealed class IconCacheLocation
{
    private const string Marker = ".deckz-icons";
    private readonly string preference, original;
    internal string DirectoryPath { get; private set; }
    internal bool Custom => !string.Equals(DirectoryPath, original, StringComparison.OrdinalIgnoreCase);

    internal IconCacheLocation(string settings)
    {
        original = Path.Combine(settings, "FaviconCache");
        preference = Path.Combine(Path.GetDirectoryName(settings), "icon-cache-path.txt");
        DirectoryPath = original;
        if (ProfileLocation.Current.IsTest) return;
        try
        {
            var saved = File.ReadAllText(preference);
            if (Path.IsPathFullyQualified(saved) && Path.GetFileName(saved) == "DeckZ.FaviconCache"
                && Owned(saved)) DirectoryPath = saved;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { }
    }

    private static bool Owned(string path) => Directory.Exists(path) &&
        !File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint) &&
        File.Exists(Path.Combine(path, Marker));

    internal void Reload() => DirectoryPath = new IconCacheLocation(UserSettingsClass.SettingsDir).DirectoryPath;

    internal void Choose(string parent)
    {
        string next = original;
        if (parent != null)
        {
            if (!Directory.Exists(parent)) throw new DirectoryNotFoundException();
            next = Path.Combine(Path.GetFullPath(parent), "DeckZ.FaviconCache");
            if (Directory.Exists(next) && !Owned(next)) throw new IOException();
            Directory.CreateDirectory(next);
            if (!Owned(next))
            {
                using var marker = File.Open(Path.Combine(next, Marker), FileMode.CreateNew, FileAccess.Write);
            }
        }
        else Directory.CreateDirectory(original);
        if (string.Equals(next, DirectoryPath, StringComparison.OrdinalIgnoreCase)) return;
        using (var probe = new FileStream(Path.Combine(next, Path.GetRandomFileName()), FileMode.CreateNew,
            FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose)) { }
        foreach (var file in Icons())
        {
            string destination = Path.Combine(next, file.Name);
            if (!File.Exists(destination)) file.CopyTo(destination, false);
        }
        File.WriteAllText(preference + ".tmp", parent == null ? "" : next);
        File.Move(preference + ".tmp", preference, true);
        DirectoryPath = next;
    }

    internal System.Collections.Generic.IEnumerable<FileInfo> Icons()
    {
        var directory = new DirectoryInfo(DirectoryPath);
        if (!directory.Exists || directory.Attributes.HasFlag(FileAttributes.ReparsePoint) ||
            (Custom && !Owned(DirectoryPath))) yield break;
        foreach (var file in directory.EnumerateFiles("*.png", SearchOption.TopDirectoryOnly))
            if (!file.Attributes.HasFlag(FileAttributes.ReparsePoint)) yield return file;
    }

    internal void Clear()
    {
        foreach (var file in Icons()) file.Delete();
    }
}
