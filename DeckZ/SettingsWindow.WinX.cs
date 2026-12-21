using System;
using CommunityToolkit.WinUI.Controls;
using System.Linq;
using DeckZ.Classes;
using DeckZ.Controls.GridViewItems;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;

namespace DeckZ;

public sealed partial class SettingsWindow
{
    private readonly StackPanel winXSection = new() { Spacing = 5, Margin = new Thickness(0, 20, 0, 0) };
    private Expander winXPresetExpander, winXRecoveryExpander;
    private bool expandWinXPresets = true, expandWinXRecovery = true;

    private static string WinXText(string key) => LocalizationManager.GetString("WinX" + key);

    private static ToggleSwitch WinXToggle(string label, bool enabled, bool isOn)
    {
        var toggle = new ToggleSwitch
        {
            IsOn = isOn,
            IsEnabled = enabled,
            OnContent = LocalizationManager.GetString("ToggleSwitchOn"),
            OffContent = LocalizationManager.GetString("ToggleSwitchOff")
        };
        AutomationProperties.SetName(toggle, label);
        return toggle;
    }

    private static SettingsCard WinXHotkeyControls(MainWindow main)
    {
        const int alreadyRegistered = 1409;
        string Label(string key) => LocalizationManager.GetString(key);
        var shortcut = WinXToggle(Label("WinXUseAltX"), !UserSettingsClass.RestartPending, main.WinXHotkeyEnabled);
        var retry = new Button { Content = Label("WinXTryAltX") };
        var actions = new FlowLine();
        actions.Children.Add(retry);
        actions.Children.Add(shortcut);
        var card = new SettingsCard
        {
            Header = Label("WinXUseAltX"),
            HeaderIcon = new FontIcon { Glyph = "\uE765" },
            Content = actions
        };
        AutomationProperties.SetLiveSetting(card, Microsoft.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);

        void Display()
        {
            var state = main.WinXHotkeyError switch
            {
                alreadyRegistered => Label("WinXAltXOccupied"),
                int error when error != 0 => $"{Label("WinXHotkeyFailed")} ({error})",
                _ when main.WinXHotkeyRegistered => Label("WinXAltXRegistered"),
                _ when main.WinXHotkeyEnabled => Label("WinXAltXHidden"),
                _ when ProfileLocation.Current.IsTest && LocalOptions.Current.WinXShortcut == null => Label("WinXAltXTrialOff"),
                _ => Label("WinXAltXOff")
            };
            card.Description = state;
            retry.Visibility = main.WinXVisible && main.WinXHotkeyEnabled && main.WinXHotkeyError != 0
                ? Visibility.Visible : Visibility.Collapsed;
        }

        bool restoring = false;
        shortcut.Toggled += (_, _) =>
        {
            if (restoring) return;
            if (main.SetWinXHotkeyEnabled(shortcut.IsOn))
            {
                Display();
                return;
            }
            restoring = true;
            shortcut.IsOn = main.WinXHotkeyEnabled;
            restoring = false;
            card.Description = Label("WinXAltXSaveFailed");
        };
        retry.Click += (_, _) =>
        {
            main.SetWinXHotkeyEnabled(true);
            Display();
        };
        Display();
        return card;
    }

