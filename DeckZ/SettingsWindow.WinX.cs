using System;
using System.Linq;
using DeckZ.Classes;
using DeckZ.Controls.GridViewItems;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Automation;

namespace DeckZ;

public sealed partial class SettingsWindow
{
    private readonly StackPanel winXSection = new() { Spacing = 8 };

    private static StackPanel WinXHotkeyControls(MainWindow main)
    {
        const int alreadyRegistered = 1409;
        string Label(string key) => LocalizationManager.GetString(key);
        var box = new StackPanel { Spacing = 4 };
        var shortcut = new ToggleSwitch
        {
            Header = Label("WinXUseAltX"),
            IsOn = main.WinXHotkeyEnabled,
            IsEnabled = !UserSettingsClass.RestartPending
        };
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        AutomationProperties.SetLiveSetting(status, Microsoft.UI.Xaml.Automation.Peers.AutomationLiveSetting.Polite);
        var retry = new Button { Content = Label("WinXTryAltX") };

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
            status.Text = state;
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
            status.Text = Label("WinXAltXSaveFailed");
        };
        retry.Click += (_, _) =>
        {
            main.SetWinXHotkeyEnabled(true);
            Display();
        };
        box.Children.Add(shortcut);
        box.Children.Add(status);
        box.Children.Add(retry);
        Display();
        return box;
    }

    private void RefreshWinXSection()
    {
        var main = App.MainWindow;
        if (main == null) return;
        string Label(string key) => LocalizationManager.GetString(key);
        winXSection.Children.Clear();
        winXSection.Children.Add(new TextBlock { Text = SectionText("WinX"), FontSize = 20, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        var toggle = new ToggleSwitch
        {
            Header = Label("WinXShow"),
            IsOn = main.WinXVisible,
            IsEnabled = main.CanChangeWinX
        };
        toggle.Toggled += (_, _) =>
        {
            if (toggle.IsOn == main.WinXVisible) return;
            main.SetWinXVisible(toggle.IsOn);
            DispatcherQueue.TryEnqueue(RefreshWinXSection);
        };
        winXSection.Children.Add(toggle);
        winXSection.Children.Add(WinXHotkeyControls(main));
        if (!main.WinXVisible) return;

        var active = main.WinXPresets.Select(tile => tile.PresetId).ToHashSet();
        var commands = new FlowLine();
        foreach (var command in WinXCommands.Presets)
        {
            var box = new CheckBox
            {
                Content = command.Label,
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
        winXSection.Children.Add(commands);
        var reset = new Button { Content = Label("WinXReset"), IsEnabled = main.CanChangeWinX };
        reset.Click += (_, _) =>
        {
            main.ResetWinXItems();
            RefreshWinXSection();
        };
        winXSection.Children.Add(reset);
        if (main.WinXRemoved.Count == 0) return;
        winXSection.Children.Add(new TextBlock { Text = Label("WinXRemoved"), FontSize = 18 });
        foreach (var item in main.WinXRemoved)
        {
            string name = item switch
            {
                GridViewTile tile => tile.DisplayText,
                GridViewTileGroup group => group.DisplayText,
                _ => ""
            };
            var restore = new Button
            {
                Content = $"{Label("WinXRestore")} · {name}",
                IsEnabled = main.CanChangeWinX
            };
            restore.Click += (_, _) =>
            {
                main.RestoreWinXItem(item);
                RefreshWinXSection();
            };
            winXSection.Children.Add(restore);
        }
    }
}
