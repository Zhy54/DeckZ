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
    private bool tabFontsLoaded;
    private int fieldsPerRow;
    private bool targetFieldVisible, launchFieldVisible;

    private void TabViewFields_SizeChanged(object sender, SizeChangedEventArgs e) => LayoutTabViewFields();

    private void LayoutTabViewFields()
    {
        int columns = TabViewFields.ActualWidth >= 525 ? 2 : 1;
        bool hasTarget = TabViewTarget.Visibility == Visibility.Visible;
        bool hasLaunch = PageLaunchField.Visibility == Visibility.Visible;
        if (fieldsPerRow == columns && targetFieldVisible == hasTarget && launchFieldVisible == hasLaunch) return;
        fieldsPerRow = columns;
        targetFieldVisible = hasTarget;
        launchFieldVisible = hasLaunch;
        TabViewFields.ColumnDefinitions[1].Width = columns == 2 ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        TabViewFields.RowDefinitions.Clear();
        var fields = new FrameworkElement[] { TabViewTarget, TabViewMode, TabViewWidth, TabViewAlign,
            TabViewFont, TabViewFontSize, TabViewIconSize, PageLaunchField };
        int index = 0;
        foreach (var field in fields)
        {
            if (field.Visibility == Visibility.Collapsed) continue;
            int row = index / columns;
            if (row == TabViewFields.RowDefinitions.Count)
                TabViewFields.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            Grid.SetRow(field, row);
            Grid.SetColumn(field, index % columns);
            index++;
        }
    }

    private void LoadTabFonts()
    {
        if (tabFontsLoaded) return;
        tabFontsLoaded = true;
        string selected = TabViewFont.SelectedIndex > 0 ? TabViewFont.SelectedItem as string : "";
        readingTabView = true;
        try
        {
            foreach (string name in InstalledFontNames.Value)
                if (!TabViewFont.Items.Contains(name)) TabViewFont.Items.Add(name);
            TabViewFont.SelectedIndex = string.IsNullOrEmpty(selected) ? 0 : TabViewFont.Items.IndexOf(selected);
        }
        finally { readingTabView = false; }
    }

    private static string TabViewText(string key) => LocalizationManager.GetString("TabView" + key);

    private void InitializeTabViews()
    {
        TabViewFont.DropDownOpened += (_, _) => LoadTabFonts();
        PerTabViewSwitch.IsOn = ProfileStore.Options.PerTabSettingsEnabled;
        PerTabViewSwitch.Toggled += (_, _) =>
        {
            if (readingTabView || PerTabViewSwitch.IsOn == ProfileStore.Options.PerTabSettingsEnabled) return;
            try
            {
                if (App.MainWindow.CanSetTabView)
                {
                    ProfileStore.Change(ProfileStore.Options with { PerTabSettingsEnabled = PerTabViewSwitch.IsOn });
                    App.MainWindow.RefreshTabView();
                }
            }
            catch (Exception error)
            {
                System.Diagnostics.Debug.WriteLine(error);
                TabViewSaveError.Visibility = Visibility.Visible;
            }
            readingTabView = true;
            PerTabViewSwitch.IsOn = ProfileStore.Options.PerTabSettingsEnabled;
            readingTabView = false;
            ReadTabView();
        };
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
        PerTabViewCard.Header = SectionText("PerTabOptions");
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(PerTabViewSwitch, SectionText("PerTabOptions"));
        TabViewTarget.Header = TabViewText("Target");
        TabViewMode.Header = TabViewText("Menu");
        TabViewWidth.Header = TabViewText("Width");
        TabViewAlign.Header = TabViewText("Alignment");
        TabViewFont.Header = TabViewText("Font");
        TabViewFontSize.Header = TabViewText("FontSize");
        TabViewIconSize.Header = TabViewText("IconSize");
        FreeHint.Text = TabViewText("FreeHint");
        TabViewSaveError.Text = LocalizationManager.GetString("Editor_SaveError");

        readingTabView = true;
        try
        {
            TabViewMode.ItemsSource = new[] { TabViewText("Grid"), TabViewText("List"), TabViewText("Free") };
            TabViewAlign.ItemsSource = new[] { "Left", "Center", "Right", "Fill" }.Select(TabViewText).ToArray();
            if (TabViewFont.Items.Count == 0)
            {
                TabViewFont.Items.Add(TabViewText("DefaultFont"));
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
        RefreshRecovery();
        var launcher = App.MainWindow;
        bool globalSelected = TabViewTarget.SelectedIndex >= 0 && TabForViewSettings == null;
        var selected = globalSelected ? null : TabForViewSettings ?? launcher.CurrentPage;
        var choices = launcher.Pages.Select(tab => new TabViewChoice(tab, tab.Header?.ToString() ?? ""))
            .Prepend(new TabViewChoice(null, SectionText("GlobalView"))).ToArray();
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
        bool perTab = ProfileStore.Options.PerTabSettingsEnabled;
        var view = MainWindow.EffectiveView(tab);
        bool enabled = App.MainWindow.CanSetTabView;
        BuildPageLaunchOptions(perTab ? tab : null);
        readingTabView = true;
        try
        {
            TabViewTarget.Visibility = perTab ? Visibility.Visible : Visibility.Collapsed;
            LayoutTabViewFields();
            TabViewsHeading.Text = SectionText(perTab ? "TabViews" : "GlobalView");
            TabViewMode.IsEnabled = TabViewAlign.IsEnabled = TabViewFont.IsEnabled =
                TabViewWidth.IsEnabled = TabViewFontSize.IsEnabled = TabViewIconSize.IsEnabled = enabled;
            TabViewMode.SelectedIndex = view.IsFree ? 2 : view.IsList ? 1 : 0;
            FreeHint.Visibility = view.IsFree ? Visibility.Visible : Visibility.Collapsed;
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
        var tab = TabForViewSettings;
        bool perTab = ProfileStore.Options.PerTabSettingsEnabled;
        if (readingTabView || !App.MainWindow.CanSetTabView ||
            TabViewMode.SelectedIndex < 0 || TabViewAlign.SelectedIndex < 0 || TabViewFont.SelectedIndex < 0 ||
            !double.IsFinite(TabViewWidth.Value) || !double.IsFinite(TabViewFontSize.Value) ||
            !double.IsFinite(TabViewIconSize.Value)) return;

        try
        {
            var view = new TabViewOptions
            {
                Mode = TabViewMode.SelectedIndex switch { 2 => "free", 1 => "list", _ => "grid" },
                ListAlignment = tabViewAlignments[TabViewAlign.SelectedIndex],
                ListFontFamily = TabViewFont.SelectedIndex == 0 ? "" : (string)TabViewFont.SelectedItem,
                ListColumnWidth = TabViewWidth.Value,
                ListFontSize = TabViewFontSize.Value,
                ListIconSize = TabViewIconSize.Value
            };
            FreeHint.Visibility = view.IsFree ? Visibility.Visible : Visibility.Collapsed;
            if (perTab && tab != null) App.MainWindow.SetTabView(tab, view);
            else App.MainWindow.SetGlobalView(view);
            BuildPageLaunchOptions(perTab ? tab : null);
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
