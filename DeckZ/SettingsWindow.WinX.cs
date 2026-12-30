using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.WinUI.Controls;
using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;

namespace DeckZ;

public sealed partial class SettingsWindow
{
    // The preset IDs and artwork are fixed. A new launcher snapshot changes only values,
    // permissions and the optional recovery list. Never recreate the artwork on activation.
    ToggleSwitch winXVisible;
    SettingsCard winXVisibilityCard, winXKeysCard;
    Button winXKeys, winXReset;
    Border winXPresetGroup, winXRecoveryGroup;
    TextBlock winXPresetHeader, winXRecoveryHeader;
    StackPanel winXRecovery;
    readonly List<(WinXCommand Command, CheckBox Box, TextBlock Title)> winXRows = new();
    RemovedInfo[] shownRemoved = Array.Empty<RemovedInfo>();
    string winXLanguage;
    long winXRevision = -1;
    bool updatingWinX;
    int winXColumns;

    private void RefreshWinXSection()
    {
        var main = ManagementClient.Current;
        if (main == null || closed || updatingWinX) return;
        updatingWinX = true;
        try
        {
            if (winXVisible == null)
            {
                winXVisible = new ToggleSwitch();
                winXVisible.Toggled += (_, _) =>
                {
                    if (updatingWinX || winXVisible.IsOn == main.WinXVisible) return;
                    winXRevision = -1;
                    main.SetWinXVisible(winXVisible.IsOn);
                    DispatcherQueue.TryEnqueue(RefreshWinXSection);
                };
                winXVisibilityCard = new SettingsCard
                {
                    HeaderIcon = new FontIcon { Glyph = "\uE8FD" }, Content = winXVisible
                };
                winXKeys = new Button();
                winXKeys.Click += HotkeyButton_Click;
                winXKeysCard = new SettingsCard { Content = winXKeys };
                winXSection.Children.Add(winXVisibilityCard);
                winXSection.Children.Add(winXKeysCard);
            }

            var state = main.State;
            string language = LocalizationManager.GetCurrentLanguage();
            bool translate = winXLanguage != language;
            if (!translate && winXRevision == state.Revision) return;
            if (translate)
            {
                ToggleLabels(winXVisible);
                winXVisibilityCard.Header = T("WinXShow");
                AutomationProperties.SetName(winXVisible, T("WinXShow"));
                winXKeys.Content = T("HotkeyTooltip");
                winXKeysCard.Header = T("WinXUseAltX");
                winXKeysCard.Description = T("WinXAltXHidden") + " " + T("SettingsIndependent");
            }
            winXVisible.IsOn = state.WinX;
            winXVisible.IsEnabled = state.ChangeWinX;
            winXKeys.IsEnabled = !state.Restart;
            if (!state.WinX)
            {
                if (winXPresetGroup != null) winXPresetGroup.Visibility = Visibility.Collapsed;
                if (winXRecoveryGroup != null) winXRecoveryGroup.Visibility = Visibility.Collapsed;
                // A language change also needs to reach the hidden rows when shown again.
                winXLanguage = null;
                return;
            }
            if (winXPresetGroup == null) BuildWinXPresets();
            winXPresetGroup.Visibility = Visibility.Visible;
            if (translate)
            {
                winXPresetHeader.Text = T("WinXPresets");
                ((TextBlock)winXReset.Content).Text = T("WinXReset");
            }

            foreach (var (command, box, title) in winXRows)
            {
                if (translate)
                {
                    title.Text = command.Label;
                    AutomationProperties.SetName(box, title.Text);
                }
                bool on = Array.IndexOf(state.Presets, command.Id) >= 0;
                if (box.IsChecked != on) box.IsChecked = on;
                if (box.IsEnabled != state.ChangeWinX) box.IsEnabled = state.ChangeWinX;
            }
            winXReset.IsEnabled = state.ChangeWinX;
            RefreshRemoved(state,translate);
            winXLanguage = language;
            winXRevision = state.Revision;
        }
        finally { updatingWinX = false; }
    }

