using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DeckZ
{
    /// <summary>
    /// Settings toggle switches and controls partial class for SettingsWindow
/// </summary>
    public sealed partial class SettingsWindow
    {
        internal static readonly System.Lazy<string[]> InstalledFontNames = new(() =>
        {
            var names = new System.Collections.Generic.SortedSet<string>(System.StringComparer.CurrentCultureIgnoreCase);
            using var fonts = new System.Drawing.Text.InstalledFontCollection();
            foreach (var family in fonts.Families)
            {
                using (family) names.Add(family.Name);
            }
            return System.Linq.Enumerable.ToArray(names);
        });

        private void InitializeTileOptions()
        {
            if (LabelFontBox.Items.Count > 0) return;
            TileWidthBox.Value = UserSettingsClass.TileWidth;
            LabelSizeBox.Value = UserSettingsClass.LabelSize;
            LabelFontBox.Items.Add(new ComboBoxItem { Content = LocalizationManager.GetString("DefaultLabelFont") });
            LabelFontBox.SelectedIndex = 0;
            if (!string.IsNullOrEmpty(UserSettingsClass.LabelFont))
            {
                LabelFontBox.Items.Add(UserSettingsClass.LabelFont);
                LabelFontBox.SelectedIndex = 1;
            }
            LabelFontBox.DropDownOpened += LoadLabelFonts;
            TileWidthBox.ValueChanged += (s, e) => SaveTileOptions();
            LabelSizeBox.ValueChanged += (s, e) => SaveTileOptions();
            LabelFontBox.SelectionChanged += (s, e) => SaveTileOptions();
        }

        private void LoadLabelFonts(object sender, object args)
        {
            LabelFontBox.DropDownOpened -= LoadLabelFonts;
            foreach (var name in InstalledFontNames.Value)
                if (!LabelFontBox.Items.Contains(name)) LabelFontBox.Items.Add(name);
        }

        private void SaveTileOptions()
        {
            if (!double.IsFinite(TileWidthBox.Value) || !double.IsFinite(LabelSizeBox.Value)) return;
            UserSettingsClass.TileWidth = TileWidthBox.Value;
            UserSettingsClass.LabelSize = LabelSizeBox.Value;
            UserSettingsClass.LabelFont = LabelFontBox.SelectedItem as string ?? "";
            UserSettingsClass.WriteSettingsFile();
            App.MainWindow.RefreshGridItems();
            App.MainWindow.ApplyGridAlignment();
        }

        private void KeepOpenOnLaunchToggleSwitch_Toggled(object sender, RoutedEventArgs e)
        {
            UserSettingsClass.MinimizeOnItemLaunch = !KeepOpenOnLaunchToggleSwitch.IsOn;
            UserSettingsClass.WriteSettingsFile();
        }

        private void KeepInTaskbarToggleSwitch_Toggled(object sender, RoutedEventArgs e)
        {
            UserSettingsClass.KeepInTaskbar = KeepInTaskbarToggleSwitch.IsOn;
            UserSettingsClass.WriteSettingsFile();
        }

        private void AlwaysOnTopToggleSwitch_Toggled(object sender, RoutedEventArgs e)
        {
            UserSettingsClass.AlwaysOnTop = AlwaysOnTopToggleSwitch.IsOn;
            UserSettingsClass.WriteSettingsFile();
        }

   /// <summary>
        /// Handle fullscreen toggle switch
   /// </summary>
        private void FullscreenToggleSwitch_Toggled(object sender, RoutedEventArgs e)
        {
            // Update UserSettingsClass
 UserSettingsClass.UseFullscreen = FullscreenToggleSwitch.IsOn;
    UserSettingsClass.WriteSettingsFile();
  }

        /// <summary>
        /// Handle grid alignment combo box selection change
      /// </summary>
        private void GridAlignComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
     {
    if (_updatingLocalizedSettings) return;
            if (GridAlignComboBox.SelectedIndex < 0) return;
            UserSettingsClass.GridPosition = GridAlignComboBox.SelectedIndex switch
            {
                1 => "Center",
                2 => "FixedColumns",
                _ => "Left"
            };
            UserSettingsClass.WriteSettingsFile();
            App.MainWindow.ApplyGridAlignment();
}

        /// <summary>
        /// Handle start with Windows toggle switch
   /// </summary>
        private void StartWithWindowsToggleSwitch_Toggled(object sender, RoutedEventArgs e)
        {
            bool requested = StartWithWindowsToggleSwitch.IsOn;
            if (!StartupManager.UpdateStartupRegistration(requested))
            {
                StartWithWindowsToggleSwitch.Toggled -= StartWithWindowsToggleSwitch_Toggled;
                StartWithWindowsToggleSwitch.IsOn = StartupManager.IsRegistered();
                StartWithWindowsToggleSwitch.Toggled += StartWithWindowsToggleSwitch_Toggled;
                return;
            }

            UserSettingsClass.StartWithWindows = requested;
            UserSettingsClass.WriteSettingsFile();
        }
  }
}
