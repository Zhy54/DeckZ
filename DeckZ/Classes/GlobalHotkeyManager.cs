using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace DeckZ.Classes;

internal sealed class GlobalHotkeyManager : IDisposable
{
    private const uint HotkeyMessage = 0x0312;
    private const uint DestroyMessage = 0x0082;
    private const uint NoRepeat = 0x4000;
    private const int DuplicateHotkey = 1409;
    private const int InvalidParameter = 87;
    private const int SubclassFailed = 1;
    private readonly IntPtr window;
    private readonly WindowSubclass callback;
    private readonly Dictionary<int, Action> bindings = new();
    private bool hooked;

    internal GlobalHotkeyManager(IntPtr window)
    {
        this.window = window;
        callback = Dispatch;
    }

    internal int Register(int id, string combination, Action action)
    {
        if (bindings.ContainsKey(id)) return DuplicateHotkey;
        if (!TryParse(combination, out uint modifiers, out uint key)) return InvalidParameter;
        if (!hooked)
        {
            hooked = SetWindowSubclass(window, callback, 1, 0);
            if (!hooked) return SubclassFailed;
        }

        if (!RegisterHotKey(window, id, modifiers, key))
        {
            int error = Marshal.GetLastWin32Error();
            if (bindings.Count == 0) Detach();
            return error == 0 ? SubclassFailed : error;
        }

        bindings.Add(id, action);
        return 0;
    }

    internal int Unregister(int id)
    {
        if (!bindings.ContainsKey(id)) return 0;
        if (!UnregisterHotKey(window, id))
        {
            int error = Marshal.GetLastWin32Error();
            return error == 0 ? SubclassFailed : error;
        }
        bindings.Remove(id);
        return 0;
    }

    private void Detach()
    {
        if (hooked && RemoveWindowSubclass(window, callback, 1))
            hooked = false;
    }

    public void Dispose()
    {
        foreach (int id in new List<int>(bindings.Keys)) Unregister(id);
        Detach();
    }

    private IntPtr Dispatch(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam, nuint id, nuint data)
    {
        if (message == DestroyMessage) Dispose();
        if (message == HotkeyMessage && bindings.TryGetValue(wParam.ToInt32(), out var invoke))
        {
            invoke();
            return IntPtr.Zero;
        }
        return DefSubclassProc(hwnd, message, wParam, lParam);
    }

    internal static bool TryParse(string combination, out uint modifiers, out uint key)
    {
        modifiers = NoRepeat;
        key = 0;
        if (string.IsNullOrWhiteSpace(combination)) return false;
        var parts = combination.Split('+', StringSplitOptions.TrimEntries);
        for (int i = 0; i < parts.Length - 1; i++)
        {
            uint modifier = parts[i].ToUpperInvariant() switch
            {
                "ALT" => 1,
                "CTRL" or "CONTROL" => 2,
                "SHIFT" => 4,
                "WIN" or "WINDOWS" => 8,
                _ => 0
            };
            if (modifier == 0 || (modifiers & modifier) != 0) return false;
            modifiers |= modifier;
        }

        string name = parts[^1].ToUpperInvariant();
        key = name switch
        {
            "SPACE" => 0x20,
            "TAB" => 0x09,
            "ENTER" or "RETURN" => 0x0D,
            "ESC" or "ESCAPE" => 0x1B,
            _ => 0
        };
        if (name.Length == 1 && name[0] is >= 'A' and <= 'Z') key = name[0];
        if (name.StartsWith('F') && int.TryParse(name[1..], out int number) && number is >= 1 and <= 12)
            key = (uint)(0x6F + number);
        uint mask = modifiers & ~NoRepeat;
        // Win by itself and combinations such as Win+S / Win+X stay with Windows.
        return key != 0 && key != 0x7B && mask != 0 && ((mask & 8) == 0 || mask == 9);
    }

    private delegate IntPtr WindowSubclass(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam, nuint id, nuint data);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hwnd, int id, uint modifiers, uint key);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hwnd, int id);
    [DllImport("comctl32.dll")]
    private static extern bool SetWindowSubclass(IntPtr hwnd, WindowSubclass procedure, nuint id, nuint data);
    [DllImport("comctl32.dll")]
    private static extern bool RemoveWindowSubclass(IntPtr hwnd, WindowSubclass procedure, nuint id);
    [DllImport("comctl32.dll")]
    private static extern IntPtr DefSubclassProc(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);
}
