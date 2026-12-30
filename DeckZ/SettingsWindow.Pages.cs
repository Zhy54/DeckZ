using System;
using DeckZ.Controls;
using CommunityToolkit.WinUI.Controls;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DeckZ;

public sealed partial class SettingsWindow
{
    // Bind controls in the template's own name scope, only when a page is first opened.
    SettingsCard FullscreenSettingsCard;
    ToggleSwitch FullscreenToggleSwitch;
    SettingsCard KeepInTaskbarSettingsCard;
    ToggleSwitch KeepInTaskbarToggleSwitch;
    SettingsCard AlwaysOnTopSettingsCard;
    ToggleSwitch AlwaysOnTopToggleSwitch;
    SettingsCard StartupSettingsCard;
    ToggleSwitch StartWithWindowsToggleSwitch;
    SettingsCard HotkeySettingsCard;
    Button HotkeyButton;
    SettingsCard LanguageSettingsCard;
    ComboBox LanguageComboBox;
    SettingsCard KeepOpenOnLaunchSettingsCard;
    ToggleSwitch KeepOpenOnLaunchToggleSwitch;
    SettingsCard PerTabViewCard;
    ToggleSwitch PerTabViewSwitch;
    TextBlock ViewScopeHint;
    Grid TabViewFields;
    ComboBox TabViewTarget;
    ComboBox TabViewMode;
    NumberBox TabViewWidth;
    ComboBox TabViewAlign;
    ComboBox TabViewFont;
    NumberBox TabViewFontSize;
    NumberBox TabViewIconSize;
    ComboBox IconLines;
    ComboBox GridAlignComboBox;
    NumberBox TileWidthBox;
    NumberBox GapXBox;
    NumberBox GapYBox;
    ContentControl PageLaunchField;
    TextBlock MultiLineHint;
    TextBlock FreeHint;
    StackPanel PageLaunchOptions;
    SettingsCard TabLayoutCard;
    ToggleSwitch MultiRowTabs;
    TextBlock RecoveryTitle;
    StackPanel RecoveryRows;
    SettingsCard AppearanceCard;
    Button AppearanceAction;
    TextBlock AccountDisplayHeading;
    ContentControl AccountDisplayCard;
    SettingsCard WindowTitleSuffixCard;
    TextBox WindowTitleSuffixBox;
    TextBlock LaunchOptionsHeading;
    ContentControl LaunchOptionsCard;
    SettingsCard SnapCard;
    ToggleSwitch SnapSwitch;
    StackPanel SnapFields;
    SettingsCard CaptureCard;
    NumberBox CaptureBox;
    SettingsCard ReleaseCard;
    NumberBox ReleaseBox;
    HyperlinkButton ResetSnap;
    SettingsCard BatchCard;
    Button BatchAction;
    SettingsCard DefaultBatchCard;
    ToggleSwitch DefaultBatch;
    StackPanel winXSection;
    TextBlock CacheSubheading;
    SettingsCard FaviconSettingsCard;
    TextBlock CacheSizeTextBlock;
    Button ClearCacheButton;
    SettingsCard CacheLocationSettingsCard;
    TextBlock CacheLocationTextBlock;
    Button ChangeCache;
    Button OpenCacheFolderButton;
    HyperlinkButton DefaultCache;
    TextBlock BackupSubheading;
    SettingsCard ScheduleCard;
    ToggleSwitch BackupSwitch;
    StackPanel HistoryPanel;
    SettingsCard ExportSettingsCard;
    Button ExportSettingsButton;
    SettingsCard ImportSettingsCard;
    Button ImportSettingsButton;
    AboutSectionControl AboutDetails;
    StackPanel DeveloperPanel;
    TextBlock DeveloperHeading;
    TextBlock DeveloperNotice;
    SettingsCard BoundsCard;
    ToggleSwitch BoundsSwitch;
    SettingsCard PowerModeCard;
    ToggleSwitch PowerModeSwitch;
    Button HideDev;

