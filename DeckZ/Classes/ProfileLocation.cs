using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace DeckZ.Classes;

// An optional binding is local to the user and never travels with profile exports.
internal sealed record ProfileLocation(string Root, string Signal, bool IsTest, bool IsDefault)
{
    internal string Settings => Path.Combine(Root, "UserCache");
    internal const string TrialVersion = "1.0.2.2 Beta 3";
    internal static ProfileLocation Current { get; } = ResolveTrial(AppContext.BaseDirectory);

    internal static ProfileLocation ResolveTrial(string app)
    {
        var location = Path.TrimEndingDirectorySeparator(Path.GetFullPath(app));
        var root = Path.Combine(location, "TrialProfile-1.0.2.2-beta.3");
        var id = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(root.ToUpperInvariant())))[..16];
        return new(root, @"Local\Zhy54.DeckZ.Show.Beta3." + id, true, false);
    }

    internal static ProfileLocation Resolve(string local, string app)
    {
        const string signal = @"Local\Zhy54.DeckZ.Show";
        string location = Path.TrimEndingDirectorySeparator(Path.GetFullPath(app));
        string[] binding;
        try { binding = File.ReadAllLines(Path.Combine(local, "profile-binding.txt")); }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return new(local, signal, false, true);
        }
        if (binding.Length != 2 || !Path.IsPathFullyQualified(binding[0]) || !Path.IsPathFullyQualified(binding[1]))
            throw new InvalidDataException("Invalid DeckZ profile binding.");
        if (location.Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(binding[0])), StringComparison.OrdinalIgnoreCase))
        {
            string root = Path.GetFullPath(binding[1]);
            if (!File.Exists(Path.Combine(root, "UserCache", "userSettings.json")))
                throw new IOException("DeckZ profile unavailable: " + root);
            return new(root, signal + ".Personal", false, false);
        }
        // On machines with a binding, keep other installation directories isolated.
        string id = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(location.ToUpperInvariant())))[..16];
        return new(Path.Combine(local, "Tests", id), signal + ".Test." + id, true, false);
    }
}
