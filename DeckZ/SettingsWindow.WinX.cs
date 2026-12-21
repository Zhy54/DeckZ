using System;
using System.Linq;
using DeckZ.Classes;
using DeckZ.Controls.GridViewItems;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DeckZ;

public sealed partial class SettingsWindow
{
    private readonly StackPanel winXSection = new() { Spacing = 8 };

    private void RefreshWinXSection()
    {
        var main = App.MainWindow;
        if (main == null) return;
        string Label(string key) => LocalizationManager.GetString(key);
        winXSection.Children.Clear();
        winXSection.Children.Add(new TextBlock { Text = "Win+X", FontSize = 24 });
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
        if (main.WinXHotkeyError != 0)
            winXSection.Children.Add(new TextBlock
            {
                Text = $"{Label("WinXHotkeyFailed")} ({main.WinXHotkeyError})",
                TextWrapping = TextWrapping.Wrap
            });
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