    ScrollViewer CreatePage(int index)
    {
        var template = (DataTemplate)Container.Resources[sectionKeys[index] + "Template"];
        var root = (ScrollViewer)template.LoadContent();
        TControl Get<TControl>(string name) where TControl : FrameworkElement =>
            root.FindName(name) as TControl ?? throw new InvalidOperationException(name);
        switch (index)
        {
            case 0:
                FullscreenSettingsCard = Get<SettingsCard>("FullscreenSettingsCard");
                FullscreenToggleSwitch = Get<ToggleSwitch>("FullscreenToggleSwitch");
                KeepInTaskbarSettingsCard = Get<SettingsCard>("KeepInTaskbarSettingsCard");
                KeepInTaskbarToggleSwitch = Get<ToggleSwitch>("KeepInTaskbarToggleSwitch");
                AlwaysOnTopSettingsCard = Get<SettingsCard>("AlwaysOnTopSettingsCard");
                AlwaysOnTopToggleSwitch = Get<ToggleSwitch>("AlwaysOnTopToggleSwitch");
                StartupSettingsCard = Get<SettingsCard>("StartupSettingsCard");
                StartWithWindowsToggleSwitch = Get<ToggleSwitch>("StartWithWindowsToggleSwitch");
                HotkeySettingsCard = Get<SettingsCard>("HotkeySettingsCard");
                HotkeyButton = Get<Button>("HotkeyButton");
                HotkeyButton.Click += HotkeyButton_Click;
                LanguageSettingsCard = Get<SettingsCard>("LanguageSettingsCard");
                LanguageComboBox = Get<ComboBox>("LanguageComboBox");
                KeepOpenOnLaunchSettingsCard = Get<SettingsCard>("KeepOpenOnLaunchSettingsCard");
                KeepOpenOnLaunchToggleSwitch = Get<ToggleSwitch>("KeepOpenOnLaunchToggleSwitch");
                break;
            case 1:
                PerTabViewCard = Get<SettingsCard>("PerTabViewCard");
                PerTabViewSwitch = Get<ToggleSwitch>("PerTabViewSwitch");
                ViewScopeHint = Get<TextBlock>("ViewScopeHint");
                TabViewFields = Get<Grid>("TabViewFields");
                TabViewFields.SizeChanged += TabViewFields_SizeChanged;
                TabViewTarget = Get<ComboBox>("TabViewTarget");
                TabViewMode = Get<ComboBox>("TabViewMode");
                TabViewWidth = Get<NumberBox>("TabViewWidth");
                TabViewAlign = Get<ComboBox>("TabViewAlign");
                TabViewFont = Get<ComboBox>("TabViewFont");
                TabViewFontSize = Get<NumberBox>("TabViewFontSize");
                TabViewIconSize = Get<NumberBox>("TabViewIconSize");
                IconLines = Get<ComboBox>("IconLines");
                GridAlignComboBox = Get<ComboBox>("GridAlignComboBox");
                TileWidthBox = Get<NumberBox>("TileWidthBox");
                GapXBox = Get<NumberBox>("GapXBox");
                GapYBox = Get<NumberBox>("GapYBox");
                PageLaunchField = Get<ContentControl>("PageLaunchField");
                MultiLineHint = Get<TextBlock>("MultiLineHint");
                FreeHint = Get<TextBlock>("FreeHint");
                PageLaunchOptions = Get<StackPanel>("PageLaunchOptions");
                break;
            case 2:
                TabLayoutCard = Get<SettingsCard>("TabLayoutCard");
                MultiRowTabs = Get<ToggleSwitch>("MultiRowTabs");
                RecoveryTitle = Get<TextBlock>("RecoveryTitle");
                RecoveryRows = Get<StackPanel>("RecoveryRows");
                break;
            case 3:
                AppearanceCard = Get<SettingsCard>("AppearanceCard");
                AppearanceAction = Get<Button>("AppearanceAction");
                AppearanceAction.Click += Appearance_Click;
                AccountDisplayHeading = Get<TextBlock>("AccountDisplayHeading");
                AccountDisplayCard = Get<ContentControl>("AccountDisplayCard");
                WindowTitleSuffixCard = Get<SettingsCard>("WindowTitleSuffixCard");
                WindowTitleSuffixBox = Get<TextBox>("WindowTitleSuffixBox");
                LaunchOptionsHeading = Get<TextBlock>("LaunchOptionsHeading");
                LaunchOptionsCard = Get<ContentControl>("LaunchOptionsCard");
                SnapCard = Get<SettingsCard>("SnapCard");
                SnapSwitch = Get<ToggleSwitch>("SnapSwitch");
                SnapFields = Get<StackPanel>("SnapFields");
                CaptureCard = Get<SettingsCard>("CaptureCard");
                CaptureBox = Get<NumberBox>("CaptureBox");
                ReleaseCard = Get<SettingsCard>("ReleaseCard");
                ReleaseBox = Get<NumberBox>("ReleaseBox");
                ResetSnap = Get<HyperlinkButton>("ResetSnap");
                break;
            case 4:
                BatchCard = Get<SettingsCard>("BatchCard");
                BatchAction = Get<Button>("BatchAction");
                BatchAction.Click += Batch_Click;
                DefaultBatchCard = Get<SettingsCard>("DefaultBatchCard");
                DefaultBatch = Get<ToggleSwitch>("DefaultBatch");
                break;
            case 5:
                winXSection = Get<StackPanel>("winXSection");
                break;
            case 6:
                CacheSubheading = Get<TextBlock>("CacheSubheading");
                FaviconSettingsCard = Get<SettingsCard>("FaviconSettingsCard");
                CacheSizeTextBlock = Get<TextBlock>("CacheSizeTextBlock");
                ClearCacheButton = Get<Button>("ClearCacheButton");
                ClearCacheButton.Click += ClearCacheButton_Click;
                CacheLocationSettingsCard = Get<SettingsCard>("CacheLocationSettingsCard");
                CacheLocationTextBlock = Get<TextBlock>("CacheLocationTextBlock");
                ChangeCache = Get<Button>("ChangeCache");
                ChangeCache.Click += ChooseCache;
                OpenCacheFolderButton = Get<Button>("OpenCacheFolderButton");
                OpenCacheFolderButton.Click += OpenCacheFolderButton_Click;
                DefaultCache = Get<HyperlinkButton>("DefaultCache");
                DefaultCache.Click += ChooseCache;
                break;
            case 7:
                BackupSubheading = Get<TextBlock>("BackupSubheading");
                ScheduleCard = Get<SettingsCard>("ScheduleCard");
                BackupSwitch = Get<ToggleSwitch>("BackupSwitch");
                HistoryPanel = Get<StackPanel>("HistoryPanel");
                ExportSettingsCard = Get<SettingsCard>("ExportSettingsCard");
                ExportSettingsButton = Get<Button>("ExportSettingsButton");
                ExportSettingsButton.Click += ExportSettingsButton_Click;
                ImportSettingsCard = Get<SettingsCard>("ImportSettingsCard");
                ImportSettingsButton = Get<Button>("ImportSettingsButton");
                ImportSettingsButton.Click += ImportSettingsButton_Click;
                break;
            case 8:
                AboutDetails = Get<AboutSectionControl>("AboutDetails");
                DeveloperPanel = Get<StackPanel>("DeveloperPanel");
                DeveloperHeading = Get<TextBlock>("DeveloperHeading");
                DeveloperNotice = Get<TextBlock>("DeveloperNotice");
                BoundsCard = Get<SettingsCard>("BoundsCard");
                BoundsSwitch = Get<ToggleSwitch>("BoundsSwitch");
                BoundsSwitch.Toggled += BoundsChanged;
                PowerModeCard = Get<SettingsCard>("PowerModeCard");
                PowerModeSwitch = Get<ToggleSwitch>("PowerModeSwitch");
                PowerModeSwitch.Toggled += PowerModeChanged;
                HideDev = Get<Button>("HideDev");
                HideDev.Click += HideDeveloper;
                break;
        }
        Pages.Children.Add(root);
        return root;
    }
}
