using System;
using System.Linq;
using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DeckZ;

public sealed partial class SettingsWindow
{
    private static readonly string[] tabViewAlignments = { "left", "center", "right", "fill" };
    private sealed record TabViewChoice(TabViewItem Tab, string Title);
    private TabViewChoice[] tabViewChoices = Array.Empty<TabViewChoice>();
    private bool readingTabView;

    private static string TabViewText(string key) => LocalizationManager.GetString("TabView" + key);

    private void InitializeTabViews()
    {
        TabViewTarget.DropDownOpened += (_, _) => RefreshTabViewChoices();
        TabViewTarget.SelectionChanged += (_, _) =>
        {
            if (readingTabView) return;
            TabViewSaveError.Visibility = Visibility.Collapsed;
            ReadTabView();
        };
        Activated += (_, e) =>
        {
            if (e.WindowActivationState != WindowActivationState.Deactivated) RefreshTabViewChoices();
        };
        TabViewMode.SelectionChanged += (_, _) => SaveTabView();
        TabViewAlign.SelectionChanged += (_, _) => SaveTabView();
        TabViewFont.SelectionChanged += (_, _) => SaveTabView();
        TabViewWidth.ValueChanged += (_, _) => SaveTabView();
        TabViewFontSize.ValueChanged += (_, _) => SaveTabView();
        TabViewIconSize.ValueChanged += (_, _) => SaveTabView();
    }

    private void LocalizeTabViews()
    {
        TabViewsHeading.Text = SectionText("TabViews");
        TabViewTarget.Header = TabViewText("Target");
        TabViewMode.Header = TabViewText("Menu");
        TabViewWidth.Header = TabViewText("Width");
        TabViewAlign.Header = TabViewText("Alignment");
        TabViewFont.Header = TabViewText("Font");
        TabViewFontSize.Header = TabViewText("FontSize");
        TabViewIconSize.Header = TabViewText("IconSize");
        TabViewSaveError.Text = LocalizationManager.GetString("Editor_SaveError");

        readingTabView = true;
        try
        {
            TabViewMode.ItemsSource = new[] { TabViewText("Grid"), TabViewText("List") };
            TabViewAlign.ItemsSource = new[] { "Left", "Center", "Right", "Fill" }.Select(TabViewText).ToArray();
            if (TabViewFont.Items.Count == 0)
            {
                TabViewFont.Items.Add(TabViewText("DefaultFont"));
                foreach (string font in InstalledFontNames.Value) TabViewFont.Items.Add(font);
            }
            else
            {
                TabViewFont.Items[0] = TabViewText("DefaultFont");
            }
        }
        finally { readingTabView = false; }
        RefreshTabViewChoices();
    }

    private TabViewItem TabForViewSettings
        => TabViewTarget.SelectedIndex is int index && index >= 0 && index < tabViewChoices.Length
            ? tabViewChoices[index].Tab : null;

    private void RefreshTabViewChoices()
    {
        var launcher = App.MainWindow;
        var selected = TabForViewSettings ?? launcher.CurrentPage;
        var choices = launcher.Pages.Select(tab => new TabViewChoice(tab, tab.Header?.ToString() ?? "")).ToArray();
        if (!tabViewChoices.SequenceEqual(choices))
        {
            readingTabView = true;
            try
            {
                tabViewChoices = choices;
                TabViewTarget.ItemsSource = choices.Select(choice => choice.Title).ToArray();
                int index = Array.FindIndex(choices, choice => choice.Tab == selected);
                if (index < 0) index = Array.FindIndex(choices, choice => choice.Tab == launcher.CurrentPage);
                TabViewTarget.SelectedIndex = index < 0 && choices.Length > 0 ? 0 : index;
            }
            finally { readingTabView = false; }
        }
        ReadTabView();
    }

    private void ReadTabView()
    {
        var tab = TabForViewSettings;
        var view = MainWindow.SavedView(tab) ?? TabViewOptions.Default;
        bool enabled = tab != null && App.MainWindow.CanSetTabView;
        readingTabView = true;
        try
        {
            TabViewMode.IsEnabled = TabViewAlign.IsEnabled = TabViewFont.IsEnabled =
                TabViewWidth.IsEnabled = TabViewFontSize.IsEnabled = TabViewIconSize.IsEnabled = enabled;
            TabViewMode.SelectedIndex = view.IsList ? 1 : 0;
            TabViewAlign.SelectedIndex = Array.IndexOf(tabViewAlignments, view.ListAlignment);
            TabViewWidth.Value = view.ListColumnWidth;
            TabViewFontSize.Value = view.ListFontSize;
            TabViewIconSize.Value = view.ListIconSize;
            if (TabViewFont.Items.Count == 0) return;
            if (!string.IsNullOrEmpty(view.ListFontFamily) && !TabViewFont.Items.Contains(view.ListFontFamily))
                TabViewFont.Items.Add(view.ListFontFamily);
            TabViewFont.SelectedIndex = view.ListFontFamily.Length == 0 ? 0 : TabViewFont.Items.IndexOf(view.ListFontFamily);
        }
        finally { readingTabView = false; }
    }

    private void SaveTabView()
    {
        if (readingTabView || TabForViewSettings is not TabViewItem tab || !App.MainWindow.CanSetTabView ||
            TabViewMode.SelectedIndex < 0 || TabViewAlign.SelectedIndex < 0 || TabViewFont.SelectedIndex < 0 ||
            !double.IsFinite(TabViewWidth.Value) || !double.IsFinite(TabViewFontSize.Value) ||
            !double.IsFinite(TabViewIconSize.Value)) return;

        try
        {
            App.MainWindow.SetTabView(tab, new TabViewOptions
            {
                Mode = TabViewMode.SelectedIndex == 1 ? "list" : "grid",
                ListAlignment = tabViewAlignments[TabViewAlign.SelectedIndex],
                ListFontFamily = TabViewFont.SelectedIndex == 0 ? "" : (string)TabViewFont.SelectedItem,
                ListColumnWidth = TabViewWidth.Value,
                ListFontSize = TabViewFontSize.Value,
                ListIconSize = TabViewIconSize.Value
            });
            TabViewSaveError.Visibility = Visibility.Collapsed;
        }
        catch (Exception error)
        {
            System.Diagnostics.Debug.WriteLine(error);
            ReadTabView();
            TabViewSaveError.Visibility = Visibility.Visible;
        }
    }
}
