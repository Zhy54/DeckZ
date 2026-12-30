using DeckZ.Classes;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using Tab = Microsoft.UI.Xaml.Controls.TabViewItem;
using U = DeckZ.Classes.UserSettingsClass;

namespace DeckZ;

public sealed partial class MainWindow
{
    static WindowPreferences CurrentWindowPreferences() => new(U.UseFullscreen,
        U.MinimizeOnItemLaunch, U.KeepInTaskbar, U.AlwaysOnTop, LocalizationManager.GetCurrentLanguage());

    // Preserve the saved tab order, badges, item indices and free-form positions. A change to
    // the startup page or a per-tab view has no reason to serialize the item library.
    string MakeTabIndex(HomePreferences home, Dictionary<Tab,PagePreferences> changes)
    {
        SettingsFiles.Check(SettingsFiles.Tabs);
        string file = SettingsFiles.Target(SettingsFiles.Tabs);
        if (!File.Exists(file)) SaveAllTabs(true); // First use, no tab index on disk yet.
        var root = JsonNode.Parse(File.ReadAllText(file));
        var tabs = root?["tabs"]?.AsArray() ?? throw SettingsChanges.Conflict();
        if (tabs.Count != pageOrder.Count) throw SettingsChanges.Conflict();
        var ids = new HashSet<string>();
        for (int i = 0; i < tabs.Count; i++)
        {
            var row = tabs[i].AsObject();
            string id = row["id"]?.GetValue<string>();
            var tab = pageOrder[i];
            // Legacy profiles can lack stable IDs. Match the migration in LoadSavedTabs.
            if (string.IsNullOrWhiteSpace(id) || !ids.Add(id)) row["id"] = PageId(tab);
            else if (id != PageId(tab)) throw SettingsChanges.Conflict();
            if (!changes.TryGetValue(tab, out var prefs)) continue;
            if (prefs.View == null) row.Remove("view");
            else row["view"] = JsonSerializer.SerializeToNode(prefs.View);
            if (prefs.Hide == null) row.Remove("hideAfterLaunch");
            else row["hideAfterLaunch"] = prefs.Hide.Value;
        }
        if (home.Id == null) root.AsObject().Remove("homeTabId");
        else root["homeTabId"] = home.Id;
        root["resumeLastPage"] = home.Resume;
        return root.ToJsonString();
    }

