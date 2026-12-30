using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace DeckZ.Classes;

// An optional binding is local to the user and never travels with profile exports.
internal sealed record ProfileLocation(string Root, string Signal, bool IsTest, bool IsDefault)
{
    internal string Settings => Path.Combine(Root, "UserCache");
    internal const string TrialVersion = "1.0.2.4";
    internal static ProfileLocation Current { get; } = Resolve(
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DeckZ"),
        AppContext.BaseDirectory);

    internal static ProfileLocation Resolve(string local, string app)
    {
        const string signal = @"Local\Zhy54.DeckZ.Show";
        string location = Path.TrimEndingDirectorySeparator(Path.GetFullPath(app));
#if DECKZ_TRIAL
        // Keep the Window Shelf v1 wire namespace supported by Shelf 1.1.4 Beta 6.
        // Each installation is still isolated by its app directory hash.
        return new(Path.Combine(location, "TrialProfile"), signal + ".Beta1024.6." + TestId(location), true, false);
#else
        string root = WinXAvailability.ProfileRoot(local, location, out var suffix, out bool test);
        return new(root, signal + suffix, test, suffix.Length == 0);
#endif
    }

    private static string TestId(string location) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(location.ToUpperInvariant())))[..16];
}
