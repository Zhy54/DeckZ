using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using DeckZ.Controls.GridViewItems;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;

namespace DeckZ.Classes;

internal static class WinXItemIdentity
{
    private sealed record Identity(string Value);
    private static readonly ConditionalWeakTable<UserControl, Identity> Ids = new();

    internal static string Read(UserControl item) => item is GridViewTile tile ? tile.ItemId : Ids.TryGetValue(item, out var id) ? id.Value : null;
    internal static string Ensure(UserControl item) =>
        item is GridViewTile tile ? tile.ItemId : Ids.GetValue(item, _ => new(Guid.NewGuid().ToString("N"))).Value;

    internal static void Restore(UserControl item, string id)
    {
        if (!string.IsNullOrWhiteSpace(id)) Ids.Add(item, new(id));
    }
}

internal sealed record WinXCommand(string Id, string Target, string Argument = "", string Action = null)
{
    internal string Label => LocalizationManager.GetString("WinX" + Id);

    internal GridViewTile CreateTile()
    {
        var tile = new GridViewTile
        {
            DisplayText = Label,
            ExecutingPath = Target,
            Link = Target,
            ExecutingArguments = Argument,
            Description = "",
            CustomImagePath = "",
            PresetId = Id,
            SystemAction = Action,
            Size = UserSettingsClass.GridScale
        };
        WinXCommands.UseDefaultImage(tile);
        return tile;
    }
}

internal static class WinXCommands
{
    private static string SystemPath(string name) => Path.Combine(Environment.SystemDirectory, name);
    private static string Quote(string path) => '"' + path + '"';

    internal static readonly WinXCommand[] Presets =
    [
        new("Installed", "ms-settings:appsfeatures"),
        new("Battery", "ms-settings:powersleep"),
        new("AboutPc", "ms-settings:about"),
        new("Network", "ms-settings:network"),
        new("Devices", SystemPath("mmc.exe"), Argument: Quote(SystemPath("devmgmt.msc"))),
        new("Disks", SystemPath("mmc.exe"), Argument: Quote(SystemPath("diskmgmt.msc"))),
        new("Computer", SystemPath("mmc.exe"), Argument: Quote(SystemPath("compmgmt.msc"))),
        new("Events", SystemPath("mmc.exe"), Argument: Quote(SystemPath("eventvwr.msc"))),
        new("Tasks", SystemPath("mmc.exe"), Argument: Quote(SystemPath("taskschd.msc"))),
        new("Services", SystemPath("mmc.exe"), Argument: Quote(SystemPath("services.msc"))),
        new("Terminal", "wt.exe"),
        new("TerminalAdmin", "wt.exe", Action: "elevated"),
        new("TaskManager", "taskmgr.exe"),
        new("Settings", "ms-settings:"),
        new("Explorer", "explorer.exe"),
        new("Search", "search-ms:", Action: "SearchPanel"),
        new("Run", "explorer.exe", Action: "FileRun"),
        new("Desktop", "explorer.exe", Action: "ToggleDesktop"),
        new("Control", "control.exe"),
        new("Resources", "resmon.exe"),
        new("Performance", "perfmon.exe"),
        new("Environment", "rundll32.exe", Argument: "sysdm.cpl,EditEnvironmentVariables"),
        new("Update", "ms-settings:windowsupdate"),
    ];

    internal static BitmapImage Artwork(string id, int logicalWidth = 0)
    {
        // Persisted preset names are data, never arbitrary relative paths.
        var path = id == "WinX" || Array.Exists(Presets, command => command.Id == id)
            ? "WinX/" + id : "icon";
        var uri = new Uri($"ms-appx:///Resources/{path}.png");
        if (logicalWidth <= 0) return new BitmapImage(uri);
        // Set the requested logical size before the decoder sees the source.
        return new BitmapImage { DecodePixelType = DecodePixelType.Logical, DecodePixelWidth = logicalWidth, UriSource = uri };
    }

    internal static void UseDefaultImage(GridViewTile tile) =>
        tile.ImageSource = Artwork(tile.PresetId);

    internal static bool TryInvoke(string action)
    {
        if (action is not ("FileRun" or "ToggleDesktop")) return false;
        var type = Type.GetTypeFromProgID("Shell.Application", throwOnError: true);
        object shell = Activator.CreateInstance(type);
        try
        {
            type.InvokeMember(action, System.Reflection.BindingFlags.InvokeMethod, null, shell, null);
            return true;
        }
        finally
        {
            if (Marshal.IsComObject(shell)) Marshal.ReleaseComObject(shell);
        }
    }
}
