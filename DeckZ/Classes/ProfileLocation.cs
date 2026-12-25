using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace DeckZ.Classes;

// An optional binding is local to the user and never travels with profile exports.
internal sealed record ProfileLocation(string Root, string Signal, bool IsTest, bool IsDefault)
{
    internal bool LauncherHotkeyAllowed => !IsTest;
    internal string Settings => Path.Combine(Root, "UserCache");
    internal const string TrialVersion = "1.0.2.3";
    internal static ProfileLocation Current { get; } = Resolve(
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DeckZ"),
        AppContext.BaseDirectory);

    internal static ProfileLocation Resolve(string local, string app)
    {
        const string signal = @"Local\Zhy54.DeckZ.Show";
        string location = Path.TrimEndingDirectorySeparator(Path.GetFullPath(app));
#if DECKZ_TRIAL
        // A copied inner app or missing marker must never open a personal profile.
        return new(Path.Combine(location, "TrialProfile"), signal + ".Beta1023.2." + TestId(location), true, false);
#else
        if (File.Exists(Path.Combine(location, "deckz-test-profile")))
        {
            string trialId = TestId(location);
            return new(Path.Combine(location, "TrialProfile"), signal + ".Trial." + trialId, true, false);
        }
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
        string id = TestId(location);
        return new(Path.Combine(local, "Tests", id), signal + ".Test." + id, true, false);
#endif
    }

    private static string TestId(string location) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(location.ToUpperInvariant())))[..16];
}
