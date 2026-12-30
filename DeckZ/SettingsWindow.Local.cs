using DeckZ.Classes;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using Windows.Graphics;
using Forms = System.Windows.Forms;

namespace DeckZ;

public sealed partial class SettingsWindow
{
    private bool loadingLocal;
    private sealed class PickerOwner : Forms.IWin32Window
    {
        public IntPtr Handle { get; init; }
    }

    internal void PlaceOnLauncherScreen()
    {
        var parent = ManagementClient.Current.State;
        var area = DisplayArea.GetFromWindowId(new Microsoft.UI.WindowId { Value = parent.WindowId }, DisplayAreaFallback.Nearest).WorkArea;
        double scale = Math.Max(1, Shell32.GetDpiForWindow(Microsoft.UI.Win32Interop.GetWindowFromWindowId(new Microsoft.UI.WindowId { Value = parent.WindowId })) / 96.0);
        int W(int dip) => (int)Math.Round(dip * scale);
        MinWidth = Math.Min(500, Math.Floor(area.Width / scale));
        MinHeight = Math.Min(400, Math.Floor(area.Height / scale));
        int width = Math.Min(area.Width, Math.Clamp(area.Width - W(32), W(500), W(1056)));
        int height = Math.Min(area.Height, Math.Clamp(area.Height - W(36), W(400), W(770)));
        AppWindow.MoveAndResize(new RectInt32(area.X + (area.Width - width) / 2,
            area.Y + (area.Height - height) / 2, width, height));
    }

    private void LoadLocalOptions()
    {
        loadingLocal = true;
        DeveloperNotice.Text = T("SettingsDevNotice");
        var o = LocalOptions.Current;
        DeveloperPanel.Visibility = o.Developer ? Visibility.Visible : Visibility.Collapsed;
        DeveloperHeading.Text = LocalizationManager.GetString("DevOptions");
        BoundsCard.Header = LocalizationManager.GetString("DevBounds");
        BoundsCard.Description = LocalizationManager.GetString("DevLegend");
        BoundsSwitch.OnContent = LocalizationManager.GetString("ToggleSwitchOn");
        BoundsSwitch.OffContent = LocalizationManager.GetString("ToggleSwitchOff");
        BoundsSwitch.IsOn = o.Bounds;
        PowerModeCard.Visibility = ProfileLocation.Current.IsTest ? Visibility.Visible : Visibility.Collapsed;
        PowerModeCard.Header = LocalizationManager.GetString("DevPower");
        PowerModeCard.Description = LocalizationManager.GetString("DevPowerHint");
        PowerModeSwitch.OnContent = BoundsSwitch.OnContent;
        PowerModeSwitch.OffContent = BoundsSwitch.OffContent;
        PowerModeSwitch.IsOn = ProfileLocation.Current.IsTest && TrialPower.Live;
        HideDev.Content = LocalizationManager.GetString("DevHide");
        loadingLocal = false;
    }

    private async void SaveLocalOptions(LocalOptions options)
    {
        bool saved = ManagementClient.Current.Store(options);
        LoadLocalOptions();
        if (!saved) await LocalError("LocalError");
    }

    private void RevealDeveloper(object sender, EventArgs e)
    {
        SaveLocalOptions(LocalOptions.Current with { Developer = true });
        DispatcherQueue.TryEnqueue(() => DeveloperPanel.StartBringIntoView());
    }

    private void HideDeveloper(object sender, RoutedEventArgs e) =>
        SaveLocalOptions(LocalOptions.Current with { Developer = false, Bounds = false });

    private async void PowerModeChanged(object sender, RoutedEventArgs e)
    {
        if (loadingLocal || !LocalOptions.Current.Developer || !ProfileLocation.Current.IsTest) return;
        bool enable = PowerModeSwitch.IsOn;
        if (enable == TrialPower.Live) return;
        PowerModeSwitch.IsEnabled = false;
        try
        {
            if (enable)
            {
                var dialog = new ContentDialog
                {
                    XamlRoot = Container.XamlRoot,
                    Title = LocalizationManager.GetString("DevPower"),
                    Content = LocalizationManager.GetString("DevPowerWarning"),
                    PrimaryButtonText = LocalizationManager.GetString("DevPowerEnable"),
                    CloseButtonText = LocalizationManager.GetString("ButtonCancel"),
                    DefaultButton = ContentDialogButton.Close
                };
                if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
            }
            ManagementClient.Current.Call(new("powerMode", Value:enable));
        }
        catch (System.IO.IOException) { await LocalError("LocalError"); }
        finally
        {
            LoadLocalOptions();
            PowerModeSwitch.IsEnabled = true;
        }
    }

    private void BoundsChanged(object sender, RoutedEventArgs e)
    {
        if (!loadingLocal && LocalOptions.Current.Developer)
            SaveLocalOptions(LocalOptions.Current with { Bounds = BoundsSwitch.IsOn });
    }

    private async System.Threading.Tasks.Task LocalError(string key)
    {
        await new ContentDialog
        {
            Content = LocalizationManager.GetString(key),
            CloseButtonText = LocalizationManager.GetString("ButtonOK"), XamlRoot = Container.XamlRoot
        }.ShowAsync();
    }

    private async void ChooseCache(object sender, RoutedEventArgs e)
    {
        try
        {
            string parent = null;
            if (ReferenceEquals(sender, ChangeCache))
            {
                using var picker = new Forms.FolderBrowserDialog
                {
                    Description = LocalizationManager.GetString("CachePicker"),
                    UseDescriptionForTitle = true
                };
                if (picker.ShowDialog(new PickerOwner { Handle = WinRT.Interop.WindowNative.GetWindowHandle(this) })
                    != Forms.DialogResult.OK) return;
                parent = picker.SelectedPath;
            }
            ManagementClient.Current.Call(new("cache", Text:parent));
            IconHelpers.Cache.Reload();
            DefaultCache.IsEnabled = IconHelpers.Cache.Custom;
            UpdateCacheInfo();
        }
        catch (Exception) { await LocalError("CacheError"); }
    }
}
