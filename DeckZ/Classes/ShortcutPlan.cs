using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using DeckZ.Classes;

namespace DeckZ.Hotkeys;

internal enum Destination { Launcher, WinX, Search }

internal sealed record ShortcutPlan(string Launcher, string WinX, string Search)
{
    internal static readonly ShortcutPlan Defaults = new("Win+Alt+Z", "Win+Alt+X", "Win+Alt+S");
    internal string this[Destination target] => target switch
    {
        Destination.Launcher => Launcher,
        Destination.WinX => WinX,
        _ => Search
    };

    internal static LaunchRequest Request(Destination target) => target switch
    {
        Destination.Launcher => LaunchRequest.Open,
        Destination.WinX => LaunchRequest.WinXIfEnabled,
        _ => throw new ArgumentOutOfRangeException(nameof(target))
    };

    // Read the legacy binding only from this trial's own profile.
    internal static ShortcutPlan Load(string profile)
    {
        var file = Path.Combine(profile, "shortcuts.json");
        if (File.Exists(file))
            return JsonSerializer.Deserialize<ShortcutPlan>(File.ReadAllText(file)) ?? Defaults;
        var settings = Path.Combine(profile, "UserCache");
        string legacy = Path.Combine(settings, "userSettings.json");
        string local = Path.Combine(settings, "localOptions.json");
        string launcher = Defaults.Launcher;
        string winX = Defaults.WinX;
        if (File.Exists(legacy))
        {
            using var json = JsonDocument.Parse(File.ReadAllText(legacy));
            if (json.RootElement.TryGetProperty("globalHotkey", out var key) && key.ValueKind == JsonValueKind.String)
            {
                launcher = key.GetString();
                if (launcher != Defaults.Launcher) winX = "Alt+X";
            }
        }
        if (File.Exists(local))
        {
            using var json = JsonDocument.Parse(File.ReadAllText(local));
            if (json.RootElement.TryGetProperty("WinXShortcut", out var enabled))
            {
                if (enabled.ValueKind == JsonValueKind.False) winX = "";
                if (enabled.ValueKind == JsonValueKind.True && launcher != Defaults.Launcher) winX = "Alt+X";
            }
        }
        return new(launcher, winX, Defaults.Search);
    }

    internal void Save(string profile)
    {
        Directory.CreateDirectory(profile);
        var path = Path.Combine(profile, "shortcuts.json");
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(this));
        File.Move(path + ".tmp", path, true);
    }
}

internal readonly record struct ShortcutFailure(Destination Target, int Code);

// Reserve new chords before releasing old ones. Existing registrations can be
// reassigned, including a swap between rows, without a second OS registration.
internal sealed class ShortcutBindings
{
    private sealed record Slot(int Id, Destination Target, uint Key);
    private readonly Func<int, string, Action, int> register;
    private readonly Func<int, int> unregister;
    private readonly Action<Destination, int> invoke;
    private Dictionary<(uint, uint), Slot> active = new();
    private int nextId = 100;
    internal bool Enabled(Destination target) => active.Values.Any(s => s.Target == target);

    internal ShortcutBindings(Func<int, string, Action, int> register, Func<int, int> unregister,
        Action<Destination, int> invoke)
    {
        this.register = register;
        this.unregister = unregister;
        this.invoke = invoke;
    }

    // At startup a single occupied key must not disable the other actions.
    // Omit failed rows for this session only. A user's edits remain all-or-nothing.
    internal List<ShortcutFailure> Restore(ShortcutPlan plan, bool winXVisible)
    {
        var errors = new List<ShortcutFailure>();
        while (Apply(plan, winXVisible, () => { }) is { } error)
        {
            errors.Add(error);
            plan = error.Target switch
            {
                Destination.Launcher => plan with { Launcher = "" },
                Destination.WinX => plan with { WinX = "" },
                _ => plan with { Search = "" }
            };
        }
        return errors;
    }

    internal ShortcutFailure? Apply(ShortcutPlan plan, bool winXVisible, Action save)
    {
        var wanted = new Dictionary<(uint, uint), Destination>();
        foreach (var target in Enum.GetValues<Destination>())
        {
            string chord = plan[target];
            if (string.IsNullOrEmpty(chord)) continue;
            if (!GlobalHotkeyManager.TryParse(chord, out uint modifiers, out uint key))
                return new(target, 87);
            if (!wanted.TryAdd((modifiers, key), target)) return new(target, 1409);
        }

        var next = new Dictionary<(uint, uint), Slot>();
        var staged = new List<int>();
        try
        {
            foreach (var (chord, target) in wanted)
            {
                if (target == Destination.WinX && !winXVisible) continue;
                if (active.TryGetValue(chord, out var current))
                {
                    next.Add(chord, current with { Target = target });
                    continue;
                }
                int id = nextId++;
                if (nextId > 0xBFFF) nextId = 100;
                int error = register(id, plan[target], () =>
                {
                    if (active.TryGetValue(chord, out var slot) && slot.Id == id)
                        invoke(slot.Target, (int)slot.Key);
                });
                if (error != 0) return new(target, error);
                staged.Add(id);
                next.Add(chord, new Slot(id, target, chord.Item2));
            }
            save();
            staged.Clear();
        }
        finally
        {
            foreach (int id in staged) Release(id);
        }
        var previous = active;
        active = next;
        foreach (var (chord, slot) in previous)
            if (!next.ContainsKey(chord)) Release(slot.Id);
        return null;
    }

    private void Release(int id)
    {
        int error = unregister(id);
        if (error != 0) throw new System.ComponentModel.Win32Exception(error);
    }
}
