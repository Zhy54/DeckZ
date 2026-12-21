using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Linq;

namespace DeckZ;

public sealed partial class SettingsWindow
{
    private async void EditLaunchOptions_Click(object sender, RoutedEventArgs e)
    {
        if (UserSettingsClass.RestartPending) return;
        var body = new StackPanel { Spacing = 10 };
        var options = ProfileStore.Options;
        CheckBox AddFlag(StackPanel target, string label, bool value)
        {
            var box = new CheckBox { Content = AccountText(label), IsChecked = value };
            target.Children.Add(box);
            return box;
        }
        (CheckBox Show, CheckBox Hide) AddEdgeOptions(string label, bool? show, bool hide)
        {
            body.Children.Add(new TextBlock { Text = AccountText(label), Margin = new Thickness(0, 8, 0, 0) });
            return (AddFlag(body, "ShowEntry", show ?? true), AddFlag(body, "HideOnSuccess", hide));
        }

        var account = AddEdgeOptions("Account", options.ShowAccount, options.HideAfterAccount);
        var settings = AddEdgeOptions("Settings", options.ShowWindowsSettings, options.HideAfterWindowsSettings);
        var search = AddEdgeOptions("Search", options.ShowSystemSearch, options.HideAfterSystemSearch);
        var launcher = App.MainWindow;
        var tabs = launcher.Pages;
        var previous = tabs.Select(MainWindow.PageLaunchBehavior).ToArray();
        var values = previous.ToArray();
        var page = new ComboBox { Header = AccountText("Page"), HorizontalAlignment = HorizontalAlignment.Stretch };
        foreach (var tab in tabs) page.Items.Add(tab.Header?.ToString() ?? "");
        var behavior = new ComboBox { Header = AccountText("LaunchBehavior"), HorizontalAlignment = HorizontalAlignment.Stretch };
        foreach (string key in new[] { "InheritGlobal", "AlwaysHide", "KeepVisible" }) behavior.Items.Add(AccountText(key));
        bool syncing = false;
        page.SelectionChanged += (_, _) =>
        {
            syncing = true;
            bool? value = page.SelectedIndex >= 0 ? values[page.SelectedIndex] : null;
            behavior.IsEnabled = page.SelectedIndex >= 0;
            behavior.SelectedIndex = value == null ? 0 : value.Value ? 1 : 2;
            syncing = false;
        };
        behavior.SelectionChanged += (_, _) =>
        {
            if (!syncing && page.SelectedIndex >= 0)
                values[page.SelectedIndex] = behavior.SelectedIndex switch { 1 => true, 2 => false, _ => null };
        };
        body.Children.Add(page);
        body.Children.Add(behavior);
        page.SelectedIndex = tabs.Length == 0 ? -1 : Math.Max(0, Array.IndexOf(tabs, launcher.CurrentPage));
        var error = new TextBlock { TextWrapping = TextWrapping.Wrap };
        body.Children.Add(error);
        var dialog = new ContentDialog
        {
            XamlRoot = Content.XamlRoot,
            Title = AccountText("LaunchOptions"),
            Content = new ScrollViewer { MaxHeight = 470, Content = body },
            PrimaryButtonText = AccountText("Apply"),
            CloseButtonText = LocalizationManager.GetString("ButtonCancel")
        };
        dialog.PrimaryButtonClick += (_, args) =>
        {
            if (UserSettingsClass.RestartPending) return;
            try
            {
                for (int i = 0; i < tabs.Length; i++) MainWindow.SetPageLaunchBehavior(tabs[i], values[i]);
                if (!values.SequenceEqual(previous)) launcher.SaveAllTabs(true);
                ProfileStore.Change(ProfileStore.Options with
                {
                    ShowAccount = account.Show.IsChecked,
                    HideAfterAccount = account.Hide.IsChecked == true,
                    ShowWindowsSettings = settings.Show.IsChecked,
                    HideAfterWindowsSettings = settings.Hide.IsChecked == true,
                    ShowSystemSearch = search.Show.IsChecked,
                    HideAfterSystemSearch = search.Hide.IsChecked == true
                });
            }
            catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException)
            {
                args.Cancel = true;
                error.Text = ex.Message;
                for (int i = 0; i < tabs.Length; i++) MainWindow.SetPageLaunchBehavior(tabs[i], previous[i]);
                if (!values.SequenceEqual(previous)) launcher.SaveAllTabs();
            }
        };
        if (await dialog.ShowAsync() == ContentDialogResult.Primary)
            await launcher.RefreshEdgeAccountAsync();
    }
}