    void ApplySettings(SettingsChanges edit)
    {
        if (edit?.Before == null || edit.After == null || edit.Pages == null || U.RestartPending) throw Busy();
        var oldWindow = CurrentWindowPreferences();
        var oldOptions = ProfileStore.Options;
        var oldLocal = LocalOptions.Current;
        var oldHome = new HomePreferences(HomeId, ResumeLastPage);
        var window = edit.Window(oldWindow);
        var options = edit.Options(oldOptions);
        var local = edit.Local(oldLocal);
        var home = SettingsChanges.Merge(edit.Before.Home, edit.After.Home, oldHome);
        bool viewsChanged = options.PerTabSettingsEnabled != oldOptions.PerTabSettingsEnabled ||
            options.GlobalTabView != oldOptions.GlobalTabView;
        if ((viewsChanged || edit.Pages.Length != 0) && !CanSetTabView) throw Busy();
        if (window.Fullscreen && !oldWindow.Fullscreen && local.SizeLocked) throw SettingsChanges.Conflict();
        if (!LocalizationManager.GetAvailableLanguages().Any(lang => lang.Code == window.Language)
            || options.WindowTitleSuffix?.Length > 80 || options.AccountName?.Length > 120
            || options.GlobalTabView?.Normalize() != options.GlobalTabView
            || (options.Keep != oldOptions.Keep && options.Keep is not (3 or 5 or 10 or 20))
            || (options.Days != oldOptions.Days && options.Days is not (1 or 7 or 14 or 30))
            || local.SnapCapture is < 5 or > 30 || local.SnapRelease > 45 || local.SnapRelease < local.SnapCapture + 5)
            throw new InvalidDataException(LocalizationManager.GetString("SettingsInvalid"));
        Tab target = book.Home;
        if (home != oldHome)
        {
            if (!CanManagePages) throw Busy();
            target = home.Id == null ? null : HomeChoices.SingleOrDefault(p => PageId(p) == home.Id)
                ?? throw SettingsChanges.Conflict();
        }
        var pages = new Dictionary<Tab,PagePreferences>();
        foreach (var change in edit.Pages)
        {
            var tab = Pages.SingleOrDefault(p => PageId(p) == change.Id);
            if (tab == null || Locked(tab)) throw SettingsChanges.Conflict();
            var previous = new PagePreferences(SavedView(tab), PageLaunchBehavior(tab));
            var next = new PagePreferences(
                SettingsChanges.Merge(change.Before.View, change.After.View, previous.View),
                SettingsChanges.Merge(change.Before.Hide, change.After.Hide, previous.Hide));
            if (next.View?.Normalize() != next.View) throw new InvalidDataException(LocalizationManager.GetString("SettingsInvalid"));
            if (previous != next) pages.Add(tab,next);
        }
        if (edit.Picture != null)
        {
            if (edit.Before.Options.AccountPicture != oldOptions.AccountPicture) throw SettingsChanges.Conflict();
            SettingsFiles.Check(SettingsFiles.Options);
            if (new FileInfo(edit.Picture).Length > 20 * 1024 * 1024)
                throw new IOException(LocalizationManager.GetString("EdgeInvalidPicture"));
        }
        var documents = new Dictionary<string,string>();
        if (window != oldWindow) documents.Add(SettingsFiles.User, U.SerializeSettings(window));
        if (local != oldLocal) documents.Add(SettingsFiles.Local, JsonSerializer.Serialize(local));
        if (home != oldHome || pages.Count > 0) documents.Add(SettingsFiles.Tabs, MakeTabIndex(home,pages));
        bool created = false;
        string picture = null;
        try
        {
            if (edit.Picture != null)
            {
                picture = ProfileStore.KeepIcon(edit.Picture, out created);
                options = options with { AccountPicture = Path.GetFileName(picture) };
            }
            if (options != oldOptions) documents.Add(SettingsFiles.Options, JsonSerializer.Serialize(options));
            SettingsFiles.Commit(documents);
        }
        catch
        {
            // A failed Apply must not add an unused account picture to the shared icon library.
            if (created && !SettingsFiles.Pending && oldOptions.AccountPicture != Path.GetFileName(picture))
            {
                try { File.Delete(picture); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            }
            throw;
        }

        // Apply the acknowledged values to the launcher's model only after every write succeeds.
        U.UseFullscreen = window.Fullscreen;
        U.MinimizeOnItemLaunch = window.Hide;
        U.KeepInTaskbar = window.Taskbar;
        U.AlwaysOnTop = window.Pin;
        ProfileStore.Receive(options);
        LocalOptions.Receive(local);
        book.Home = target;
        book.ResumeLastPage = home.Resume;
        foreach (var (tab, prefs) in pages)
        {
            tabViews.Remove(tab);
            if (prefs.View != null) tabViews.Add(tab, prefs.View);
            SetPageLaunchBehavior(tab,prefs.Hide);
        }
        if (oldWindow.Language != window.Language)
        {
            U.SetLanguage(window.Language);
            LocalizationManager.ApplyLanguage(window.Language);
        }
        if (viewsChanged || pages.Count > 0) RefreshTabView();
        if (oldOptions.MultiRow != options.MultiRow) UpdateTabLayout();
        if (oldOptions.WindowTitleSuffix != options.WindowTitleSuffix) UpdateWindowTitle();
        if (oldOptions.AccountName != options.AccountName || oldOptions.AccountPicture != options.AccountPicture)
            _ = RefreshEdgeAccountAsync();
        if (options != oldOptions) RefreshEdgeVisibility();
        if (window.Fullscreen != oldWindow.Fullscreen) UpdateUIFromSettings();
        else if (window.Pin != oldWindow.Pin) ApplyPinState();
        if (home != oldHome) PaintTabs();
    }
}
