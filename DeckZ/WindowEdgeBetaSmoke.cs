#if WINDOW_EDGE_BETA
using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.IO;
using System.IO.Compression;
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
        var location = ProfileLocation.Current;
        var report = Path.Combine(location.Root, "window-edge-smoke.json");
        try
        {
            if (!location.IsTest || location.IsDefault ||
                !location.Root.Equals(Path.Combine(AppContext.BaseDirectory, "TrialProfile"), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("The test profile is not isolated.");
            var options = ProfileStore.Options;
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

            ProfileStore.Change(options with { AccountName = "DeckZ smoke fixture", AccountPicture = image });
            await RefreshEdgeAccountAsync();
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

            var settings = new SettingsWindow();
            bool settingsLoaded = settings.Content is FrameworkElement;
            settings.Close();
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
                startupRegistered = StartupManager.IsRegistered(),
                hotkeyInitialized = hotkeyManager != null,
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
