using DeckZ.Classes;
using DeckZ.Hotkeys;
using Microsoft.UI.Xaml.Controls;
using U = DeckZ.Classes.UserSettingsClass;

namespace DeckZ;

public sealed partial class MainWindow
{
    private static void ShortcutChecks()
    {
        Check(ShortcutPlan.Request(Destination.Launcher) == LaunchRequest.Open &&
            Activation.Parse(new[]{"app","--open"}) == LaunchRequest.Open, "normal shortcut command");
        Check(ShortcutPlan.Request(Destination.WinX) == LaunchRequest.WinXIfEnabled, "conditional WinX command");
        foreach (var name in new[] { "Win", "Win+Alt", "Win+S", "Win+X", "Win+Z", "S", "Win+Alt+F12",
            "Alt+Alt+Z", "Ctrl+Win+S", "Win+Alt+Ctrl+X", "Ctrl+None", "", null })
            Check(!GlobalHotkeyManager.TryParse(name, out _, out _), "reject " + name);
        Check(GlobalHotkeyManager.TryParse("Alt+Space", out uint alt, out uint space) &&
            alt == 0x4001 && space == 32, "Alt+Space with no repeat");
        foreach (char letter in "SZX")
            Check(GlobalHotkeyManager.TryParse("Win+Alt+" + letter, out uint mask, out uint key)
                && mask == 0x4009 && key == letter, "MOD_WIN + MOD_ALT + NOREPEAT " + letter);

        var folder = Path.Combine(AppContext.BaseDirectory, "key-profile");
        var cache = Directory.CreateDirectory(Path.Combine(folder, "UserCache")).FullName;
        Check(ShortcutPlan.Load(folder) == ShortcutPlan.Defaults, "fresh defaults");
        File.WriteAllText(Path.Combine(cache,"userSettings.json"), """{"globalHotkey":"Alt+F1"}""");
        Check(ShortcutPlan.Load(folder) == new ShortcutPlan("Alt+F1","Alt+X","Win+Alt+S"), "legacy personalized");
        File.WriteAllText(Path.Combine(cache,"localOptions.json"), """{"WinXShortcut":false}""");
        Check(ShortcutPlan.Load(folder).WinX == "", "respect disabled old WinX shortcut");
        File.WriteAllText(Path.Combine(cache,"userSettings.json"), """{"globalHotkey":"Alt+Z"}""");
        Check(ShortcutPlan.Load(folder).Launcher == "Alt+Z", "legacy Alt+Z");
        var plan = ShortcutPlan.Defaults;
        plan.Save(folder);
        Check(ShortcutPlan.Load(folder) == plan, "persisted new selection wins");

        var live = new Dictionary<int, (string Chord, Action Fire)>();
        string occupied = null;
        int registrations = 0;
        var received = new List<(Destination Target, int Key)>();
        int Register(int id, string chord, Action fire)
        {
            registrations++;
            if (chord == occupied || live.Values.Any(pair => pair.Chord == chord)) return 1409;
            live.Add(id, (chord, fire));
            return 0;
        }
        var manager = new ShortcutBindings(Register, id => live.Remove(id) ? 0 : 1419,
            (target, key) => received.Add((target, key)));
        int saves = 0;
        ShortcutFailure? Apply(ShortcutPlan next, bool visible = true) => manager.Apply(next, visible, () => saves++);
        Check(Apply(plan) == null && live.Count == 3, "all bound");
        foreach (var pair in live.Values) pair.Fire();
        Check(received.SequenceEqual(new[]{(Destination.Launcher, (int)'Z'), (Destination.WinX, (int)'X'),
            (Destination.Search, (int)'S')}), "three independent destinations");
        Check(Apply(plan with { Launcher="alt+win+x" })?.Code == 1409 && registrations == 3, "duplicate alias");
        Check(Apply(plan with { Search="Win+S" })?.Code == 87 && registrations == 3, "native key never registered");
        occupied = "Ctrl+Alt+S";
        var edit = plan with { Launcher="Alt+F1", Search=occupied };
        Check(Apply(edit)?.Code == 1409 && saves == 1 && live.Count == 3 &&
            live.Values.All(pair => pair.Chord.StartsWith("Win+Alt+")), "occupied rolls back staged keys");
        occupied = null;
        try { manager.Apply(edit, true, () => throw new IOException("injected")); }
        catch (IOException) { }
        Check(live.Count == 3 && live.Values.All(pair => pair.Chord.StartsWith("Win+Alt+")), "failed save rollback");
        Check(Apply(edit) == null && live.Count == 3, "retry after release");
        var old = live.Values.Single(x => x.Chord == "Alt+F1").Fire;
        Check(Apply(plan) == null && live.Count == 3, "reset");
        old();
        Check(received.Count == 3, "obsolete callback ignored");
        Check(Apply(plan with { Launcher=plan.WinX, WinX=plan.Launcher }) == null, "swap");
        live.Values.Single(x => x.Chord == plan.WinX).Fire();
        Check(received.Last() == (Destination.Launcher, (int)'X'), "swapped dispatch");
        Check(Apply(plan, false) == null && live.Count == 2 && !manager.Enabled(Destination.WinX), "hidden WinX releases");
        Check(Apply(plan) == null && live.Count == 3, "restored WinX rebinds");
        Check(Apply(new("","","")) == null && live.Count == 0, "disable all");

        occupied = plan.WinX;
        var failures = manager.Restore(plan, true);
        Check(failures.SequenceEqual(new[]{new ShortcutFailure(Destination.WinX,1409)}) &&
            live.Count == 2 && manager.Enabled(Destination.Launcher) && manager.Enabled(Destination.Search),
            "startup conflict leaves unrelated shortcuts active");
        Check(manager.Restore(plan with { Launcher="Win+Alt", Search="Alt+Space" },true).Count == 2 &&
            live.Count == 1 && live.Values.Single().Chord == "Alt+Space", "partial restore with multiple failures");
        live.Values.Single().Fire();
        Check(received.Last() == (Destination.Search, 32), "space routed as trigger");
        occupied = null;
        Check(manager.Restore(plan,true).Count == 0 && live.Count == 3, "startup retry");
        Check(manager.Restore(plan,false).Count == 0 && live.Count == 2, "hidden shortcut released on change");
        Check(Apply(new("","","")) == null && live.Count == 0, "disable after restore");

        var w = App.MainWindow = new MainWindow();
        w.InitializeTabs();
        var first = w.CurrentPage;
        w.MainTabView_AddTabButtonClick(null,null);
        var second = w.CurrentPage;
        var refreshes = w.shortcutRefreshes;
        w.SetWinXVisible(true);
        Check(w.shortcutRefreshes == refreshes + 1, "show refreshes shortcut bindings");
        w.SetWinXVisible(false);
        Check(w.shortcutRefreshes == refreshes + 2, "hide refreshes shortcut bindings");
        w.SetWinXVisible(true);
        w.MoveWinXPages(w.winXPage, first);
        var open = LaunchRequest.Open;
        var tools = LaunchRequest.WinXIfEnabled;
        w.RequestShow(tools);
        w.RequestShow(open);
        w.RequestShow(w.launchQueue.Loaded().Value);
        Check(w.CurrentPage == first, "last explicit opening request wins while loading");
        w.RequestShow(tools);
        Check(w.CurrentPage == w.winXPage, "tools override default");
        w.RequestShow(open);
        w.RequestShow(open);
        Check(w.CurrentPage == first && w.shown == 4, "foreground repeat always shows first page");
        w.ChooseHome(second);
        string preferred = w.HomeId;
        w.RequestShow(tools);
        w.RequestShow(LaunchRequest.Default);
        Check(w.CurrentPage == second, "ordinary launch uses stable target");
        w.SelectTab(first);
        w.ChooseHome(null, true);
        w.RequestShow(open);
        Check(w.ResumeLastPage && w.CurrentPage == first, "resume current page");
        w.RequestShow(tools);
        w.RequestShow(open);
        Check(w.CurrentPage == w.winXPage, "resume keeps tools when last");
        w.SaveAllTabs(true);
        w = Restart();
        w.RequestShow(LaunchRequest.Default);
        w.RequestShow(w.launchQueue.Loaded().Value);
        Check(w.ResumeLastPage && w.CurrentPage == w.winXPage && w.HomeId == preferred, "cold resume");
        w.RequestShow(LaunchRequest.Home);
        Check(PageId(w.CurrentPage) == preferred, "explicit home outranks resume");
        first=w.HomeChoices[0]; second=w.HomeChoices[1];
        w.ChooseHome(second);
        w.ClosePage(second);
        w.RequestShow(open);
        Check(w.CurrentPage == first && w.HomeId == preferred, "closed target falls back");
        w.RestorePage(second);
        w.RequestShow(tools);
        w.RequestShow(open);
        Check(w.CurrentPage == second, "restored target reused");
        ContentDialog.Answer=ContentDialogResult.Primary;
        w.DeleteTab_Click(second);
        w.RequestShow(open);
        Check(w.CurrentPage == first && w.HomeId == null, "deleted target clears and falls back");
        w.RequestShow(tools);
        w.SaveAllTabs(true);
        w = Restart();
        w.RequestShow(open);
        w.RequestShow(w.launchQueue.Loaded().Value);
        Check(w.CurrentPage == w.HomeChoices[0], "cold default skips first WinX");
        using (File.Open(Path.Combine(U.SettingsDir, "tabs.json"), FileMode.Open, FileAccess.Read, FileShare.None))
            w.ChooseHome(null, true);
        Check(!w.ResumeLastPage && w.notices == 1, "resume failed save rolls back");
        Console.WriteLine("PASS shortcut registration simulation, conflict rollback, old options, cold/warm tab routing");
    }
}
