using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using CommunityToolkit.WinUI.Controls;
using System;

namespace DeckZ
{
    /// <summary>
    /// Localization management partial class for SettingsWindow
    /// </summary>
    public sealed partial class SettingsWindow
{
        private bool _updatingLocalizedSettings;

        /// <summary>
        /// Load localized text for XAML static elements.
        /// </summary>
        private void LoadLocalizedXamlElements()
        {
            LoadLocalOptions();
            LocalizeSections();
            var suffixLabel = LocalizationManager.GetString("WindowTitleSuffix");
            WindowTitleSuffixCard.Header = suffixLabel;
            WindowTitleSuffixBox.PlaceholderText = LocalizationManager.GetString("WindowTitleSuffixPlaceholder");
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(WindowTitleSuffixBox, suffixLabel);
            ApplyWindowTitleSuffix.Content = LocalizationManager.GetString("Editor_Apply");
            TabLayoutCard.Header = LocalizationManager.GetString("TabLayout");
            MultiRowTabs.OnContent = LocalizationManager.GetString("TabRows");
            MultiRowTabs.OffContent = LocalizationManager.GetString("TabSingle");
            DefaultBatchCard.Header = LocalizationManager.GetString("Editor_BatchDefault");
            SettingsHeading.Text = SectionText("General");
            SettingsSubheading.Text = LocalizationManager.GetString("SettingsSubtitle");
            FullscreenSettingsCard.Header = LocalizationManager.GetString("SettingsFullscreenHeader");
            FullscreenSettingsCard.Description = LocalizationManager.GetString("SettingsFullscreenDescription");
            GridAlignmentSettingsCard.Header = LocalizationManager.GetString("SettingsGridAlignmentHeader");
            GridAlignmentSettingsCard.Description = LocalizationManager.GetString("SettingsGridAlignmentDescription");
            TileWidthCard.Header = LocalizationManager.GetString("TileWidth");
            LabelFontCard.Header = LocalizationManager.GetString("LabelFont");
            LabelSizeCard.Header = LocalizationManager.GetString("LabelSize");
            if (LabelFontBox.Items.Count > 0)
                ((ComboBoxItem)LabelFontBox.Items[0]).Content = LocalizationManager.GetString("DefaultLabelFont");
            KeepOpenOnLaunchSettingsCard.Header = LocalizationManager.GetString("SettingsKeepOpenOnLaunchHeader");
            KeepOpenOnLaunchSettingsCard.Description = LocalizationManager.GetString("SettingsKeepOpenOnLaunchDescription");
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(KeepOpenOnLaunchToggleSwitch, (string)KeepOpenOnLaunchSettingsCard.Header);
            KeepOpenOnLaunchToggleSwitch.OnContent = LocalizationManager.GetString("ToggleSwitchOn");
            KeepOpenOnLaunchToggleSwitch.OffContent = LocalizationManager.GetString("ToggleSwitchOff");
            KeepInTaskbarSettingsCard.Header = LocalizationManager.GetString("SettingsKeepInTaskbarHeader");
            KeepInTaskbarSettingsCard.Description = LocalizationManager.GetString("SettingsKeepInTaskbarDescription");
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(KeepInTaskbarToggleSwitch, (string)KeepInTaskbarSettingsCard.Header);
            KeepInTaskbarToggleSwitch.OnContent = LocalizationManager.GetString("ToggleSwitchOn");
            KeepInTaskbarToggleSwitch.OffContent = LocalizationManager.GetString("ToggleSwitchOff");
            AlwaysOnTopSettingsCard.Header = LocalizationManager.GetString("SettingsAlwaysOnTopHeader");
            AlwaysOnTopSettingsCard.Description = LocalizationManager.GetString("SettingsAlwaysOnTopDescription");
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(AlwaysOnTopToggleSwitch, (string)AlwaysOnTopSettingsCard.Header);
            AlwaysOnTopToggleSwitch.OnContent = LocalizationManager.GetString("ToggleSwitchOn");
            AlwaysOnTopToggleSwitch.OffContent = LocalizationManager.GetString("ToggleSwitchOff");
            StartupSettingsCard.Header = LocalizationManager.GetString("SettingsStartWithWindowsHeader");
            StartupSettingsCard.Description = LocalizationManager.GetString("SettingsStartWithWindowsDescription");
            HotkeySettingsCard.Header = LocalizationManager.GetString("SettingsGlobalHotkeyHeader");
            HotkeySettingsCard.Description = LocalizationManager.GetString("SettingsGlobalHotkeyDescription");
            ToolTipService.SetToolTip(HotkeyButton, LocalizationManager.GetString("HotkeyTooltip"));
            LanguageSettingsCard.Header = LocalizationManager.GetString("SettingsLanguageHeader");
            LanguageSettingsCard.Description = LocalizationManager.GetString("SettingsLanguageDescription");
            BackupHeading.Text = LocalizationManager.GetString("SettingsBackupRestoreTitle");
            BackupSubheading.Text = LocalizationManager.GetString("SettingsBackupRestoreSubtitle");
            ExportSettingsCard.Header = LocalizationManager.GetString("SettingsExportHeader");
            ExportSettingsCard.Description = LocalizationManager.GetString("SettingsExportDescription");
            ExportSettingsButton.Content = LocalizationManager.GetString("SettingsExportButton");
            ImportSettingsCard.Header = LocalizationManager.GetString("SettingsImportHeader");
            ImportSettingsCard.Description = LocalizationManager.GetString("SettingsImportDescription");
            ImportSettingsButton.Content = LocalizationManager.GetString("SettingsImportButton");
            CacheHeading.Text = LocalizationManager.GetString("SettingsCacheManagementTitle");
            CacheSubheading.Text = LocalizationManager.GetString("SettingsCacheManagementSubtitle");
            FaviconSettingsCard.Header = LocalizationManager.GetString("SettingsFaviconCacheHeader");
            FaviconSettingsCard.Description = LocalizationManager.GetString("SettingsFaviconCacheDescription");
            CacheLocationSettingsCard.Header = LocalizationManager.GetString("SettingsCacheLocationHeader");
            CacheLocationSettingsCard.Description = LocalizationManager.GetString("SettingsCacheLocationDescription");
            OpenCacheFolderButton.Content = LocalizationManager.GetString("SettingsOpenFolderButton");
            AboutHeading.Text = LocalizationManager.GetString("SettingsAboutTitle");
            AboutSettingsExpander.Header = LocalizationManager.GetString("SettingsAboutHeader");
            AboutSettingsExpander.Description = LocalizationManager.GetString("SettingsAboutDescription");
        }

