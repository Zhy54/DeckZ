using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;
using System;
using System.IO;
using System.Reflection;

namespace DeckZ;

public sealed partial class SettingsWindow : WinUIEx.WindowEx
{
    bool closed, ready;
    int requested;
    ManagedPage requestedTab;
    internal SettingsWindow(string target = "settings")
    {
        InitializeComponent();
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Resources", "icon.ico"));
        PlaceOnLauncherScreen();
        InitializeSections();
        ResetDraft(ManagementClient.Current.State);
        requested = target == "views" ? 1 : target == "recovery" ? 2 : 0;
        AppWindow.Closing += ClosingSettings;
        Closed += (_, _) =>
        {
            closed = true;
            ++cacheReadId;
            ++identityGeneration;
            if (pages[8] != null) AboutDetails.DeveloperRequested -= RevealDeveloper;
        };
    }

    void Container_Loaded(object sender, RoutedEventArgs e)
    {
        if (ready) return;
        PlaceOnLauncherScreen();
        ready = true;
        Navigate(requested);
        if (requested == 1) ShowPageViewSettings(requestedTab);
        if (UserSettingsClass.RestartPending) Restored();
        ShowBrand(Navigation.IsPaneOpen);
        ResizeContent();
    }

    void LocalizeShell()
    {
        Title = T("SettingsTitle") + "-Deck";
        string version = typeof(SettingsWindow).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()
            ?.InformationalVersion?.Replace("-beta.", " Beta ") ?? ProfileLocation.TrialVersion;
        BrandVersion.Text = version;
        CompactBrand.Text = "DeckZ   " + version;
        for (int i = 0; i < links.Length; i++)
        {
            string label = SectionText(sectionKeys[i]);
            links[i].Content = label;
            AutomationProperties.SetName(links[i], label);
            ToolTipService.SetToolTip(links[i], label);
        }
        ApplyLabel.Text = T("Editor_Apply");
        ReloadLabel.Text = T("SettingsReload");
        AutomationProperties.SetName(Apply, ApplyLabel.Text);
        AutomationProperties.SetName(Reload, ReloadLabel.Text);
        AutomationProperties.SetHelpText(Reload, T("SettingsReloadSource"));
        ToolTipService.SetToolTip(Reload, T("SettingsReloadSource"));
        ToolTipService.SetToolTip(Apply, T("SettingsSubtitle"));
    }

    void WirePage(int index)
    {
        switch (index)
        {
            case 0:
                FullscreenToggleSwitch.Toggled += (_, _) => ChangeWindow(draft.Window with { Fullscreen = FullscreenToggleSwitch.IsOn });
                KeepOpenOnLaunchToggleSwitch.Toggled += (_, _) => ChangeWindow(draft.Window with { Hide = !KeepOpenOnLaunchToggleSwitch.IsOn });
                KeepInTaskbarToggleSwitch.Toggled += (_, _) => ChangeWindow(draft.Window with { Taskbar = KeepInTaskbarToggleSwitch.IsOn });
                AlwaysOnTopToggleSwitch.Toggled += (_, _) => ChangeWindow(draft.Window with { Pin = AlwaysOnTopToggleSwitch.IsOn });
                LanguageComboBox.SelectionChanged += (_, _) =>
                {
                    if (LanguageComboBox.SelectedItem is ComboBoxItem item)
                        ChangeWindow(draft.Window with { Language = (string)item.Tag });
                };
                StartWithWindowsToggleSwitch.Toggled += (_, _) =>
                {
                    if (loading || ProfileLocation.Current.IsTest) return;
                    ManagementClient.Current.Send(new("preference", "StartWithWindows", StartWithWindowsToggleSwitch.IsOn));
                    loading = true;
                    try { StartWithWindowsToggleSwitch.IsOn = StartupManager.IsRegistered(); }
                    finally { loading = false; }
                };
                break;
            case 1: InitializeTabViews(); WatchNumbers(1); break;
            case 2: MultiRowTabs.Toggled += (_, _) => EditOptions(draft.Options with { MultiRow = MultiRowTabs.IsOn }); break;
            case 3:
                WindowTitleSuffixBox.TextChanging += (_, _) => EditOptions(draft.Options with { WindowTitleSuffix = WindowTitleSuffixBox.Text.Trim() });
                WatchNumbers(3);
                CaptureBox.ValueChanged += (_, _) => ChangeRanges();
                ReleaseBox.ValueChanged += (_, _) => ChangeRanges();
                ResetSnap.Click += (_, _) => { ChangeSnap(draft.Snap with { Capture = 15, Release = 30 }); LoadRanges(); };
                SnapSwitch.Toggled += (_, _) =>
                {
                    if (!loading && !SnapSwitch.IsOn && invalid.ContainsValue(3))
                    {
                        SnapSwitch.IsOn = true;
                        Error(T("SettingsInvalid"));
                        return;
                    }
                    SnapFields.Visibility = ShowIf(SnapSwitch.IsOn);
                    ChangeSnap(draft.Snap with { Enabled = SnapSwitch.IsOn });
                };
                break;
            case 4: DefaultBatch.Toggled += (_, _) => EditOptions(draft.Options with { Batch = DefaultBatch.IsOn }); break;
            case 7: BackupSwitch.Toggled += (_, _) => saveSchedule?.Invoke(); break;
            case 8: AboutDetails.DeveloperRequested += RevealDeveloper; break;
        }
    }
}


