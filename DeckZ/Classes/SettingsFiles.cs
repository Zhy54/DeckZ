using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace DeckZ.Classes;

// The launcher is the only writer. This journal covers small preference documents,
// independent of ProfileStore's transaction for tab membership and item files.
internal static class SettingsFiles
{
    internal const string User = "userSettings.json", Options = "editor-options.json",
        Local = "localOptions.json", Tabs = "tabs.json";
    static readonly string[] known = { User, Options, Local, Tabs };
    static string Root => ProfileLocation.Current.Root;
    static string Marker => Path.Combine(Root, "pending-settings");
    internal static string Target(string name) => Path.Combine(ProfileLocation.Current.Settings, name);
    static readonly Dictionary<string, string> saved = new();

    static string Digest(string file)
    {
        try
        {
            using var stream = File.OpenRead(file);
            return Convert.ToHexString(SHA256.HashData(stream));
        }
        catch (FileNotFoundException) { return null; }
    }

    internal static void Track()
    {
        if (saved.Count != 0) return;
        foreach (string name in known)
        {
            try { saved[name] = Digest(Target(name)); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { saved[name] = "?"; }
        }
    }

    internal static void Written(string name, string json = null)
    {
        if (saved.Count == 0) return;
        if (json != null) saved[name] = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json)));
        else
        {
            try { saved[name] = Digest(Target(name)); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { saved[name] = "?"; }
        }
    }

    internal static bool Pending => File.Exists(Marker);

    // Never force the user to overwrite someone else's tab index in order to quit.
    internal static bool ExternalTabs
    {
        get
        {
            try { return saved.TryGetValue(Tabs, out string before) && before != Digest(Target(Tabs)); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
        }
    }

    internal static void Check(params string[] names)
    {
        if (File.Exists(Marker)) throw new IOException(LocalizationManager.GetString("SettingsRollbackError"));
        foreach (string name in names.Length == 0 ? known : names)
            if (saved.TryGetValue(name, out var previous) && Digest(Target(name)) != previous)
                throw new IOException(LocalizationManager.GetString("SettingsDiskConflict", name));
    }

    internal static void Recover()
    {
        if (!File.Exists(Marker)) return;
        string id = Guid.ParseExact(File.ReadAllText(Marker), "N").ToString("N");
        string dir = Path.Combine(Root, "settings-" + id);
        if (!Directory.Exists(dir)) throw new IOException("Missing settings journal.");
        foreach (string name in known.Reverse())
        {
            string original = Path.Combine(dir, name + ".original");
            // A remaining .next means this target has never been replaced.
            if (File.Exists(Path.Combine(dir, name + ".next"))) continue;
            if (File.Exists(original))
            {
                File.Copy(original, original + ".restore", true);
                File.Move(original + ".restore", Target(name), true);
            }
            else if (File.Exists(Path.Combine(dir, name + ".absent"))) File.Delete(Target(name));
        }
        File.Delete(Marker);
        Clean(dir);
    }

    static void Clean(string dir)
    {
        try { Directory.Delete(dir, true); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    internal static void Commit(Dictionary<string,string> documents)
    {
        if (documents.Count == 0) return;
        var names = documents.Keys.ToArray();
        if (names.Except(known).Any()) throw new InvalidDataException();
        Check(names);
        string id = Guid.NewGuid().ToString("N");
        string dir = Directory.CreateDirectory(Path.Combine(Root, "settings-" + id)).FullName;
        try
        {
            foreach (var (name, json) in documents)
            {
                File.WriteAllText(Path.Combine(dir, name + ".next"), json);
                if (File.Exists(Target(name))) File.Copy(Target(name), Path.Combine(dir, name + ".original"));
                else File.WriteAllText(Path.Combine(dir, name + ".absent"), "");
            }
            Check(names);
            File.WriteAllText(Path.Combine(dir, "id"), id);
            File.Move(Path.Combine(dir, "id"), Marker);
            try
            {
                foreach (var (name, json) in documents)
                {
                    string path = Target(name);
                    if (saved.TryGetValue(name, out var previous) && previous != Digest(path))
                        throw new IOException(LocalizationManager.GetString("SettingsDiskConflict", name));
                    File.Move(Path.Combine(dir, name + ".next"), path, true);
                    if (File.ReadAllText(path) != json) throw new IOException(name);
                }
                File.Delete(Marker);
            }
            catch
            {
                try { Recover(); }
                catch (Exception ex) { throw new IOException(LocalizationManager.GetString("SettingsRollbackError"), ex); }
                throw;
            }
            foreach (var (name, json) in documents) Written(name, json);
        }
        finally { if (!File.Exists(Marker) && Directory.Exists(dir)) Clean(dir); }
    }
}
