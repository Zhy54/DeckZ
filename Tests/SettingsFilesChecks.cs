using DeckZ.Classes;

namespace DeckZ;
public sealed partial class MainWindow
{
    static void SettingsFilesChecks()
    {
        // Program.Main requires a fresh, isolated test root. No window or registry calls.
        string root = ProfileLocation.Current.Root;
        Directory.CreateDirectory(ProfileLocation.Current.Settings);
        string user = SettingsFiles.Target(SettingsFiles.User);
        string editor = SettingsFiles.Target(SettingsFiles.Options);
        File.WriteAllText(user, "{}");
        File.WriteAllText(editor, "{}");
        string marker = Path.Combine(root, "pending-settings");
        SettingsFiles.Track();
        var docs = new Dictionary<string,string> { [SettingsFiles.User] = "{\"keepInTaskbar\":true}", [SettingsFiles.Options] = "{\"Batch\":true}" };
        using (File.Open(editor,FileMode.Open,FileAccess.Read,FileShare.Read))
        {
            try { SettingsFiles.Commit(docs); throw new Exception("unexpected write"); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Check(File.ReadAllText(user)=="{}" && !File.Exists(marker),"second write failure rolls back first");
            }
        }
        File.WriteAllText(editor,"{ }");
        try { SettingsFiles.Commit(docs); throw new Exception("stale write"); }
        catch (IOException) { Check(File.ReadAllText(editor)=="{ }" && File.ReadAllText(user)=="{}","external edit preserved"); }
        File.WriteAllText(editor,"{}");
        SettingsFiles.Commit(docs);
        Check(docs.All(x => File.ReadAllText(SettingsFiles.Target(x.Key)) == x.Value), "retry succeeds");
        SettingsFiles.Check();
        string id = Guid.NewGuid().ToString("N");
        string stage = Directory.CreateDirectory(Path.Combine(root, "settings-" + id)).FullName;
        File.Copy(user,Path.Combine(stage, SettingsFiles.User+".original"));
        File.WriteAllText(user,"{}");
        File.WriteAllText(Path.Combine(stage, SettingsFiles.Options+".next"),"{}");
        File.WriteAllText(marker,id);
        Check(WinXAvailability.Check(root)==1,"pending settings block conditional launch");
        SettingsFiles.Recover();
        Check(!File.Exists(marker) && !Directory.Exists(stage) && docs.All(x=>File.ReadAllText(SettingsFiles.Target(x.Key))==x.Value),
            "recover interrupted two-file commit");
        string tabs = SettingsFiles.Target(SettingsFiles.Tabs);
        Check(!SettingsFiles.Pending && !SettingsFiles.ExternalTabs, "no exit conflict");
        File.WriteAllText(tabs, "{}");
        Check(SettingsFiles.ExternalTabs, "external tabs need explicit exit confirmation");
        SettingsFiles.Written(SettingsFiles.Tabs);
        Check(!SettingsFiles.ExternalTabs, "launcher writes do not require exit confirmation");
        foreach (var command in WinXCommands.Presets)
        {
            var original = WinXCommands.Artwork(command.Id);
            var small = WinXCommands.Artwork(command.Id,20);
            Check(original.UriSource == small.UriSource && original.DecodePixelWidth == 0 &&
                small.DecodePixelType == Microsoft.UI.Xaml.Media.Imaging.DecodePixelType.Logical &&
                small.DecodePixelWidth == 20, "Win+X setting icon size and original " + command.Id);
        }
        Check(!TrialPower.Live,"no power authorization");
        Console.WriteLine("PASS settings rollback, external file conflict, retry, interrupted transaction recovery");
    }
}
