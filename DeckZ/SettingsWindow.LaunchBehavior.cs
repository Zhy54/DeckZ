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
        var options = draft.Options;

        void AddFlag(FlowLine row, string label, bool value, Func<EditorOptions, bool, EditorOptions> change)
        {
            var box = new CheckBox { Template = SettingsCheck, Content = AccountText(label), IsChecked = value };
            row.Children.Add(box);
            box.Click += (_, _) => EditOptions(change(draft.Options, box.IsChecked == true));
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
    }

    ComboBox launchBehavior;
    Button inheritView;
    ManagedPage launchTarget;
    string launchLanguage;
    bool updatingLaunch;
    private void BuildPageLaunchOptions(ManagedPage tab)
    {
        launchTarget = tab;
        PageLaunchField.Visibility = PageLaunchOptions.Visibility = ShowIf(tab != null);
        if (tab == null) return;

        updatingLaunch = true;
        try
        {
            if (launchBehavior == null)
            {
                inheritView = new Button();
                inheritView.Click += (_, _) =>
                {
                    if (launchTarget == null) return;
                    if (HasInvalidView) { Error(T("SettingsInvalid")); return; }
                    ChangePage(launchTarget, PageValue(launchTarget) with { View = null });
                    ReadTabView();
                };
                launchBehavior = new ComboBox { HorizontalAlignment = HorizontalAlignment.Stretch };
                launchBehavior.SelectionChanged += (_, _) =>
                {
                    if (updatingLaunch || readingTabView || launchTarget == null || launchBehavior.SelectedIndex < 0) return;
                    bool? value = launchBehavior.SelectedIndex switch { 1 => true, 2 => false, _ => null };
                    ChangePage(launchTarget, PageValue(launchTarget) with { Hide = value });
                };
                PageLaunchField.Content = launchBehavior;
                PageLaunchOptions.Children.Add(inheritView);
            }
            if (launchLanguage != LocalizationManager.GetCurrentLanguage())
            {
                launchLanguage = LocalizationManager.GetCurrentLanguage();
                launchBehavior.Header = AccountText("LaunchBehavior");
                launchBehavior.ItemsSource = new[] { AccountText("InheritGlobal"), AccountText("AlwaysHide"), AccountText("KeepVisible") };
                inheritView.Content = SectionText("InheritView");
            }
            var prefs = PageValue(tab);
            inheritView.IsEnabled = prefs.View != null && CanEdit(tab);
            launchBehavior.SelectedIndex = prefs.Hide == null ? 0 : prefs.Hide.Value ? 1 : 2;
        }
        finally { updatingLaunch = false; }
    }
}
