#if WINDOW_EDGE_BETA
using CommunityToolkit.WinUI;
using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using DeckZ.Controls;
using DeckZ.Controls.GridViewItems;
using System.Text.Json;
using System.Threading.Tasks;

namespace DeckZ;

public sealed partial class MainWindow
{
    internal void EnableWindowEdgeSmoke()
    {
        Container.Loaded += RunWindowEdgeSmoke;
    }

    private async void RunWindowEdgeSmoke(object sender, RoutedEventArgs e)
    {
        Container.Loaded -= RunWindowEdgeSmoke;
        await Task.Yield();
        for (int i = 0; i < 300 && LoadingDialog.Visibility == Visibility.Visible; i++) await Task.Delay(50);
        var location = ProfileLocation.Current;
        var report = Path.Combine(location.Root, "window-edge-smoke.json");
        try
        {
            if (!location.IsTest || location.IsDefault ||
                !location.Root.Equals(Path.Combine(AppContext.BaseDirectory, "TrialProfile"), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("The test profile is not isolated.");
            var options = ProfileStore.Options;
            if (Environment.GetCommandLineArgs().Contains("--window-edge-readback"))
            {
                var items = Pages.SelectMany(Members).OfType<GridViewTile>().ToArray();
                string[] savedIds = File.ReadAllLines(Path.Combine(location.Root, "fixture-item-ids.txt"));
                if (options.ShowAccount != false || options.ShowPower != false || !options.PerTabSettingsEnabled || !options.HideAfterAccount ||
                    options.ShowSystemSearch != true || options.HideAfterSystemSearch ||
                    PageLaunchBehavior(Pages[0]) != false ||
                    !items.Any(i => i.ItemId == savedIds[0] && i.HideAfterLaunch == true && i.DisplayText == "DeckZ smoke renamed") ||
                    !items.Any(i => i.ItemId == savedIds[1] && i.HideAfterLaunch == false))
                    throw new InvalidDataException("Launch behavior was not restored on restart.");
                File.WriteAllText(Path.Combine(location.Root, "window-edge-readback.json"),
                    "{\"passed\":true,\"perItemIdAndOverrides\":true,\"perPageBehavior\":true,\"edgeVisibilityAndHide\":true}");
                Application.Current.Exit();
                return;
            }
            if (!SystemSearchPanel.IsSearchHost("searchhost") || SystemSearchPanel.IsSearchHost("Explorer"))
                throw new InvalidOperationException("Unexpected search-host recognition.");
            SearchHeader.UpdateLayout();
            var searchInput = SearchBox.FindDescendant<TextBox>();
            if (searchInput == null || Math.Abs(searchInput.ActualHeight - SettingsButton.ActualHeight) > 0.5 ||
                Math.Abs(searchInput.TransformToVisual(SearchHeader).TransformPoint(default).Y -
                    SettingsButton.TransformToVisual(SearchHeader).TransformPoint(default).Y) > 0.5)
                throw new InvalidOperationException($"Search row geometry: input={searchInput?.ActualHeight}, button={SettingsButton.ActualHeight}.");

            var allDisabled = options with
            { ShowAccount = false, ShowWindowsSettings = false, ShowSystemSearch = false, ShowPower = false };
            ProfileStore.Change(allDisabled);
            edgeActions.Resize(600);
            if (edgeActions.Visibility != Visibility.Collapsed)
                throw new InvalidOperationException("The compact edge host is visible with all entries disabled.");
            ProfileStore.Change(allDisabled with { ShowPower = true });
            edgeActions.Resize(600);
            if (edgeActions.Visibility != Visibility.Visible ||
                edgeActions.Children.OfType<Button>().Count(x => x.Visibility == Visibility.Visible) != 1)
                throw new InvalidOperationException("A single compact entry is missing.");
            ProfileStore.Change(options);
            RefreshEdgeVisibility();

            var legacy = UserSettingsClass.LoadTabs();
            if (legacy == null || legacy.Tabs.Count != Pages.Length || legacy.Tabs.Any(t => t.HideAfterLaunch.HasValue)
                || options.ShowAccount.HasValue || options.ShowWindowsSettings.HasValue || options.ShowSystemSearch.HasValue)
                throw new InvalidDataException("The original Beta 2 configuration did not use the legacy defaults.");
            bool global = UserSettingsClass.MinimizeOnItemLaunch;
            if (HideAfterLaunch() != global || !ResolveLaunchBehavior(null, true, false, false) ||
                ResolveLaunchBehavior(null, null, false, true) || ResolveLaunchBehavior(false, true, true, true))
                throw new InvalidDataException("Launch behavior precedence failed.");

            int hideCount = 0;
            bool failedLaunch = await WindowEdgeActions.ApplyOnSuccessAsync(() => Task.FromResult(false), true, () => hideCount++);
            bool keptLaunch = await WindowEdgeActions.ApplyOnSuccessAsync(() => Task.FromResult(true), false, () => hideCount++);
            bool hiddenLaunch = await WindowEdgeActions.ApplyOnSuccessAsync(() => Task.FromResult(true), true, () => hideCount++);
            if (failedLaunch || !keptLaunch || !hiddenLaunch || hideCount != 1)
                throw new InvalidDataException("Entry failure and hide-on-success were not independent.");

            string app = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "notepad.exe");
            var first = AddGridViewTile(app, "", "DeckZ smoke fixture one", null);
            var second = AddGridViewTile(app, "", "DeckZ smoke fixture two", null);
            first.HideAfterLaunch = true;
            second.HideAfterLaunch = false;
            first.DisplayText = "DeckZ smoke renamed";
            if (first.ItemId == second.ItemId) throw new InvalidDataException("Item IDs were reused.");
            File.WriteAllLines(Path.Combine(location.Root, "fixture-item-ids.txt"), new[] { first.ItemId, second.ItemId });
            SetPageLaunchBehavior(Pages[0], false);
            SaveAllTabs(true);
            var system = await WindowsAccount.ReadAsync(options with { AccountName = null, AccountPicture = null });
            var nameOnly = await WindowsAccount.ReadAsync(options with { AccountName = "DeckZ smoke fixture", AccountPicture = null });
            if (nameOnly.Name != "DeckZ smoke fixture" || string.IsNullOrWhiteSpace(system.Name))
                throw new InvalidDataException("Account fallback or name override failed.");

            string fixture = Path.Combine(location.Root, "fixture.png");
            File.WriteAllBytes(fixture, Convert.FromBase64String(
                "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+X2ioAAAAASUVORK5CYII="));
            string image = Path.GetFileName(ProfileStore.KeepIcon(fixture));
            var pictureOnly = await WindowsAccount.ReadAsync(options with { AccountName = null, AccountPicture = image });
            if (pictureOnly.Picture == null || pictureOnly.Name != system.Name)
                throw new InvalidDataException("Independent picture override failed.");

            ProfileStore.Change(options with
            {
                AccountName = "DeckZ smoke fixture", AccountPicture = image,
                ShowAccount = false, HideAfterAccount = true, ShowSystemSearch = true, HideAfterSystemSearch = false,
                ShowPower = false, PerTabSettingsEnabled = true
            });
            await RefreshEdgeAccountAsync();
            var settings = new SettingsWindow();
            settings.Activate();
            await Task.Delay(300);
            bool settingsLoaded = settings.Content is FrameworkElement;
            var accountGroup = (settings.Content as FrameworkElement)?.FindName("AccountDisplayCard") as Expander;
            var launchGroup = (settings.Content as FrameworkElement)?.FindName("LaunchOptionsCard") as Expander;
            if (accountGroup == null || launchGroup == null)
                throw new InvalidOperationException("The account and launch options are not inline expanders.");
            accountGroup.IsExpanded = true;
            launchGroup.IsExpanded = true;
            for (int i = 0; i < 60 && (accountGroup.Content as StackPanel)?.Children.Count == 0; i++)
                await Task.Delay(50);
            if ((accountGroup.Content as StackPanel)?.Children.Count is not > 0 ||
                (launchGroup.Content as StackPanel)?.Children.Count is not > 0)
                throw new InvalidOperationException("The inline settings did not build their controls.");
            settings.Close();
            UserSettingsClass.WriteSettingsFile();
            string archive = Path.Combine(location.Root, "fixture.slauncherbackup");
            UserSettingsClass.ExportSettings(archive);
            using (var zip = ZipFile.OpenRead(archive))
            {
                if (zip.GetEntry("Icons/" + image) == null || zip.GetEntry("editor-options.json") == null)
                    throw new InvalidDataException("The backup omitted the account override.");
            }
            ProfileStore.Change(options with { AccountName = null, AccountPicture = null });
            UserSettingsClass.ImportSettings(archive);
            string settingsPath = Path.Combine(location.Settings, "editor-options.json");
            var imported = JsonSerializer.Deserialize<EditorOptions>(File.ReadAllText(settingsPath));
            if (imported.AccountName != "DeckZ smoke fixture" || imported.AccountPicture != image ||
                !File.Exists(Path.Combine(location.Settings, "Icons", image)))
                throw new InvalidDataException("The import did not restore the account reference.");

            var power = WindowsPower.Available();
            foreach (var action in Enum.GetValues<PowerAction>())
            {
                if ((action == PowerAction.Sleep && !power.Sleep) ||
                    (action == PowerAction.Hibernate && !power.Hibernate)) continue;
                WindowsPower.Execute(action);
            }

            File.WriteAllText(report, JsonSerializer.Serialize(new
            {
                passed = true,
                location.IsTest,
                location.IsDefault,
                location.Settings,
                location.Signal,
                windowTitle = Title,
                mainLoaded = SearchHeader.IsLoaded && EdgeActionsHost.Content is Controls.WindowEdgeActions,
                settingsLoaded,
                inlineSettingsExpanded = true,
                allEdgeEntriesCanBeHidden = true,
                searchInputAligned = true,
                startupRegistered = StartupManager.IsRegistered(),
                hotkeyInitialized = hotkeyManager != null,
                beta2ConfigLoaded = true,
                legacyLaunchFallback = true,
                launchPrecedence = true,
                entryFailureKeepsWindow = true,
                nameOverride = true,
                pictureOverride = true,
                backupAndImport = true,
                systemPictureAvailable = system.Picture != null,
                simulatedPower = true,
                sleepAvailable = power.Sleep,
                hibernateAvailable = power.Hibernate
            }, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception error)
        {
            File.WriteAllText(report, JsonSerializer.Serialize(new { passed = false, error = error.ToString() }));
        }
        Application.Current.Exit();
    }
}
#endif