  /// <summary>
        /// Update SettingsWindow UI with new language
        /// </summary>
        private void UpdateSettingsWindowUI()
        {
            try
            {
         // Window title
             this.Title = LocalizationManager.GetString("SettingsTitle");
       AppTitleBar.Title = LocalizationManager.GetString("SettingsTitle");

       // Close button
      CloseButton.Content = LocalizationManager.GetString("ButtonClose");

  // Toggle switches
       FullscreenToggleSwitch.OnContent = LocalizationManager.GetString("ToggleSwitchOn");
         FullscreenToggleSwitch.OffContent = LocalizationManager.GetString("ToggleSwitchOff");
      StartWithWindowsToggleSwitch.OnContent = LocalizationManager.GetString("ToggleSwitchOn");
       StartWithWindowsToggleSwitch.OffContent = LocalizationManager.GetString("ToggleSwitchOff");

        _updatingLocalizedSettings = true;
        GridAlignComboBox.Items.Clear();
        GridAlignComboBox.Items.Add(LocalizationManager.GetString("GridAlignmentLeft"));
        GridAlignComboBox.Items.Add(LocalizationManager.GetString("GridAlignmentCenter"));
        GridAlignComboBox.Items.Add(LocalizationManager.GetString("GridAlignmentFixedColumns"));
        GridAlignComboBox.SelectedIndex = UserSettingsClass.GridPosition switch
        {
            "Center" => 1,
            "FixedColumns" => 2,
            _ => 0
        };
        _updatingLocalizedSettings = false;

       // Cache buttons
         ClearCacheButton.Content = LocalizationManager.GetString("SettingsClearCacheButton");

// Update cache info
           UpdateCacheInfo();

      // Reload all XAML static texts
       LoadLocalizedXamlElements();

         System.Diagnostics.Debug.WriteLine("[SettingsWindow] UI updated with new language");
       }
     catch (Exception ex)
            {
     _updatingLocalizedSettings = false;
     System.Diagnostics.Debug.WriteLine($"[SettingsWindow] Error updating UI: {ex.Message}");
    }
        }

        /// <summary>
        /// Set language selection in ComboBox
        /// </summary>
        private void SetLanguageSelection()
        {
      string currentLanguage = LocalizationManager.GetCurrentLanguage();

       // Find and select the matching ComboBoxItem
            for (int i = 0; i < LanguageComboBox.Items.Count; i++)
         {
      if (LanguageComboBox.Items[i] is ComboBoxItem item &&
             item.Tag?.ToString() == currentLanguage)
                {
          LanguageComboBox.SelectedIndex = i;
   return;
                }
 }

            // Default to English if not found
   LanguageComboBox.SelectedIndex = 0;
        }

        /// <summary>
  /// Handle language selection change
        /// </summary>
        private void LanguageComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
   if (LanguageComboBox.SelectedItem is ComboBoxItem selectedItem)
            {
string newLanguageCode = selectedItem.Tag?.ToString();

     if (!string.IsNullOrEmpty(newLanguageCode) && newLanguageCode != LocalizationManager.GetCurrentLanguage())
       {
       System.Diagnostics.Debug.WriteLine($"[SettingsWindow] Language changed to: {newLanguageCode}");

         // Save and apply language preference immediately
         LocalizationManager.ChangeLanguage(newLanguageCode);

       // Update settings window UI immediately
    UpdateSettingsWindowUI();

        System.Diagnostics.Debug.WriteLine($"[SettingsWindow] Language applied in real-time");
    }
            }
        }
    }
}
