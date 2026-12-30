using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using DeckZ.Classes;
using DeckZ.Controls.GridViewItems;
using DeckZ.Hotkeys;
using Microsoft.UI.Xaml;
using Tab = Microsoft.UI.Xaml.Controls.TabViewItem;
using U = DeckZ.Classes.UserSettingsClass;

namespace DeckZ;

public sealed partial class MainWindow
{
    // A live session owns neither the item list nor a second writable profile.
    // Only this dispatcher resolves identities and applies changes.
    ManagementSession preferences;
    Palette previewOrigin;
    long managerRevision;
    private bool BatchOpen => preferences?.BatchOpen == true;
    private static IOException Busy() => new(LocalizationManager.GetString("Editor_Busy"));
    private void EnsureIdle()
    {
        if (quitting || U.RestartPending || LoadingDialog.Visibility == Visibility.Visible ||
            transfer != null || draggedFreeItem != null || pagingDrag) throw Busy();
    }

    private LauncherState CaptureState()
    {
        var pages = pageOrder.Select(p => new PageInfo(PageId(p), p.Header?.ToString() ?? "",
            IsPageHidden(p), Locked(p), IsWinXPage(p), SavedView(p), EffectiveView(p), IconSettingsFor(p),
            PageLaunchBehavior(p))).ToArray();
        var removed = WinXRemoved.Select(x => new RemovedInfo(WinXItemIdentity.Ensure(x),
            x is GridViewTile t ? t.DisplayText : (x as GridViewTileGroup)?.DisplayText ?? "")).ToArray();
        return new(++managerRevision, pages, Pages.Select(PageId).ToArray(), CurrentPage == null ? null : PageId(CurrentPage),
            HomeId, ResumeLastPage, DirectoryVisible, CanManagePages, CanSetTabView, WinXVisible, CanChangeWinX,
            WinXPresets.Select(t => t.PresetId).ToArray(), removed, ProfileStore.Options, LocalOptions.Current,
            ThemeColors, CurrentShortcuts, Enum.GetValues<Destination>().Where(Registered).ToArray(),
            IconSettingsFor(null), U.RestartPending, Container.ActualTheme == ElementTheme.Dark, AppWindow.Id.Value,
            AppWindow.Position.X, AppWindow.Position.Y, AppWindow.Size.Width, AppWindow.Size.Height, CurrentWindowPreferences());
    }

    internal void RefreshManager(ManagementSession session)
    {
        if (preferences == session && !quitting && session.SettingsOpen)
            session.Post(new("refresh", CaptureState()));
    }

    void ShowManager(string target, Tab page = null, GridViewTile item = null, DraftSeed seed = null)
    {
        if (quitting) return;
        bool bulk = target == "batch";
        try
        {
            EnsureIdle();
            if (bulk && singleEditor != null) { singleEditor.Activate(); return; }
            if (bulk && !ShowingItems && !BatchOpen) throw Busy();
            BatchData data = null;
            if (bulk && !BatchOpen)
            {
                item?.GroupParent?.CloseForEdit();
                undoMove = null;
                SaveCurrentTabItems();
                data = BeginBatch();
            }
            int? locate = item == null ? null : BatchKey(item);
            var session = preferences ??= new ManagementSession(this);
            if (bulk)
            {
                session.BatchOpen = true;
                session.PendingBatch++;
                Guard();
            }
            else
            {
                session.SettingsOpen = true;
                session.PendingSettings++;
            }
            session.GrantForeground();
            session.Post(new(target, CaptureState(), page == null ? null : PageId(page), data, locate,
                seed == null ? null : new(seed.Name, seed.Link, seed.Args, seed.Note, seed.Path ?? "")));
        }
        catch (Exception e)
        {
            if (!BatchOpen) EndBatch();
            Notice(LocalizationManager.GetString("Editor_Settings"), e.Message);
        }
    }

    void EndSettings()
    {
        if (previewOrigin != null) { ApplyPalette(previewOrigin); previewOrigin = null; }
        if (!quitting && !U.RestartPending) PaintTabs();
    }

