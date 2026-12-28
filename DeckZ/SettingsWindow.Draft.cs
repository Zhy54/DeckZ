using DeckZ.Classes;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace DeckZ;

public sealed partial class SettingsWindow
{
    SettingsValues basis, draft;
    readonly Dictionary<string,PageChange> changes = new();
    bool loading, busy, asking, allowClose, disconnected;
    string pendingPicture, resultNote;
    bool Dirty => basis != draft || changes.Count != 0 || pendingPicture != null || invalid.Count != 0;

    void ResetDraft(LauncherState state)
    {
        if (state == null || state.Restart && basis != null) throw new IOException(T("Editor_Restart"));
        loading = true;
        try
        {
            if (LocalizationManager.GetCurrentLanguage() != state.Window.Language)
                LocalizationManager.ApplyLanguage(state.Window.Language);
            basis = draft = SettingsValues.From(state);
            pendingPicture = null;
            changes.Clear();
            invalid.Clear();
            LocalizeShell();
            for (int i = 0; i < pages.Length; i++)
                if (pages[i] != null) Populate(i);
            ErrorBar.IsOpen = false;
        }
        finally { loading = false; }
        UpdateStatus();
    }

    // Commands from the taskbar, batch editor, or launcher can refresh the snapshot
    // without granting permission to overwrite fields the user has been editing.
    void SyncExternal()
    {
        var state = ManagementClient.Current.State;
        if (state.Restart) { Restored(); return; }
        var current = SettingsValues.From(state);
        loading = true;
        try
        {
            if (draft.Options.MultiRow == basis.Options.MultiRow && current.Options.MultiRow != basis.Options.MultiRow)
            {
                basis = basis with { Options = basis.Options with { MultiRow = current.Options.MultiRow } };
                draft = draft with { Options = draft.Options with { MultiRow = current.Options.MultiRow } };
                if (pages[2] != null) MultiRowTabs.IsOn = current.Options.MultiRow;
            }
            if (draft.Window.Pin == basis.Window.Pin && current.Window.Pin != basis.Window.Pin)
            {
                basis = basis with { Window = basis.Window with { Pin = current.Window.Pin } };
                draft = draft with { Window = draft.Window with { Pin = current.Window.Pin } };
                if (pages[0] != null) AlwaysOnTopToggleSwitch.IsOn = current.Window.Pin;
            }
            if (draft.Home == basis.Home) { basis = basis with { Home = current.Home }; draft = draft with { Home = current.Home }; }
            if (pages[0] != null) FullscreenToggleSwitch.IsEnabled = !state.Local.SizeLocked || draft.Window.Fullscreen;
            if (changes.Keys.Any(id => !state.All.Any(p => p.Id == id && !p.Hidden && !p.Locked)) ||
                (draft.Home != basis.Home && draft.Home.Id != null && !state.All.Any(p => p.Id == draft.Home.Id)))
                Error(T("SettingsConflict"));
        }
        finally { loading = false; }
        UpdateStatus();
    }

    void ChangeWindow(WindowPreferences value)
    {
        if (loading) return;
        draft = draft with { Window = value };
        Changed();
    }

    void ChangeHome(HomePreferences value)
    {
        if (loading) return;
        draft = draft with { Home = value };
        Changed();
    }

    void EditOptions(EditorOptions value)
    {
        if (loading) return;
        var original = basis.Options;
        static bool? Flag(bool? old, bool? next) => (old ?? true) == (next ?? true) ? old : next;
        draft = draft with { Options = value with
        {
            ShowAccount = Flag(original.ShowAccount,value.ShowAccount),
            ShowWindowsSettings = Flag(original.ShowWindowsSettings,value.ShowWindowsSettings),
            ShowPower = Flag(original.ShowPower,value.ShowPower),
            ShowSystemSearch = Flag(original.ShowSystemSearch,value.ShowSystemSearch)
        }};
        Changed();
    }

    void ChangeSnap(SnapPreferences value)
    {
        if (loading) return;
        draft = draft with { Snap = value };
        Changed();
    }

    TabViewOptions GlobalDraft => draft.Options.GlobalTabView?.Normalize() ?? TabViewOptions.Default;
    PagePreferences OriginalPage(ManagedPage tab) => changes.TryGetValue(tab.Id, out var change)
        ? change.Before : new(tab.Info.Saved, tab.Info.Hide);
    PagePreferences PageValue(ManagedPage tab) => changes.TryGetValue(tab.Id, out var change)
        ? change.After : OriginalPage(tab);
    TabViewOptions ViewFor(ManagedPage tab) => tab == null ? GlobalDraft : PageValue(tab).View ?? GlobalDraft;
    IconGridOptions IconsFor(TabViewOptions view) => view.Icons ?? GlobalDraft.Icons ?? ManagementClient.Current.State.GlobalIcons;
    bool CanEdit(ManagedPage tab) => ManagementClient.Current.CanSetTabView && (tab == null || !tab.Info.Locked && !tab.Info.Hidden);

