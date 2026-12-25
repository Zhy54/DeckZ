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
        var parent = App.MainWindow.AppWindow;
        var area = DisplayArea.GetFromWindowId(parent.Id, DisplayAreaFallback.Nearest).WorkArea;
        var size = AppWindow.Size;
        var pos = parent.Position;
        int x = Math.Clamp(pos.X + (parent.Size.Width - size.Width) / 2, area.X,
            area.X + Math.Max(0, area.Width - size.Width));
        int y = Math.Clamp(pos.Y + (parent.Size.Height - size.Height) / 2, area.Y,
            area.Y + Math.Max(0, area.Height - size.Height));
        AppWindow.Move(new PointInt32(x, y));
    }

    private void LoadLocalOptions()
    {
        loadingLocal = true;
        LoadRanges();
        var o = LocalOptions.Current;
        DeveloperPanel.Visibility = o.Developer ? Visibility.Visible : Visibility.Collapsed;
        DeveloperHeading.Text = LocalizationManager.GetString("DevOptions");
        BoundsCard.Header = LocalizationManager.GetString("DevBounds");
        BoundsCard.Description = LocalizationManager.GetString("DevLegend");
        BoundsSwitch.OnContent = LocalizationManager.GetString("ToggleSwitchOn");
        BoundsSwitch.OffContent = LocalizationManager.GetString("ToggleSwitchOff");
        BoundsSwitch.IsOn = o.Bounds;
        HideDev.Content = LocalizationManager.GetString("DevHide");
        ChangeCache.IsEnabled = !ProfileLocation.Current.IsTest;
        ChangeCache.Content = LocalizationManager.GetString("CacheChoose");
        DefaultCache.Content = LocalizationManager.GetString("CacheDefault");
        DefaultCache.IsEnabled = IconHelpers.Cache.Custom;
        FullscreenToggleSwitch.IsEnabled = !o.SizeLocked || UserSettingsClass.UseFullscreen;
        loadingLocal = false;
    }

    private async void SaveLocalOptions(LocalOptions options)
    {
        bool saved = options.Store();
        LoadLocalOptions();
        App.MainWindow.ShowTileBounds();
        if (!saved) await LocalError("LocalError");
    }

    private void RevealDeveloper(object sender, EventArgs e)
    {
        SaveLocalOptions(LocalOptions.Current with { Developer = true });
        DispatcherQueue.TryEnqueue(() => DeveloperPanel.StartBringIntoView());
    }

    private void HideDeveloper(object sender, RoutedEventArgs e) =>
        SaveLocalOptions(LocalOptions.Current with { Developer = false, Bounds = false });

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
            IconHelpers.Cache.Choose(parent);
            DefaultCache.IsEnabled = IconHelpers.Cache.Custom;
            UpdateCacheInfo();
        }
        catch (Exception) { await LocalError("CacheError"); }
    }
}