    internal void OnManagerDisconnected(ManagementSession session)
    {
        if (preferences != session) return;
        preferences = null;
        EndBatch();
        if (quitting) return;
        if (session.SettingsOpen) EndSettings();
        Guard();
        if (session.SettingsOpen || session.BatchOpen)
            Notice(LocalizationManager.GetString("Editor_Settings"), LocalizationManager.GetString("ManagerLost"));
    }

    internal void HandleManagement(ManagementSession session, ManageCommand c)
    {
        if (preferences != session || quitting) return;
        ShortcutFailure? failure = null;
        string error = null;
        bool done = false;
        bool state = true;
        string result = null;
        try
        {
            bool on = c.Value == true;
            Tab Target(bool includeHidden = false) =>
                (includeHidden ? pageOrder.AsEnumerable() : Pages).SingleOrDefault(t => PageId(t) == c.Id) ?? throw Busy();
            if (c.Action is not ("shown" or "closed" or "exit" or "check")) EnsureIdle();
            if (c.Action is "recover" or "directory" or "winx" or "preset" or "reset" or "restoreItem" or "backup" or "export")
                SettingsFiles.Check(SettingsFiles.Tabs);
            switch (c.Action)
            {
                case "shown":
                    if (on) session.PendingBatch--; else session.PendingSettings--;
                    state = false;
                    break;
                case "closed":
                    if (on)
                    {
                        session.BatchOpen = session.PendingBatch > 0;
                        if (!session.BatchOpen) { EndBatch(); Guard(); }
                    }
                    else
                    {
                        session.SettingsOpen = session.PendingSettings > 0;
                        if (!session.SettingsOpen) EndSettings();
                    }
                    done = !session.BatchOpen && !session.SettingsOpen;
                    if (done) preferences = null;
                    break;
                case "exit":
                    if (LoadingDialog.Visibility == Visibility.Visible) throw Busy();
                    if (!session.PreserveTabsOnExit || (!SettingsFiles.Pending && !SettingsFiles.ExternalTabs))
                        SaveAllTabs(true);
                    DispatcherQueue.TryEnqueue(() => ExitAfterBatch(true));
                    state = false;
                    break;
                case "check": break;
                case "reloadSettings":
                    SettingsFiles.Check();
                    break;
                case "applySettings":
                    ApplySettings(c.Settings);
                    break;
                case "batch": OpenBatch(); state = false; break;
                case "views": OpenSettings(true); state = false; break;
                case "save":
                    if (!session.BatchOpen) throw Busy();
                    SaveBatchChanges(c.Changes);
                    state = false;
                    break;
                case "options":
                    if (JsonSerializer.Serialize(c.Expected) != JsonSerializer.Serialize(ProfileStore.Options))
                        throw Busy();
                    ProfileStore.Change(c.Options ?? throw Busy());
                    break;
                case "powerMode":
                    TrialPower.Set(on);
                    break;
                case "local":
                    if (c.Local == null || c.ExpectedLocal == null) throw Busy();
                    var local = LocalOptions.Current;
                    if (local.Developer != c.ExpectedLocal.Developer || local.Bounds != c.ExpectedLocal.Bounds)
                        throw SettingsChanges.Conflict();
                    if (ProfileLocation.Current.IsTest && !c.Local.Developer && LocalOptions.Current.Developer)
                        TrialPower.Set(false);
                    if (!(local with { Developer = c.Local.Developer, Bounds = c.Local.Bounds && c.Local.Developer }).Store()) throw new IOException(LocalizationManager.GetString("LocalError"));
                    ShowTileBounds();
                    break;
                case "suffix": UpdateWindowTitle(); break;
                case "account": _ = RefreshEdgeAccountAsync(); break;
                case "edge": RefreshEdgeVisibility(); break;
                case "layout": SetTabLayout(on); break;
                case "refreshView": RefreshTabView(); break;
                case "view":
                    if (!CanSetTabView) throw Busy();
                    if (c.Id == null) SetGlobalView(c.View ?? throw Busy()); else SetTabView(Target(), c.View);
                    break;
                case "behavior":
                    if (!CanSetTabView) throw Busy();
                    var page = Target();
                    var previous = PageLaunchBehavior(page);
                    SetPageLaunchBehavior(page, c.Value);
                    try { SaveAllTabs(true); }
                    catch { SetPageLaunchBehavior(page, previous); throw; }
                    break;
                case "home":
                    if (!CanManagePages) throw Busy();
                    ChooseHome(c.Id == null ? null : Target(true), on);
                    break;
                case "directory":
                    if (!CanManagePages) throw Busy();
                    ToggleDirectory(on);
                    break;
                case "recover":
                    if (!CanManagePages) throw Busy();
                    RestorePage(Target(true));
                    break;
                case "winx":
                case "preset":
                case "reset":
                case "restoreItem":
                    if (!CanChangeWinX) throw Busy();
                    if (c.Action == "winx") SetWinXVisible(on);
                    if (c.Action == "preset") SetWinXCommand(WinXCommands.Presets.Single(p => p.Id == c.Id), on);
                    if (c.Action == "reset") ResetWinXItems();
                    if (c.Action == "restoreItem")
                        RestoreWinXItem(WinXRemoved.Single(t => WinXItemIdentity.Ensure(t) == c.Id));
                    break;
                case "keys": failure = SaveShortcuts(c.Keys ?? throw Busy()); break;
                case "protect":
                    if (!ProfileStore.List().Any(path => path + ".lock" == c.Text)) throw Busy();
                    if (File.Exists(c.Text)) File.Delete(c.Text); else File.WriteAllText(c.Text, "");
                    state = false;
                    break;
                case "backup": SaveAllTabs(true); ProfileStore.Backup("Manual"); break;
                case "export": SaveAllTabs(true); U.ExportSettings(c.Text); break;
                case "restore":
                    SettingsFiles.Check();
                    if (ProfileLocation.Current.IsTest) TrialPower.Set(false);
                    RestoreProfile(c.Text);
                    break;
                case "icon": result = ProfileStore.KeepIcon(c.Text); state = false; break;
                case "palette":
                    if (on) { c.Palette.Write(Palette.Active); previewOrigin = null; }
                    else previewOrigin ??= ThemeColors;
                    ApplyPalette(c.Palette);
                    if (!on && c.Id == "cancel") previewOrigin = null;
                    state = on;
                    break;
                case "language": LocalizationManager.ChangeLanguage(c.Text); break;
                case "preference": ChangePreference(c.Id, on); break;
                case "cache": IconHelpers.Cache.Choose(c.Text); break;
                default: throw Busy();
            }
        }
        catch (Exception ex) { error = ex.Message; }
        try
        {
            session.Post(new(done ? "finished" : "answer", state && !done ? CaptureState() : null,
                Id: result, Error: error, Failure: failure, Serial: c.Serial));
        }
        catch (Exception) { session.Stop(); }
    }