    private void RefreshWinXSection()
    {
        var main = App.MainWindow;
        if (main == null) return;
        string Label(string key) => LocalizationManager.GetString(key);
        if (winXPresetExpander != null) expandWinXPresets = winXPresetExpander.IsExpanded;
        if (winXRecoveryExpander != null) expandWinXRecovery = winXRecoveryExpander.IsExpanded;
        winXPresetExpander = winXRecoveryExpander = null;
        winXSection.Children.Clear();
        winXSection.Children.Add(WinXSettingsHeading());
        var toggle = WinXToggle(Label("WinXShow"), main.CanChangeWinX, main.WinXVisible);
        toggle.Toggled += (_, _) =>
        {
            if (toggle.IsOn == main.WinXVisible) return;
            main.SetWinXVisible(toggle.IsOn);
            DispatcherQueue.TryEnqueue(RefreshWinXSection);
        };
        winXSection.Children.Add(new SettingsCard
        {
            Header = Label("WinXShow"),
            HeaderIcon = new FontIcon { Glyph = "\uE8FD" },
            Content = toggle
        });
        winXSection.Children.Add(WinXHotkeyControls(main));
        if (!main.WinXVisible) return;

        var active = main.WinXPresets.Select(tile => tile.PresetId).ToHashSet();
        var commands = new Grid { RowSpacing = 2, ColumnSpacing = 16 };
        commands.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        commands.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(0) });
        foreach (var command in WinXCommands.Presets)
        {
            var box = new CheckBox
            {
                Content = new TextBlock { Text = command.Label, TextWrapping = TextWrapping.Wrap },
                HorizontalAlignment = HorizontalAlignment.Stretch,
                IsChecked = active.Contains(command.Id),
                IsEnabled = main.CanChangeWinX
            };
            box.Click += (_, _) =>
            {
                main.SetWinXCommand(command, box.IsChecked == true);
                DispatcherQueue.TryEnqueue(RefreshWinXSection);
            };
            commands.Children.Add(box);
        }
        int columns = 0;
        void LayoutCommands(double width)
        {
            int next = width >= 480 ? 2 : 1;
            if (columns == next) return;
            columns = next;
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
        LayoutCommands(0);
        commands.SizeChanged += (_, e) => LayoutCommands(e.NewSize.Width);
        var reset = new Button
        {
            Content = new TextBlock { Text = Label("WinXReset"), TextWrapping = TextWrapping.Wrap },
            IsEnabled = main.CanChangeWinX,
            HorizontalAlignment = HorizontalAlignment.Right
        };
        reset.Click += (_, _) =>
        {
            main.ResetWinXItems();
            RefreshWinXSection();
        };
        var presetBody = new StackPanel { Spacing = 12 };
        presetBody.Children.Add(commands);
        presetBody.Children.Add(reset);
        winXPresetExpander = WinXExpander(WinXText("Presets"), presetBody, expandWinXPresets);
        winXSection.Children.Add(winXPresetExpander);

        var removed = main.WinXRemoved;
        if (removed.Count == 0) return;
        var recovery = new StackPanel { Spacing = 8 };
        foreach (var item in removed)
        {
            string name = item switch
            {
                GridViewTile tile => tile.DisplayText,
                GridViewTileGroup group => group.DisplayText,
                _ => ""
            };
            var restore = new Button
            {
                Content = Label("WinXRestore"),
                IsEnabled = main.CanChangeWinX
            };
            AutomationProperties.SetName(restore, $"{Label("WinXRestore")} · {name}");
            restore.Click += (_, _) =>
            {
                main.RestoreWinXItem(item);
                RefreshWinXSection();
            };
            var row = new Grid { ColumnSpacing = 12 };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.Children.Add(new TextBlock
            {
                Text = name,
                TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center
            });
            Grid.SetColumn(restore, 1);
            row.Children.Add(restore);
            recovery.Children.Add(row);
        }
        winXRecoveryExpander = WinXExpander(Label("WinXRemoved"), recovery, expandWinXRecovery);
        winXSection.Children.Add(winXRecoveryExpander);
    }

    private static TextBlock WinXSettingsHeading() => new()
    {
        Text = SectionText("WinX"),
        FontSize = 20,
        FontWeight = Microsoft.UI.Text.FontWeights.SemiBold
    };

    private static Expander WinXExpander(string label, FrameworkElement content, bool expanded) => new()
    {
        Header = label,
        Content = content,
        IsExpanded = expanded,
        Padding = new Thickness(14),
        HorizontalAlignment = HorizontalAlignment.Stretch,
        HorizontalContentAlignment = HorizontalAlignment.Stretch
    };
}