    void BuildWinXPresets()
    {
        var commands = new Grid { RowSpacing = 2, ColumnSpacing = 16 };
        commands.ColumnDefinitions.Add(new ColumnDefinition());
        commands.ColumnDefinitions.Add(new ColumnDefinition());
        foreach (var command in WinXCommands.Presets)
        {
            var label = new Grid { ColumnSpacing = 8 };
            label.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            label.ColumnDefinitions.Add(new ColumnDefinition());
            label.Children.Add(new Image { Source = WinXCommands.Artwork(command.Id, 20), Width = 20, Height = 20 });
            var title = new TextBlock { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(title, 1);
            label.Children.Add(title);
            var box = new CheckBox { Template = SettingsCheck, Content = label, Tag = command, HorizontalAlignment = HorizontalAlignment.Stretch };
            box.Click += WinXPresetClicked;
            winXRows.Add((command, box, title));
            commands.Children.Add(box);
        }
        LayoutWinXCommands(commands, CanvasArea.ActualWidth - 94);
        commands.SizeChanged += (sender, e) => LayoutWinXCommands((Grid)sender, e.NewSize.Width);
        winXReset = new Button
        {
            Content = new TextBlock { TextWrapping = TextWrapping.Wrap },
            HorizontalAlignment = HorizontalAlignment.Right
        };
        winXReset.Click += (_, _) =>
        {
            ManagementClient.Current.ResetWinXItems();
            RefreshWinXSection();
        };
        var body = new StackPanel { Spacing = 12 };
        body.Children.Add(commands);
        body.Children.Add(winXReset);
        winXPresetGroup = WinXGroup(out winXPresetHeader, body);
        winXSection.Children.Add(winXPresetGroup);
    }

    void WinXPresetClicked(object sender, RoutedEventArgs args)
    {
        if (updatingWinX || sender is not CheckBox { Tag: WinXCommand command } box) return;
        winXRevision = -1;
        ManagementClient.Current.SetWinXCommand(command, box.IsChecked == true);
        // Refresh from the acknowledged state even if the operation failed.
        DispatcherQueue.TryEnqueue(RefreshWinXSection);
    }

    void LayoutWinXCommands(Grid commands, double width)
    {
        int columns = width >= 480 ? 2 : 1;
        if (winXColumns == columns) return;
        winXColumns = columns;
        commands.ColumnDefinitions[1].Width = columns == 2 ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        int rows = (commands.Children.Count + columns - 1) / columns;
        commands.RowDefinitions.Clear();
        for (int row = 0; row < rows; row++)
            commands.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        for (int i = 0; i < commands.Children.Count; i++)
        {
            Grid.SetRow((FrameworkElement)commands.Children[i], i / columns);
            Grid.SetColumn((FrameworkElement)commands.Children[i], i % columns);
        }
    }

    void RefreshRemoved(LauncherState state, bool translate)
    {
        if (state.Removed.Length == 0 && winXRecovery == null) return;
        if (winXRecovery == null)
        {
            winXRecovery = new StackPanel { Spacing = 8 };
            winXRecoveryGroup = WinXGroup(out winXRecoveryHeader, winXRecovery);
            winXSection.Children.Add(winXRecoveryGroup);
            translate = true;
        }
        winXRecoveryGroup.Visibility = ShowIf(state.Removed.Length != 0);
        if (translate || !shownRemoved.SequenceEqual(state.Removed))
        {
            winXRecoveryHeader.Text = T("WinXRemoved");
            winXRecovery.Children.Clear();
            foreach (var item in state.Removed)
            {
                var restore = new Button { Content = T("WinXRestore"), Tag = item };
                AutomationProperties.SetName(restore, $"{restore.Content} · {item.DisplayText}");
                restore.Click += RestoreRemoved;
                var row = new Grid { ColumnSpacing = 12 };
                row.ColumnDefinitions.Add(new ColumnDefinition());
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.Children.Add(new TextBlock { Text = item.DisplayText, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
                Grid.SetColumn(restore, 1);
                row.Children.Add(restore);
                winXRecovery.Children.Add(row);
            }
            shownRemoved = state.Removed;
        }
        foreach (Grid row in winXRecovery.Children)
            ((Button)row.Children[1]).IsEnabled = state.ChangeWinX;
    }

    void RestoreRemoved(object sender, RoutedEventArgs args)
    {
        if (sender is not Button { Tag: RemovedInfo item }) return;
        ManagementClient.Current.RestoreWinXItem(item);
        RefreshWinXSection();
    }

    Border WinXGroup(out TextBlock heading, FrameworkElement content)
    {
        var body = new StackPanel { Spacing = 12 };
        heading = new TextBlock { TextWrapping = TextWrapping.Wrap, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold };
        body.Children.Add(heading);
        body.Children.Add(content);
        return new Border { Style = (Style)Container.Resources["SettingsGroupCardStyle"], Child = body };
    }
}
