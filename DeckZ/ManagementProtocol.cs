using System;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;
using DeckZ.Hotkeys;
using DeckZ.Classes;

namespace DeckZ;

// Only data crosses the process boundary. In particular, never marshal controls,
// decoded images, a writable profile path or a delegate to the editor.
internal record PageInfo(string Id, string Header, bool Hidden, bool Locked, bool IsWinX,
    TabViewOptions Saved, TabViewOptions View, IconGridOptions Icons, bool? Hide);
internal record RemovedInfo(string Id, string DisplayText);
internal record LauncherState(long Revision, PageInfo[] All, string[] Visible, string Current, string Home,
    bool Resume, bool Directory, bool Manage, bool ChangeView, bool WinX, bool ChangeWinX,
    string[] Presets, RemovedInfo[] Removed, EditorOptions Options, LocalOptions Local, Palette Palette,
    ShortcutPlan Keys, Destination[] Registered, IconGridOptions GlobalIcons, bool Restart, bool Dark,
    ulong WindowId, int X, int Y, int Width, int Height, WindowPreferences Window);
internal record ItemFields(string Name, string Link, string Args, string Note, string Path);
internal record GroupInfo(string Id, string Page, string DisplayText);
internal record BatchItem(int Key, string Page, string Group, ItemFields Data, string ExecutingPath,
    string PresetId, bool? HideAfterLaunch, bool Recent);
internal record BatchData(GroupInfo[] Groups, BatchItem[] Items);
internal record BatchChange(int Key, string Page, string Group, ItemFields Data, bool? Hide);
internal record ManageCommand(string Action, string Id = null, bool? Value = null, string Text = null,
    EditorOptions Options = null, EditorOptions Expected = null, LocalOptions Local = null,
    TabViewOptions View = null, Palette Palette = null, ShortcutPlan Keys = null, BatchChange[] Changes = null, SettingsChanges Settings = null, LocalOptions ExpectedLocal = null,
    int Serial = 0);
internal record ManageMessage(string Kind, LauncherState State = null, string Id = null, BatchData Batch = null,
    int? Locate = null, ItemFields Seed = null, ShortcutFailure? Failure = null, string Error = null,
    int Serial = 0);

internal static class ManagementProtocol
{
    internal const string Switch = "--management";
    internal static string PipeName(Guid token) => "DeckZ.Management." + token.ToString("N");
    [DllImport("kernel32.dll")] internal static extern bool GetNamedPipeClientProcessId(SafePipeHandle pipe, out uint id);
    [DllImport("kernel32.dll")] internal static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe, out uint id);

    // A length prefix also bounds allocations if either side receives a truncated message.
    const int Limit = 32 * 1024 * 1024;
    internal static async Task Write<T>(PipeStream pipe, T value, CancellationToken stop)
    {
        var payload = JsonSerializer.SerializeToUtf8Bytes(value);
        if (payload.Length > Limit) throw new InvalidDataException();
        await pipe.WriteAsync(BitConverter.GetBytes(payload.Length), stop).ConfigureAwait(false);
        await pipe.WriteAsync(payload, stop).ConfigureAwait(false);
    }
    internal static async Task<T> Read<T>(PipeStream pipe, CancellationToken stop) where T : class
    {
        byte[] size = new byte[4];
        await pipe.ReadExactlyAsync(size, stop).ConfigureAwait(false);
        int n = BitConverter.ToInt32(size);
        if (n <= 0 || n > Limit) throw new InvalidDataException();
        byte[] payload = new byte[n];
        await pipe.ReadExactlyAsync(payload, stop).ConfigureAwait(false);
        return JsonSerializer.Deserialize<T>(payload) ?? throw new InvalidDataException();
    }
}
