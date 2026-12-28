using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using U = DeckZ.Classes.UserSettingsClass;

namespace DeckZ.Classes;

internal record EditorOptions(bool Batch = false, bool Weekly = true, int Keep = 5, int Days = 7, int[] ColumnWidths = null, bool MultiRow = false, string WindowTitleSuffix = "", string AccountName = null, string AccountPicture = null,
    bool? ShowAccount = null, bool? ShowWindowsSettings = null, bool? ShowSystemSearch = null,
    bool HideAfterAccount = false, bool HideAfterWindowsSettings = false, bool HideAfterSystemSearch = false, bool? ShowPower = null, bool PerTabSettingsEnabled = false, TabViewOptions GlobalTabView = null);
internal static class ProfileStore
{
    internal static string Root => ProfileLocation.Current.Root;
    static string Pending => Path.Combine(Root, "pending-save");
    static string FileName => Path.Combine(Root, "UserCache", "editor-options.json");
    internal static EditorOptions Options { get; private set; } = Read();
    internal static void Receive(EditorOptions snapshot) => Options = snapshot;
    static EditorOptions Read()
    {
        try { return JsonSerializer.Deserialize<EditorOptions>(File.ReadAllText(FileName)) ?? new(); }
        catch { return new(); }
    }
    internal static void Change(EditorOptions options)
    {
        if (U.RestartPending) return;
        SettingsFiles.Check(SettingsFiles.Options);
        File.WriteAllText(FileName+".new",JsonSerializer.Serialize(options));
        File.Move(FileName+".new", FileName,true);
        SettingsFiles.Written(SettingsFiles.Options);
        Options = options;
    }

    // The marker is removed only after both files and tab order are in place.
    internal static void Recover()
    {
        if (!File.Exists(Pending)) return;
        var id = Guid.ParseExact(File.ReadAllText(Pending),"N").ToString("N");
        var stage = Path.Combine(Root,id);
        string old = Path.Combine(stage,"original");
        if (Directory.Exists(old))
        {
            if (Directory.Exists(U.DataDir)) Directory.Move(U.DataDir,Path.Combine(stage,"uncommitted"));
            Directory.Move(old,U.DataDir);
        }
        var tabs = Path.Combine(stage,"before.json");
        if (File.Exists(tabs)) File.Copy(tabs,Path.Combine(U.SettingsDir,"tabs.json"),true);
        else if (File.Exists(Path.Combine(stage,"first"))) File.Delete(Path.Combine(U.SettingsDir,"tabs.json"));
        File.Delete(Pending);
    }

    internal static void Commit(Action serialize)
    {
        Recover();
        SettingsFiles.Check(SettingsFiles.Tabs);
        string id=Guid.NewGuid().ToString("N"), home=U.SettingsDir, files=U.DataDir;
        string stage=Path.Combine(Root,id), tabs=Path.Combine(home,"tabs.json");
        string next=Path.Combine(stage,"Files");
        Directory.CreateDirectory(next);
        try
        {
            try
            {
                U.SettingsDir=stage;
                U.DataDir=next;
                serialize();
            }
            finally { U.SettingsDir=home; U.DataDir=files; }
            if (File.Exists(tabs)) File.Copy(tabs,Path.Combine(stage,"before.json"));
            else File.WriteAllText(Path.Combine(stage,"first"),"");
            File.WriteAllText(Pending+".new",id);
            File.Move(Pending+".new",Pending);
            try
            {
                Directory.Move(files,Path.Combine(stage,"original"));
                Directory.Move(next,files);
                File.Move(Path.Combine(stage,"tabs.json"),tabs,true);
                File.Delete(Pending);
                SettingsFiles.Written(SettingsFiles.Tabs);
            }
            catch { Recover(); throw; }
        }
        finally
        {
            if (!File.Exists(Pending))
                try { Directory.Delete(stage,true); } catch (IOException) {} catch (UnauthorizedAccessException) {}
        }
    }

    // Only files explicitly chosen in an icon picker are copied into the managed library.
    internal static string KeepIcon(string path) => KeepIcon(path, out _);
    internal static string KeepIcon(string path, out bool created)
    {
        created = false;
        var ext=Path.GetExtension(path).ToLowerInvariant();
        if(ext is not (".ico" or ".jpg" or ".jpeg" or ".bmp" or ".png" or ".gif"))
            throw new InvalidDataException(LocalizationManager.GetString("Editor_IconFile"));
        using var input=File.OpenRead(path);
        var digest=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(input));
        string dir=Directory.CreateDirectory(Path.Combine(U.SettingsDir,"Icons")).FullName;
        string target=Path.Combine(dir,digest+ext);
        if(!File.Exists(target)){
            input.Position=0;
            using(var output=File.Create(target+".tmp"))input.CopyTo(output);
            File.Move(target+".tmp",target);
            created = true;
        }
        return target;
    }
    internal static string History => Directory.CreateDirectory(Path.Combine(Root,"Backups")).FullName;
    internal static string[] List(string kind="*") => Directory.GetFiles(History,kind+"-*.slauncherbackup")
        .OrderByDescending(File.GetLastWriteTimeUtc).ToArray();
    internal static void Backup(string kind, string protect=null)
    {
        if (U.RestartPending) throw new InvalidOperationException(LocalizationManager.GetString("Editor_Restart"));
        if (!File.Exists(Path.Combine(U.SettingsDir,"userSettings.json"))) U.WriteSettingsFile();
        var file = Path.Combine(History,kind+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fffffff")+".slauncherbackup");
        U.ExportSettings(file+".tmp");
        using (var zip=ZipFile.OpenRead(file+".tmp"))
        {
            if (zip.GetEntry("userSettings.json")==null || zip.GetEntry("tabs.json")==null)
                throw new InvalidDataException(LocalizationManager.GetString("Editor_InvalidBackup"));
            foreach(var entry in zip.Entries.Where(e=>e.FullName.EndsWith(".json")))
            {
                using var input=entry.Open();
                using var doc=JsonDocument.Parse(input);
            }
        }
        File.Move(file+".tmp",file);
        if (kind=="Manual") File.WriteAllText(file+".lock","");
        foreach(var old in List(kind).Where(f=>!File.Exists(f+".lock")).Skip(Math.Clamp(Options.Keep,1,50)))
            if (!string.Equals(old,protect,StringComparison.OrdinalIgnoreCase)) File.Delete(old);
    }
    internal static void Due(Action save)
    {
        if (!Options.Weekly || U.RestartPending) return;
        var latest=List("Scheduled").FirstOrDefault();
        if (latest!=null && DateTime.UtcNow-File.GetLastWriteTimeUtc(latest)<TimeSpan.FromDays(Options.Days)) return;
        // Preserve existing on-disk items, including any unavailable at startup.
        if (!File.Exists(Path.Combine(U.SettingsDir,"tabs.json"))) save();
        Backup("Scheduled");
    }
}
