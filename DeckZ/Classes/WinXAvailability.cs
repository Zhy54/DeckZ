// Shared with the .NET Framework outer launcher. Read only the committed page
// metadata before creating a child process or connecting to an existing one.
using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace DeckZ.Classes
{
    internal static class WinXAvailability
    {
        internal const int Disabled = 3;
        internal const string ConditionalShow = "--show-winx-if-enabled";
        internal const string Home = "--show-home";

        [DataContract]
        private sealed class Index
        {
            [DataMember(Name = "tabs")] internal Page[] Tabs { get; set; }
        }
        [DataContract]
        private sealed class Page
        {
            [DataMember(Name = "id")] internal string Id { get; set; }
            [DataMember(Name = "hidden")] internal bool Hidden { get; set; }
        }

        // Shared by the .NET Framework bootstrapper and the .NET 8 application.
        internal static string ProfileRoot(string local, string location, out string suffix, out bool test)
        {
            suffix = "";
            test = false;
            if (File.Exists(Path.Combine(location, "deckz-test-profile")))
            {
                test = true;
                suffix = ".Trial." + PathKey(location);
                return Path.Combine(location, "TrialProfile");
            }
            string[] binding;
            try { binding = File.ReadAllLines(Path.Combine(local, "profile-binding.txt")); }
            catch (FileNotFoundException) { return local; }
            catch (DirectoryNotFoundException) { return local; }
            if (binding.Length != 2 || !Absolute(binding[0]) || !Absolute(binding[1]))
                throw new InvalidDataException("Invalid DeckZ profile binding.");
            if (location.Equals(Path.GetFullPath(binding[0]).TrimEnd('\\','/'), StringComparison.OrdinalIgnoreCase))
            {
                string root = Path.GetFullPath(binding[1]);
                if (!File.Exists(Path.Combine(root, "UserCache", "userSettings.json")))
                    throw new IOException("DeckZ profile unavailable: " + root);
                suffix = ".Personal";
                return root;
            }
            test = true;
            string id = PathKey(location);
            suffix = ".Test." + id;
            return Path.Combine(local, "Tests", id);
        }

        private static bool Absolute(string path)
        {
            return path.StartsWith(@"\\", StringComparison.Ordinal) ||
                (path.Length >= 3 && path[1] == ':' && (path[2] == '\\' || path[2] == '/') && Path.IsPathRooted(path));
        }

        private static string PathKey(string location)
        {
            using (var hash = System.Security.Cryptography.SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(location.ToUpperInvariant())), 0, 8).Replace("-", "");
        }

        internal static int Check(string profile)
        {
            try
            {
                string pending = Path.Combine(profile, "pending-save");
                if (File.Exists(pending) || File.Exists(Path.Combine(profile, "pending-settings"))) return 1;
                string path = Path.Combine(profile, "UserCache", "tabs.json");
                string json;
                using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
                using (var reader = new StreamReader(file, new UTF8Encoding(false, true), true))
                    json = reader.ReadToEnd();
                using (var input = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                {
                    var data = (Index)new DataContractJsonSerializer(typeof(Index)).ReadObject(input);
                    if (data == null || data.Tabs == null) return 1;
                    bool found = false;
                    foreach (var page in data.Tabs)
                    {
                        if (page == null || page.Id != "deckz-winx") continue;
                        if (page.Hidden) return Disabled;
                        if (found) return 1;
                        found = true;
                    }
                    if (File.Exists(pending) || File.Exists(Path.Combine(profile, "pending-settings"))) return 1;
                    return found ? 0 : Disabled;
                }
            }
            catch (FileNotFoundException) { return Disabled; }
            catch (DirectoryNotFoundException) { return Disabled; }
            catch (Exception) { return 1; }
        }
    }
}
