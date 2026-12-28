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
