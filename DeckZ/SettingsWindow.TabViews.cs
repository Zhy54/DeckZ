using System;
using System.Linq;
using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DeckZ;

public sealed partial class SettingsWindow
{
    private static readonly string[] tabViewAlignments = { "left", "center", "right", "fill" };
    private sealed record TabViewChoice(ManagedPage Tab, string Title);
    private TabViewChoice[] tabViewChoices = Array.Empty<TabViewChoice>();
    private bool readingTabView;
    private bool tabFontsLoaded;
    private int fieldsPerRow, visibleMode = -1, displayedChoice = -1;
    private bool targetFieldVisible, launchFieldVisible;

    private void TabViewFields_SizeChanged(object sender, SizeChangedEventArgs e) => LayoutTabViewFields();

    private void LayoutTabViewFields()
    {
        int columns = TabViewFields.ActualWidth >= 525 ? 2 : 1;
        bool hasTarget = TabViewTarget.Visibility == Visibility.Visible;
        bool hasLaunch = PageLaunchField.Visibility == Visibility.Visible;
        if (fieldsPerRow == columns && targetFieldVisible == hasTarget && launchFieldVisible == hasLaunch &&
            visibleMode == TabViewMode.SelectedIndex) return;
        visibleMode = TabViewMode.SelectedIndex;
        fieldsPerRow = columns;
        targetFieldVisible = hasTarget;
        launchFieldVisible = hasLaunch;
        TabViewFields.ColumnDefinitions[1].Width = columns == 2 ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
        TabViewFields.RowDefinitions.Clear();
        // Keep font and size, and both axes, next to each other at either scope.
        FrameworkElement[] fields = hasTarget
            ? new FrameworkElement[] { TabViewTarget, TabViewMode, TabViewFont, TabViewFontSize,
                IconLines, TileWidthBox, GapXBox, GapYBox, GridAlignComboBox, TabViewWidth,
                TabViewAlign, TabViewIconSize, PageLaunchField }
            : new FrameworkElement[] { TabViewMode, IconLines, TabViewIconSize, TabViewFont, TabViewFontSize,
                GridAlignComboBox, TileWidthBox, GapXBox, GapYBox, TabViewWidth, TabViewAlign };
        int index = 0;
        foreach (var field in fields)
        {
            if (field.Visibility == Visibility.Collapsed) continue;
            int row = index / columns;
            if (row == TabViewFields.RowDefinitions.Count)
                TabViewFields.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            if (field is Control control) control.TabIndex = index;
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
        PerTabViewSwitch.Toggled += (_, _) =>
        {
            if (readingTabView || loading || PerTabViewSwitch.IsOn == draft.Options.PerTabSettingsEnabled) return;
            CollectNumbers();
            if (HasInvalidView)
            {
                readingTabView = true;
                PerTabViewSwitch.IsOn = draft.Options.PerTabSettingsEnabled;
                readingTabView = false;
                Error(T("SettingsInvalid"));
                return;
            }
            EditOptions(draft.Options with { PerTabSettingsEnabled = PerTabViewSwitch.IsOn });
            ReadTabView();
        };
        TabViewTarget.DropDownOpened += (_, _) => RefreshTabViewChoices();
        TabViewTarget.SelectionChanged += (_, _) =>
        {
            if (readingTabView) return;
            if (HasInvalidView)
            {
                readingTabView = true;
                TabViewTarget.SelectedIndex = displayedChoice;
                readingTabView = false;
                Error(T("SettingsInvalid"));
                return;
            }
            ReadTabView();
        };
        TabViewMode.SelectionChanged += (_, _) => StageTabView(true);
        IconLines.SelectionChanged += (_, _) => StageTabView();
        GridAlignComboBox.SelectionChanged += (_, _) => StageTabView();
        TileWidthBox.ValueChanged += (_, _) => StageTabView();
        GapXBox.ValueChanged += (_, _) => StageTabView();
        GapYBox.ValueChanged += (_, _) => StageTabView();
        TabViewAlign.SelectionChanged += (_, _) => StageTabView();
        TabViewFont.SelectionChanged += (_, _) => StageTabView();
        TabViewWidth.ValueChanged += (_, _) => StageTabView();
        TabViewFontSize.ValueChanged += (_, _) => StageTabView();
        TabViewIconSize.ValueChanged += (_, _) => StageTabView();
    }

    private void LocalizeTabViews()
    {
        PerTabViewSwitch.IsOn = draft.Options.PerTabSettingsEnabled;
        ToggleLabels(PerTabViewSwitch);
        PerTabViewCard.Header = SectionText("PerTabOptions");
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(PerTabViewSwitch, SectionText("PerTabOptions"));
        TabViewTarget.Header = TabViewText("Target");
        TabViewMode.Header = TabViewText("Menu");
        TabViewWidth.Header = TabViewText("Width");
        TabViewAlign.Header = TabViewText("Alignment");
        TabViewFont.Header = TabViewText("Font");
        TabViewFontSize.Header = TabViewText("FontSize");
        TabViewIconSize.Header = TabViewText("IconSize");
        IconLines.Header = TabViewText("Lines");
        GridAlignComboBox.Header = LocalizationManager.GetString("SettingsGridAlignmentHeader");
        TileWidthBox.Header = LocalizationManager.GetString("TileWidth");
        GapXBox.Header = TabViewText("GapX");
        GapYBox.Header = TabViewText("GapY");
        MultiLineHint.Text = TabViewText("CaptionHint");
        FreeHint.Text = TabViewText("FreeHint");

        readingTabView = true;
        try
        {
            IconLines.ItemsSource = new[] { TabViewText("OneLine"), TabViewText("TwoLines") };
            GridAlignComboBox.ItemsSource = new[] { "Left", "Center", "FixedColumns" }
                .Select(k => LocalizationManager.GetString("GridAlignment" + k)).ToArray();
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

    private ManagedPage TabForViewSettings
        => TabViewTarget.SelectedIndex is int index && index >= 0 && index < tabViewChoices.Length
            ? tabViewChoices[index].Tab : null;

    private void RefreshTabViewChoices()
    {
        if (HasInvalidView && !loading) return;
        var launcher = ManagementClient.Current;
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
        displayedChoice = TabViewTarget.SelectedIndex;
        bool perTab = draft.Options.PerTabSettingsEnabled;
        var tab = perTab ? TabForViewSettings : null;
        var view = ViewFor(tab);
        var icons = IconsFor(view);
        readingTabView = true;
        try
        {
            BuildPageLaunchOptions(tab);
            TabViewTarget.Visibility = perTab ? Visibility.Visible : Visibility.Collapsed;
            ViewScopeHint.Text = TabViewText(tab == null ? "AllHint" : "PageHint");
            TabViewFields.IsHitTestVisible = CanEdit(tab);
            foreach (var control in TabViewFields.Children.OfType<Control>())
                control.IsEnabled = CanEdit(tab);
            TabViewMode.SelectedIndex = view.IsFree ? 2 : view.IsList ? 1 : 0;
            foreach (var field in new Control[] { TabViewWidth, TabViewAlign, TabViewIconSize })
                field.Visibility = view.IsList ? Visibility.Visible : Visibility.Collapsed;
            foreach (var field in new Control[] { IconLines, TileWidthBox, GapXBox, GapYBox })
                field.Visibility = view.IsList ? Visibility.Collapsed : Visibility.Visible;
            GridAlignComboBox.Visibility = view.IsList || view.IsFree ? Visibility.Collapsed : Visibility.Visible;
            FreeHint.Visibility = view.IsFree ? Visibility.Visible : Visibility.Collapsed;
            MultiLineHint.Visibility = view.IsList ? Visibility.Collapsed : Visibility.Visible;
            IconLines.SelectedIndex = icons.Lines - 1;
            GridAlignComboBox.SelectedIndex = icons.Alignment switch { "Center" => 1, "FixedColumns" => 2, _ => 0 };
            TileWidthBox.Value = icons.Width;
            GapXBox.Value = icons.GapX;
            GapYBox.Value = icons.GapY;
            TabViewAlign.SelectedIndex = Array.IndexOf(tabViewAlignments, view.ListAlignment);
            TabViewWidth.Value = view.ListColumnWidth;
            TabViewIconSize.Value = view.ListIconSize;
            TabViewFontSize.Header = view.IsList ? TabViewText("ListSize") : LocalizationManager.GetString("LabelSize");
            TabViewFontSize.Maximum = view.IsList ? 32 : 24;
            TabViewFontSize.Value = view.IsList ? view.ListFontSize : icons.Size;
            string font = view.IsList ? view.ListFontFamily : icons.Font;
            if (TabViewFont.Items.Count > 0)
            {
                if (font.Length > 0 && !TabViewFont.Items.Contains(font)) TabViewFont.Items.Add(font);
                TabViewFont.SelectedIndex = font.Length == 0 ? 0 : TabViewFont.Items.IndexOf(font);
            }
            LayoutTabViewFields();
        }
        finally { readingTabView = false; }
    }

    private void StageTabView(bool modeOnly = false)
    {
        if (loading || readingTabView || !ManagementClient.Current.CanSetTabView || TabViewMode.SelectedIndex < 0) return;
        var tab = draft.Options.PerTabSettingsEnabled ? TabForViewSettings : null;
        var current = ViewFor(tab);
        if (modeOnly && HasInvalidView)
        {
            readingTabView = true;
            TabViewMode.SelectedIndex = current.IsList ? 1 : current.IsFree ? 2 : 0;
            readingTabView = false;
            Error(T("SettingsInvalid"));
            return;
        }
        var view = current with { Mode = TabViewMode.SelectedIndex switch { 2 => "free", 1 => "list", _ => "grid" } };
        // Switching the mode must never copy the old controls into the new view.
        if (!modeOnly)
        {
            if (view.Mode != current.Mode || TabViewFont.SelectedIndex < 0 || !double.IsFinite(TabViewFontSize.Value)) return;
            string font = TabViewFont.SelectedIndex == 0 ? "" : (string)TabViewFont.SelectedItem;
            if (view.IsList)
            {
                if (TabViewAlign.SelectedIndex < 0 || !double.IsFinite(TabViewWidth.Value) || !double.IsFinite(TabViewIconSize.Value)) return;
                view = view with
                {
                    ListAlignment = tabViewAlignments[TabViewAlign.SelectedIndex],
                    ListFontFamily = font, ListFontSize = TabViewFontSize.Value,
                    ListColumnWidth = TabViewWidth.Value, ListIconSize = TabViewIconSize.Value
                };
            }
            else
            {
                if (IconLines.SelectedIndex < 0 || GridAlignComboBox.SelectedIndex < 0 || !double.IsFinite(GapXBox.Value)
                    || !double.IsFinite(GapYBox.Value) || !double.IsFinite(TileWidthBox.Value)) return;
                view = view with
                {
                    Icons = new IconGridOptions
                    {
                        Font = font, Size = TabViewFontSize.Value, Lines = IconLines.SelectedIndex + 1,
                        Width = TileWidthBox.Value, GapX = GapXBox.Value, GapY = GapYBox.Value,
                        Alignment = GridAlignComboBox.SelectedIndex switch { 1 => "Center", 2 => "FixedColumns", _ => "Left" }
                    }
                };
            }
        }

        if (view == current || view != view.Normalize()) return;
        if (tab == null)
        {
            var original = basis.Options.GlobalTabView;
            if (view.Icons == ManagementClient.Current.State.GlobalIcons && original?.Icons == null)
                view = view with { Icons = null };
            EditOptions(draft.Options with { GlobalTabView = view == (original ?? TabViewOptions.Default) ? original : view });
        }
        else
        {
            var original = OriginalPage(tab);
            if (view.Icons == IconsFor(GlobalDraft) && original.View?.Icons == null)
                view = view with { Icons = null };
            if (original.View == null && view == GlobalDraft) view = null;
            ChangePage(tab, PageValue(tab) with { View = view });
        }
        if (modeOnly) ReadTabView();
        else BuildPageLaunchOptions(tab);
    }
}
