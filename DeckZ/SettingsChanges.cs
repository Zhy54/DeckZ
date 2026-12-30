using DeckZ.Classes;
using System;
using System.Collections.Generic;
using System.IO;

namespace DeckZ;

// The settings editor owns only these fields. Developer permissions, shortcut registrations,
// the batch editor's column widths and tab membership are never sent as preference changes.
internal sealed record WindowPreferences(bool Fullscreen, bool Hide, bool Taskbar, bool Pin, string Language);
internal sealed record SnapPreferences(bool Enabled, int Capture, int Release);
internal sealed record HomePreferences(string Id, bool Resume);
internal sealed record PagePreferences(TabViewOptions View, bool? Hide);
internal sealed record PageChange(string Id, PagePreferences Before, PagePreferences After);
internal sealed record SettingsValues(WindowPreferences Window, EditorOptions Options, SnapPreferences Snap, HomePreferences Home)
{
    internal static SettingsValues From(LauncherState state) => new(state.Window,
        state.Options with { ColumnWidths = null },
        new(state.Local.SnapGrid, state.Local.SnapCapture, state.Local.SnapRelease), new(state.Home, state.Resume));
}
internal sealed record SettingsChanges(SettingsValues Before, SettingsValues After, PageChange[] Pages, string Picture)
{
    internal static IOException Conflict() => new(LocalizationManager.GetString("SettingsConflict"));

    // Compare against the actual base, not the last revision received on the pipe.
    internal static T Merge<T>(T before, T after, T current)
    {
        var eq = EqualityComparer<T>.Default;
        if (eq.Equals(before, after)) return current;
        if (!eq.Equals(before, current) && !eq.Equals(after, current)) throw Conflict();
        return after;
    }

    internal WindowPreferences Window(WindowPreferences now)
    {
        var a = Before.Window;
        var b = After.Window;
        return new(Merge(a.Fullscreen,b.Fullscreen,now.Fullscreen),
            Merge(a.Hide,b.Hide,now.Hide), Merge(a.Taskbar,b.Taskbar,now.Taskbar),
            Merge(a.Pin,b.Pin,now.Pin), Merge(a.Language,b.Language,now.Language));
    }

    internal EditorOptions Options(EditorOptions now)
    {
        var a = Before.Options;
        var b = After.Options;
        return now with
        {
            Batch = Merge(a.Batch,b.Batch,now.Batch),
            Weekly = Merge(a.Weekly,b.Weekly,now.Weekly),
            Keep = Merge(a.Keep,b.Keep,now.Keep),
            Days = Merge(a.Days,b.Days,now.Days),
            MultiRow = Merge(a.MultiRow,b.MultiRow,now.MultiRow),
            WindowTitleSuffix = Merge(a.WindowTitleSuffix,b.WindowTitleSuffix,now.WindowTitleSuffix),
            AccountName = Merge(a.AccountName,b.AccountName,now.AccountName),
            AccountPicture = Merge(a.AccountPicture,b.AccountPicture,now.AccountPicture),
            ShowAccount = Merge(a.ShowAccount,b.ShowAccount,now.ShowAccount),
            ShowWindowsSettings = Merge(a.ShowWindowsSettings,b.ShowWindowsSettings,now.ShowWindowsSettings),
            ShowSystemSearch = Merge(a.ShowSystemSearch,b.ShowSystemSearch,now.ShowSystemSearch),
            HideAfterAccount = Merge(a.HideAfterAccount,b.HideAfterAccount,now.HideAfterAccount),
            HideAfterWindowsSettings = Merge(a.HideAfterWindowsSettings,b.HideAfterWindowsSettings,now.HideAfterWindowsSettings),
            HideAfterSystemSearch = Merge(a.HideAfterSystemSearch,b.HideAfterSystemSearch,now.HideAfterSystemSearch),
            ShowPower = Merge(a.ShowPower,b.ShowPower,now.ShowPower),
            PerTabSettingsEnabled = Merge(a.PerTabSettingsEnabled,b.PerTabSettingsEnabled,now.PerTabSettingsEnabled),
            GlobalTabView = Merge(a.GlobalTabView,b.GlobalTabView,now.GlobalTabView)
        };
    }

    internal LocalOptions Local(LocalOptions now)
    {
        var a = Before.Snap;
        var b = After.Snap;
        return now with
        {
            SnapGrid = Merge(a.Enabled,b.Enabled,now.SnapGrid),
            SnapCapture = Merge(a.Capture,b.Capture,now.SnapCapture),
            SnapRelease = Merge(a.Release,b.Release,now.SnapRelease)
        };
    }
}
