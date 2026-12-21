using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace DeckZ.Classes;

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

    internal static async Task<bool> OpenAsync()
    {
        // Wait briefly for the key that activated a focused button or menu to be released.
        for (int i = 0; i < 12 && KeysHeld(); i++) await Task.Delay(25);
        if (KeysHeld()) return false;

        var keys = new[] { Stroke(0x5B, 0), Stroke(0x53, 0), Stroke(0x53, 2), Stroke(0x5B, 2) };
        if (SendInput((uint)keys.Length, keys, Marshal.SizeOf<Input>()) != keys.Length) return false;

        for (int i = 0; i < 30; i++)
        {
            await Task.Delay(75);
            GetWindowThreadProcessId(GetForegroundWindow(), out int pid);
            if (pid == 0) continue;
            try
            {
                using var foreground = Process.GetProcessById(pid);
                if (IsSearchHost(foreground.ProcessName)) return true;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException
                or System.ComponentModel.Win32Exception) { }
        }
        return false;
    }

    internal static bool IsSearchHost(string name) =>
        name is "SearchHost" or "SearchApp" or "SearchUI";

    private static bool KeysHeld() =>
        ((GetAsyncKeyState(0x10) | GetAsyncKeyState(0x11) | GetAsyncKeyState(0x12) |
          GetAsyncKeyState(0x5B) | GetAsyncKeyState(0x5C) | GetAsyncKeyState(0x53) |
          GetAsyncKeyState(0x0D) | GetAsyncKeyState(0x20)) & 0x8000) != 0;

    private static Input Stroke(ushort code, uint flags) =>
        new() { Type = 1, Keyboard = new Key { Code = code, Flags = flags } };
}
