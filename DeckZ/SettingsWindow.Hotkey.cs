using DeckZ.Classes;
using DeckZ.Hotkeys;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using System;
using System.Collections.Generic;

namespace DeckZ;

public sealed partial class SettingsWindow
{
    private async void HotkeyButton_Click(object sender, RoutedEventArgs e)
    {
        var main = ManagementClient.Current;
        if (main == null || UserSettingsClass.RestartPending) return;
        static string Label(string suffix) => LocalizationManager.GetString("Keys" + suffix);
        var panel = new StackPanel { Spacing = 9 };
        var fields = new Dictionary<Destination, TextBox>();
        panel.Children.Add(new TextBlock { Text = Label("Hint"), TextWrapping = TextWrapping.Wrap });
        foreach (var target in Enum.GetValues<Destination>())
        {
            string title = Label(target.ToString());
            string chord = main.CurrentShortcuts[target] ?? "";
            string status = main.Registered(target) ? Label("On")
                : chord.Length == 0 ? Label("Off")
                : target == Destination.WinX && !main.WinXVisible ? Label("Hidden") : Label("Idle");
            var row = new Grid { ColumnSpacing = 6, RowSpacing = 4 };
            row.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            row.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var header = new TextBlock
            {
                Text = title + "   ·   " + Label("State") + " " + status,
                TextWrapping = TextWrapping.Wrap
            };
            Grid.SetColumnSpan(header, 2);
            row.Children.Add(header);
            var field = fields[target] = new TextBox
            {
                Text = chord, PlaceholderText = Label("Off"), MaxLength = 48, IsSpellCheckEnabled = false
            };
            AutomationProperties.SetName(field, title);
            Grid.SetRow(field, 1);
            row.Children.Add(field);
            var choices = new MenuFlyout();
            void Add(string text, string value)
            {
                var option = new MenuFlyoutItem { Text = text };
                option.Click += (_, _) => field.Text = value;
                choices.Items.Add(option);
            }
            string standard = ShortcutPlan.Defaults[target];
            Add(standard, standard);
            Add("Alt+Space", "Alt+Space");
            if (target != Destination.Search)
            {
                string legacy = target == Destination.Launcher ? "Alt+Z" : "Alt+X";
                Add(legacy, legacy);
            }
            Add(Label("Off"), "");
            var dropdown = new DropDownButton { Content = Label("Choose"), Flyout = choices };
            AutomationProperties.SetName(dropdown, title + " " + Label("Choose"));
            Grid.SetRow(dropdown, 1);
            Grid.SetColumn(dropdown, 1);
            row.Children.Add(dropdown);
            panel.Children.Add(row);
        }
        panel.Children.Add(new TextBlock { Text = Label("Reserved"), TextWrapping = TextWrapping.Wrap, FontSize = 13 });
        var error = new TextBlock { TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed };
        panel.Children.Add(error);
        var dialog = new ContentDialog
        {
            XamlRoot = Container.XamlRoot, Title = Label("Title"),
            Content = new ScrollViewer { Content = panel, MaxHeight = 440, VerticalScrollBarVisibility = ScrollBarVisibility.Auto },
            PrimaryButtonText = Label("Apply"), SecondaryButtonText = Label("Reset"),
            CloseButtonText = LocalizationManager.GetString("ButtonCancel")
        };
        dialog.SecondaryButtonClick += (_, args) =>
        {
            args.Cancel = true;
            foreach (var (target, field) in fields) field.Text = ShortcutPlan.Defaults[target];
            error.Visibility = Visibility.Collapsed;
        };
        dialog.PrimaryButtonClick += (_, args) =>
        {
            string Read(Destination target) => fields[target].Text.Trim();
            try
            {
                var plan = new ShortcutPlan(Read(Destination.Launcher), Read(Destination.WinX), Read(Destination.Search));
                if (main.SaveShortcuts(plan) is not { } failed) return;
                string key = failed.Code switch { 1409 => "Conflict", 87 => "Invalid", _ => "Failed" };
                error.Text = $"{Label(failed.Target.ToString())} ({failed.Code})  " + Label(key);
            }
            catch (Exception ex) { error.Text = Label("Failed") + "\n" + ex.Message; }
            args.Cancel = true;
            error.Visibility = Visibility.Visible;
            DispatcherQueue.TryEnqueue(() => error.StartBringIntoView());
        };
        await dialog.ShowAsync();
    }
}
