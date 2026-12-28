using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
using System;
using System.Linq;

namespace DeckZ;

public sealed partial class SettingsWindow
{
    static string T(string key) => LocalizationManager.GetString(key);
    static Visibility ShowIf(bool yes) => yes ? Visibility.Visible : Visibility.Collapsed;

    void Populate(int index)
    {
        var panel = (StackPanel)pages[index].Content;
        ((TextBlock)panel.Children[0]).Text = SectionText(sectionKeys[index]);
        var hint = (TextBlock)panel.Children[1];
        string notice = index switch
        {
            2 => "SettingsRecoveryNotice", 5 => "SettingsWinXNotice", 6 => "SettingsCacheNotice",
            7 => "SettingsBackupNotice", _ => null
        };
        hint.Visibility = ShowIf(notice != null);
        if (notice != null) hint.Text = T(notice);
        switch (index)
        {
            case 0: LoadGeneral(); break;
            case 1: LocalizeTabViews(); break;
            case 2:
                TabLayoutCard.Header = T("TabLayout");
                MultiRowTabs.OnContent = T("TabRows");
                MultiRowTabs.OffContent = T("TabSingle");
                MultiRowTabs.IsOn = draft.Options.MultiRow;
                RefreshRecovery();
                break;
            case 3: LoadLayout(); break;
            case 4:
                BatchCard.Header = T("Editor_Batch");
                BatchAction.Content = SectionText("Open");
                BatchCard.Description = T("SettingsIndependent");
                DefaultBatchCard.Header = T("Editor_BatchDefault");
                ToggleLabels(DefaultBatch);
                DefaultBatch.IsOn = draft.Options.Batch;
                break;
            case 5: RefreshWinXSection(); break;
            case 6: LoadCache(); break;
            case 7: LoadBackup(); break;
            case 8: LoadLocalOptions(); break;
        }
    }

    static void ToggleLabels(ToggleSwitch toggle)
    {
        toggle.OnContent = T("ToggleSwitchOn");
        toggle.OffContent = T("ToggleSwitchOff");
    }

    void LoadGeneral()
    {
        FullscreenSettingsCard.Header = LocalizationManager.GetString("SettingsFullscreenHeader");
        FullscreenSettingsCard.Description = LocalizationManager.GetString("SettingsFullscreenDescription");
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
        HotkeyButton.Content = LocalizationManager.GetString("HotkeyTooltip");
        ToolTipService.SetToolTip(HotkeyButton, HotkeyButton.Content);
        LanguageSettingsCard.Header = LocalizationManager.GetString("SettingsLanguageHeader");
        LanguageSettingsCard.Description = LocalizationManager.GetString("SettingsLanguageDescription");
        HotkeySettingsCard.Description += " " + T("SettingsIndependent");
        ToggleLabels(FullscreenToggleSwitch);
        ToggleLabels(StartWithWindowsToggleSwitch);
        var prefs = draft.Window;
        FullscreenToggleSwitch.IsOn = prefs.Fullscreen;
        FullscreenToggleSwitch.IsEnabled = !LocalOptions.Current.SizeLocked || prefs.Fullscreen;
        KeepInTaskbarToggleSwitch.IsOn = prefs.Taskbar;
        KeepOpenOnLaunchToggleSwitch.IsOn = !prefs.Hide;
        AlwaysOnTopToggleSwitch.IsOn = prefs.Pin;
        HotkeyButton.IsEnabled = !UserSettingsClass.RestartPending;
        StartWithWindowsToggleSwitch.IsEnabled = !ProfileLocation.Current.IsTest;
        StartWithWindowsToggleSwitch.IsOn = StartupManager.IsRegistered();
        LanguageComboBox.SelectedItem = LanguageComboBox.Items.OfType<ComboBoxItem>()
            .FirstOrDefault(i => (string)i.Tag == prefs.Language);
    }

    void LoadLayout()
    {
        var suffixLabel = LocalizationManager.GetString("WindowTitleSuffix");
        WindowTitleSuffixCard.Header = suffixLabel;
        WindowTitleSuffixBox.PlaceholderText = LocalizationManager.GetString("WindowTitleSuffixPlaceholder");
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(WindowTitleSuffixBox, suffixLabel);
        WindowTitleSuffixBox.Text = draft.Options.WindowTitleSuffix ?? "";
        AppearanceCard.Header = T("Editor_Appearance");
        AppearanceAction.Content = SectionText("Theme");
        AppearanceCard.Description = T("SettingsIndependent");
        AccountDisplayHeading.Text = AccountText("Account");
        LaunchOptionsHeading.Text = AccountText("LaunchOptions");
        BuildAccountSettings();
        BuildLaunchOptions();
        SnapCard.Header = SectionText("Snap");
        SnapCard.Description = SectionText("SnapHint");
        ToggleLabels(SnapSwitch);
        SnapSwitch.IsOn = draft.Snap.Enabled;
        SnapFields.Visibility = ShowIf(SnapSwitch.IsOn);
        CaptureCard.Header = SectionText("Capture");
        ReleaseCard.Header = SectionText("Release");
        CaptureCard.Description = SectionText("CaptureHint");
        ReleaseCard.Description = SectionText("ReleaseHint");
        ResetSnap.Content = SectionText("ResetSnap");
        LoadRanges();
    }

    void LoadCache()
    {
        CacheSubheading.Text = LocalizationManager.GetString("SettingsCacheManagementSubtitle");
        FaviconSettingsCard.Header = LocalizationManager.GetString("SettingsFaviconCacheHeader");
        FaviconSettingsCard.Description = LocalizationManager.GetString("SettingsFaviconCacheDescription");
        CacheLocationSettingsCard.Header = LocalizationManager.GetString("SettingsCacheLocationHeader");
        CacheLocationSettingsCard.Description = LocalizationManager.GetString("SettingsCacheLocationDescription");
        OpenCacheFolderButton.Content = LocalizationManager.GetString("SettingsOpenFolderButton");
        ClearCacheButton.Content = T("SettingsClearCacheButton");
        ChangeCache.IsEnabled = !ProfileLocation.Current.IsTest;
        ChangeCache.Content = T("CacheChoose");
        DefaultCache.Content = T("CacheDefault");
        DefaultCache.IsEnabled = IconHelpers.Cache.Custom;
        UpdateCacheInfo();
    }

    void LoadBackup()
    {
        BackupSubheading.Text = LocalizationManager.GetString(ProfileLocation.Current.IsTest ? "SettingsTrialBackup" : "SettingsBackupRestoreSubtitle");
        ExportSettingsCard.Header = LocalizationManager.GetString("SettingsExportHeader");
        ExportSettingsCard.Description = LocalizationManager.GetString("SettingsExportDescription");
        ExportSettingsButton.Content = LocalizationManager.GetString("SettingsExportButton");
        ImportSettingsCard.Header = LocalizationManager.GetString("SettingsImportHeader");
        ImportSettingsCard.Description = LocalizationManager.GetString("SettingsImportDescription");
        ImportSettingsButton.Content = LocalizationManager.GetString("SettingsImportButton");
        ScheduleCard.Header = SectionText("Schedule");
        ToggleLabels(BackupSwitch);
        saveSchedule = null;
        BuildHistory();
    }
}
