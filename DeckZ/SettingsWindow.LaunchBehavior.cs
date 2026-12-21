using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.IO;

namespace DeckZ;

public sealed partial class SettingsWindow
{
    private void BuildLaunchOptions()
    {
        if (UserSettingsClass.RestartPending) return;
        var body = new StackPanel { Spacing = 10 };
        LaunchOptionsCard.Content = body;
        var options = ProfileStore.Options;
        var launcher = App.MainWindow;
        var error = new TextBlock { TextWrapping = TextWrapping.Wrap };

        void AddFlag(FlowLine row, string label, bool value, Func<EditorOptions, bool, EditorOptions> change)
        {
            var box = new CheckBox { Content = AccountText(label), IsChecked = value };
            row.Children.Add(box);
            bool restoring = false;
            box.Click += (_, _) =>
            {
                if (restoring) return;
                bool next = box.IsChecked == true;
                try
                {
                    if (UserSettingsClass.RestartPending)
                    {
                        box.IsChecked = !next;
                        return;
                    }
                    ProfileStore.Change(change(ProfileStore.Options, next));
                    error.Text = "";
                    launcher.RefreshEdgeVisibility();
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    restoring = true;
                    box.IsChecked = !next;
                    restoring = false;
                    error.Text = ex.Message;
                }
            };
        }

        FlowLine StartRow(string key)
        {
            body.Children.Add(new TextBlock { Text = AccountText(key), FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
            var row = new FlowLine();
            body.Children.Add(row);
            return row;
        }

        var account = StartRow("Account");
        AddFlag(account, "ShowEntry", options.ShowAccount != false, (o, v) => o with { ShowAccount = v });
        AddFlag(account, "HideOnSuccess", options.HideAfterAccount, (o, v) => o with { HideAfterAccount = v });
        var settings = StartRow("Settings");
        AddFlag(settings, "ShowEntry", options.ShowWindowsSettings != false, (o, v) => o with { ShowWindowsSettings = v });
        AddFlag(settings, "HideOnSuccess", options.HideAfterWindowsSettings, (o, v) => o with { HideAfterWindowsSettings = v });
        var search = StartRow("Search");
        AddFlag(search, "ShowEntry", options.ShowSystemSearch != false, (o, v) => o with { ShowSystemSearch = v });
        AddFlag(search, "HideOnSuccess", options.HideAfterSystemSearch, (o, v) => o with { HideAfterSystemSearch = v });
        AddFlag(StartRow("Power"), "ShowEntry", options.ShowPower != false, (o, v) => o with { ShowPower = v });

        body.Children.Add(error);
    }

    private void BuildPageLaunchOptions()
    {
        var launcher = App.MainWindow;
        var body = PageLaunchOptions;
        body.Children.Clear();
        var error = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var tabs = launcher.Pages;
        var page = new ComboBox { Header = AccountText("Page"), HorizontalAlignment = HorizontalAlignment.Stretch };
        foreach (var tab in tabs) page.Items.Add(tab.Header?.ToString() ?? "");
        var behavior = new ComboBox { Header = AccountText("LaunchBehavior"), HorizontalAlignment = HorizontalAlignment.Stretch };
        foreach (string key in new[] { "InheritGlobal", "AlwaysHide", "KeepVisible" }) behavior.Items.Add(AccountText(key));
        bool syncing = false;
        void SelectBehavior(bool? value)
        {
            syncing = true;
            behavior.SelectedIndex = value == null ? 0 : value.Value ? 1 : 2;
            syncing = false;
        }
        page.SelectionChanged += (_, _) =>
        {
            behavior.IsEnabled = page.SelectedIndex >= 0;
            SelectBehavior(behavior.IsEnabled ? MainWindow.PageLaunchBehavior(tabs[page.SelectedIndex]) : null);
        };
        behavior.SelectionChanged += (_, _) =>
        {
            if (syncing || page.SelectedIndex < 0) return;
            var tab = tabs[page.SelectedIndex];
            bool? previous = MainWindow.PageLaunchBehavior(tab);
            bool? value = behavior.SelectedIndex switch { 1 => true, 2 => false, _ => null };
            if (value == previous) return;
            if (UserSettingsClass.RestartPending)
            {
                SelectBehavior(previous);
                return;
            }
            try
            {
                MainWindow.SetPageLaunchBehavior(tab, value);
                launcher.SaveAllTabs(true);
                error.Text = "";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                MainWindow.SetPageLaunchBehavior(tab, previous);
                SelectBehavior(previous);
                error.Text = ex.Message;
            }
        };
        body.Children.Add(page);
        body.Children.Add(behavior);
        body.Children.Add(error);
        behavior.IsEnabled = tabs.Length > 0;
        page.SelectedIndex = tabs.Length == 0 ? -1 : Math.Max(0, Array.IndexOf(tabs, launcher.CurrentPage));
    }
}