    void ChangePage(ManagedPage tab, PagePreferences next)
    {
        if (loading || !CanEdit(tab)) return;
        var before = OriginalPage(tab);
        if (before == next) changes.Remove(tab.Id);
        else changes[tab.Id] = new(tab.Id, before, next);
        Changed();
    }

    void Changed()
    {
        resultNote = null;
        if (!disconnected) ErrorBar.IsOpen = false;
        UpdateStatus();
    }

    void UpdateStatus()
    {
        if (basis == null || closed) return;
        bool pending = Dirty;
        Status.Text = pending ? T("SettingsPending") : resultNote ?? "";
        Status.Visibility = ShowIf(Status.Text.Length > 0);
        Status.Margin = new Thickness(0,0,0,Grid.GetRow(Apply) == 1 ? 6 : 0);
        Apply.IsEnabled = pending && !busy && !disconnected && !UserSettingsClass.RestartPending;
        Reload.IsEnabled = !busy && !disconnected && !UserSettingsClass.RestartPending;
    }

    void Error(string text)
    {
        resultNote = null;
        ErrorBar.Message = text;
        ErrorBar.IsOpen = true;
    }

    void Apply_Click(object sender, RoutedEventArgs e) => ApplyDraft();
    bool ApplyDraft()
    {
        if (busy || disconnected || closed || asking) return false;
        CollectNumbers();
        if (invalid.Count > 0)
        {
            var first = invalid.First();
            Navigate(first.Value);
            first.Key.Focus(FocusState.Programmatic);
            first.Key.StartBringIntoView();
            Error(T("SettingsInvalid"));
            return false;
        }
        if (!Dirty) return true;
        busy = true;
        try
        {
            var edit = new SettingsChanges(basis, draft, changes.Values.ToArray(), pendingPicture);
            var reply = ManagementClient.Current.Call(new("applySettings", Settings:edit));
            ResetDraft(reply.State);
            resultNote = T("SettingsApplied");
            return true;
        }
        catch (Exception ex) { Error(ex.Message); return false; }
        finally { busy = false; UpdateStatus(); }
    }

    async void Reload_Click(object sender, RoutedEventArgs e)
    {
        if (busy || asking || disconnected) return;
        CollectNumbers();
        if (Dirty && !await ConfirmDiscard("SettingsReloadQuestion")) return;
        ReloadDraft();
    }

    bool ReloadDraft()
    {
        if (busy || disconnected || closed) return false;
        busy = true;
        try
        {
            var reply = ManagementClient.Current.Call(new("reloadSettings"));
            ResetDraft(reply.State);
            resultNote = T("SettingsReloaded");
            return true;
        }
        catch (Exception ex) { Error(ex.Message); return false; }
        finally { busy = false; UpdateStatus(); }
    }

    async Task<bool> ConfirmDiscard(string title)
    {
        if (asking || busy || closed) return false;
        asking = true;
        try
        {
            var dialog = new ContentDialog
            {
                XamlRoot = Container.XamlRoot, Title = T(title),
                Content = (title == "SettingsReloadQuestion" ? T("SettingsReloadSource") + "\n" : "") + T("SettingsDiscardNote"),
                PrimaryButtonText = T("SettingsDiscard"), CloseButtonText = T("SettingsContinue"),
                DefaultButton = ContentDialogButton.Close
            };
            return await dialog.ShowAsync() == ContentDialogResult.Primary;
        }
        catch (Exception ex) { Error(ex.Message); return false; }
        finally { asking = false; }
    }

    void ClosingSettings(AppWindow sender, AppWindowClosingEventArgs e)
    {
        if (allowClose) return;
        CollectNumbers();
        if (asking || busy || HasDialog()) { e.Cancel = true; return; }
        if (!Dirty) return;
        e.Cancel = true;
        DispatcherQueue.TryEnqueue(async () =>
        {
            if (!await ConfirmDiscard("SettingsCloseQuestion")) return;
            allowClose = true;
            Close();
        });
    }

    bool HasDialog() => Container.XamlRoot != null &&
        VisualTreeHelper.GetOpenPopupsForXamlRoot(Container.XamlRoot).Any(p => p.Child is ContentDialog);

    internal async Task<bool> CanQuit()
    {
        if (asking || busy || HasDialog()) return false;
        CollectNumbers();
        if (!Dirty) return true;
        Activate();
        return await ConfirmDiscard("SettingsQuitQuestion");
    }

    internal bool ProtectDraftOnDisconnect()
    {
        CollectNumbers();
        if (!Dirty) return false;
        disconnected = true;
        ErrorBar.IsClosable = false;
        Error(T("SettingsDisconnected"));
        UpdateStatus();
        return true;
    }

    bool CanRestore()
    {
        CollectNumbers();
        if (!Dirty) return !disconnected && !UserSettingsClass.RestartPending;
        Error(T("SettingsRestoreBlocked"));
        return false;
    }

    void Restored()
    {
        ErrorBar.IsClosable = false;
        Error(T("Editor_Restart"));
        Navigation.IsEnabled = false;
        UpdateStatus();
    }
}