    private void ChangePreference(string id, bool on)
    {
        bool old;
        switch (id)
        {
            case "MinimizeOnItemLaunch": old = U.MinimizeOnItemLaunch; break;
            case "KeepInTaskbar": old = U.KeepInTaskbar; break;
            case "AlwaysOnTop": old = U.AlwaysOnTop; break;
            case "UseFullscreen": old = U.UseFullscreen; break;
            case "StartWithWindows": old = U.StartWithWindows; break;
            default: throw Busy();
        }
        void Set(bool value)
        {
            switch (id)
            {
                case "MinimizeOnItemLaunch": U.MinimizeOnItemLaunch = value; break;
                case "KeepInTaskbar": U.KeepInTaskbar = value; break;
                case "AlwaysOnTop": U.AlwaysOnTop = value; break;
                case "UseFullscreen": U.UseFullscreen = value; break;
                case "StartWithWindows": U.StartWithWindows = value; break;
            }
        }
        if (id == "StartWithWindows" && (ProfileLocation.Current.IsTest ||
            !StartupManager.UpdateStartupRegistration(on))) throw Busy();
        Set(on);
        try { U.WriteSettingsFile(); }
        catch
        {
            Set(old);
            if (id == "StartWithWindows") StartupManager.UpdateStartupRegistration(old);
            throw;
        }
    }
}
