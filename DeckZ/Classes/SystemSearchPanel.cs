using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace DeckZ.Classes;

internal enum SearchDispatch { Rejected, Sent, Confirmed }

internal static class SystemSearchPanel
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Key
    {
        internal ushort Code, Scan;
        internal uint Flags, Time;
        internal UIntPtr Extra;
    }

    // Native INPUT includes the larger MOUSEINPUT union member even for keyboard input.
    [StructLayout(LayoutKind.Explicit, Size = 40)]
    private struct Input
    {
        [FieldOffset(0)] internal uint Type;
        [FieldOffset(8)] internal Key Keyboard;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, Input[] inputs, int size);
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out int pid);

    internal static async Task<SearchDispatch> OpenFromShortcutAsync(int trigger)
    {
        // The global shortcut can originate in another app. Wait for key-up without
        // activating DeckZ, and cancel if the user has moved to a different window.
        var foreground = GetForegroundWindow();
        for (int i = 0; i < 60 && (KeysHeld() || Down(trigger)); i++) await Task.Delay(25);
        if (foreground == IntPtr.Zero || foreground != GetForegroundWindow() || KeysHeld() || Down(trigger))
            return SearchDispatch.Rejected;
        return await SendSearchAsync(false);
    }

    internal static async Task<SearchDispatch> OpenAsync(bool confirmForeground)
    {
        // Wait briefly for the key that activated a focused button or menu to be released.
        for (int i = 0; i < 12 && KeysHeld(); i++) await Task.Delay(25);
        GetWindowThreadProcessId(GetForegroundWindow(), out int activeProcess);
        if (KeysHeld() || activeProcess != Environment.ProcessId) return SearchDispatch.Rejected;

        return await SendSearchAsync(confirmForeground);
    }

    private static async Task<SearchDispatch> SendSearchAsync(bool confirmForeground)
    {
        var keys = new[] { Stroke(0x5B, 1), Stroke(0x53, 0), Stroke(0x53, 2), Stroke(0x5B, 3) };
        int size = Marshal.SizeOf<Input>();
        uint sent = SendInput((uint)keys.Length, keys, size);
        if (sent != keys.Length)
        {
            if (sent == 2) SendInput(2, new[] { keys[2], keys[3] }, size);
            else if (sent is 1 or 3) SendInput(1, new[] { keys[3] }, size);
            // After S went down, Windows may already have opened the panel.
            return sent >= 2 ? SearchDispatch.Sent : SearchDispatch.Rejected;
        }
        if (!confirmForeground) return SearchDispatch.Sent;

        for (int i = 0; i < 30; i++)
        {
            await Task.Delay(75);
            GetWindowThreadProcessId(GetForegroundWindow(), out int pid);
            if (pid == 0) continue;
            try
            {
                using var foreground = Process.GetProcessById(pid);
                if (IsSearchHost(foreground.ProcessName)) return SearchDispatch.Confirmed;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException
                or System.ComponentModel.Win32Exception) { }
        }
        return SearchDispatch.Sent;
    }

    internal static bool IsSearchHost(string name) =>
        string.Equals(name, "SearchHost", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, "SearchApp", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(name, "SearchUI", StringComparison.OrdinalIgnoreCase);

    private static bool KeysHeld() =>
        Down(0x10) || Down(0x11) || Down(0x12) || Down(0x5B) || Down(0x5C) ||
        Down(0x53) || Down(0x0D) || Down(0x20);

    private static bool Down(int key) => GetAsyncKeyState(key) < 0;

    private static Input Stroke(ushort code, uint flags) =>
        new() { Type = 1, Keyboard = new Key { Code = code, Flags = flags } };
}
