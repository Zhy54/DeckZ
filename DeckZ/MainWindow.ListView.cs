using CommunityToolkit.WinUI;
using System;
using System.Linq;
using System.Runtime.CompilerServices;
using DeckZ.Classes;
using DeckZ.Controls.GridViewItems;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DeckZ;

public sealed partial class MainWindow
{
    private static readonly ConditionalWeakTable<TabViewItem, TabViewOptions> tabViews = new();
    private static readonly string[] listAlignments = { "left", "center", "right", "fill" };
    private ItemsWrapGrid listPanel;
    private Style gridContainerStyle;
    private bool showingList;
    private double listColumnWidth = 280;

    internal static TabViewOptions SavedView(TabViewItem tab)
        => tab != null && tabViews.TryGetValue(tab, out var view) ? view : null;

    private TabViewOptions CurrentView => SavedView(CurrentPage) ?? TabViewOptions.Default;
    private static string ViewText(string key) => LocalizationManager.GetString("TabView" + key);

    private MenuFlyoutSubItem CreateViewMenu(TabViewItem tab, out Action refresh)
    {
        var view = new MenuFlyoutSubItem { Text = ViewText("Menu") };
        var grid = new ToggleMenuFlyoutItem { Text = ViewText("Grid") };
        var list = new ToggleMenuFlyoutItem { Text = ViewText("List") };
        var options = new MenuFlyoutItem { Text = ViewText("Options") };
        grid.Click += (_, _) => SetTabView(tab, (SavedView(tab) ?? TabViewOptions.Default) with { Mode = "grid" });
        list.Click += (_, _) => SetTabView(tab, (SavedView(tab) ?? TabViewOptions.Default) with { Mode = "list" });
        options.Click += async (_, _) => await EditListOptions(tab);
        view.Items.Add(grid);
        view.Items.Add(list);
        view.Items.Add(new MenuFlyoutSeparator());
        view.Items.Add(options);

        void Refresh()
        {
            bool isList = SavedView(tab)?.IsList == true;
            grid.IsChecked = !isList;
            list.IsChecked = isList;
            view.IsEnabled = !Editing;
        }

        refresh = Refresh;
        return view;
    }

    private void SetTabView(TabViewItem tab, TabViewOptions view)
    {
        if (Editing || !MainTabView.TabItems.Contains(tab)) return;
        view = view.Normalize();
        if (view == (SavedView(tab) ?? TabViewOptions.Default)) return;
        tabViews.Remove(tab);
        if (view != TabViewOptions.Default) tabViews.Add(tab, view);
        if (tab == CurrentPage)
        {
            ResetViewPaging();
            ApplyGridAlignment();
            RefreshGridItems();
        }
        SaveAllTabs();
    }

    private async System.Threading.Tasks.Task EditListOptions(TabViewItem tab)
    {
        var current = SavedView(tab) ?? TabViewOptions.Default;
        var width = ListNumber(ViewText("Width"), current.ListColumnWidth, 140, 1200);
        var size = ListNumber(ViewText("FontSize"), current.ListFontSize, 10, 32);
        var icon = ListNumber(ViewText("IconSize"), current.ListIconSize, 12, 48);
        var align = new ComboBox { Header = ViewText("Alignment"), HorizontalAlignment = HorizontalAlignment.Stretch };
        foreach (var key in new[] { "Left", "Center", "Right", "Fill" })
            align.Items.Add(ViewText(key));
        align.SelectedIndex = Array.IndexOf(listAlignments, current.ListAlignment);

        var font = new ComboBox { Header = ViewText("Font"), HorizontalAlignment = HorizontalAlignment.Stretch };
        font.Items.Add(ViewText("DefaultFont"));
        foreach (string name in SettingsWindow.InstalledFontNames.Value) font.Items.Add(name);
        if (current.ListFontFamily.Length != 0 && !font.Items.Contains(current.ListFontFamily))
            font.Items.Add(current.ListFontFamily);
        font.SelectedIndex = current.ListFontFamily.Length == 0 ? 0 : font.Items.IndexOf(current.ListFontFamily);

        var fields = new StackPanel { Spacing = 8 };
        foreach (var field in new Control[] { width, align, font, size, icon }) fields.Children.Add(field);
        var dialog = new ContentDialog
        {
            XamlRoot = Content.XamlRoot,
            Title = ViewText("Options"),
            PrimaryButtonText = ViewText("Apply"),
            CloseButtonText = ViewText("Cancel"),
            DefaultButton = ContentDialogButton.Primary,
            Content = new ScrollViewer { Content = fields }
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;

        SetTabView(tab, current with
        {
            ListColumnWidth = double.IsFinite(width.Value) ? width.Value : current.ListColumnWidth,
            ListAlignment = listAlignments[Math.Max(0, align.SelectedIndex)],
            ListFontFamily = font.SelectedIndex > 0 ? (string)font.SelectedItem : "",
            ListFontSize = double.IsFinite(size.Value) ? size.Value : current.ListFontSize,
            ListIconSize = double.IsFinite(icon.Value) ? icon.Value : current.ListIconSize
        });
    }

    private static NumberBox ListNumber(string title, double value, double minimum, double maximum) => new()
    {
        Header = title,
        Value = value,
        Minimum = minimum,
        Maximum = maximum,
        SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Inline,
        HorizontalAlignment = HorizontalAlignment.Stretch
    };

    private void ApplyListLayout()
    {
        const double side = 20;
        var view = CurrentView;
        double scale = GridViewBackground.XamlRoot?.RasterizationScale ?? 1;
        double gap = Math.Round(ListColumns.Gap * scale) / scale;
        // The list uses the same paged, scrollbar-hidden viewport as the grid.
        double available = GridViewBackground.ActualWidth - 2 * side;
        if (!showingList)
        {
            showingList = true;
            gridContainerStyle = ItemsGridView.ItemContainerStyle;
            _fixedColumnsPanel = null;
            previousColumns = 0;
            SetTileLimit(double.PositiveInfinity);
            ItemsGridView.ItemContainerStyle = (Style)GridViewBackground.Resources["ListContainerStyle"];
            ItemsGridView.HorizontalAlignment = HorizontalAlignment.Stretch;
            ItemsGridView.Width = double.NaN;
            ItemsGridView.Padding = new Thickness(0);
            ScrollViewerExtensions.SetVerticalScrollBarMargin(ItemsGridView, new Thickness(0));
            itemScroll = null;
            ItemsGridView.ItemsPanel = (ItemsPanelTemplate)GridViewBackground.Resources["ListColumnsPanel"];
        }
        if (available < 1) return;

        var columns = ListColumns.Measure(available, view.ListColumnWidth, view.ListAlignment, scale);
        var margin = new Thickness(side + columns.Offset, 10, side - gap, ToolbarClearance);
        if (ItemsGridView.Margin != margin) ItemsGridView.Margin = margin;
        if (listPanel != null)
        {
            listPanel.ItemWidth = columns.Width + gap;
            listPanel.ItemHeight = TileAppearance.ListHeight(view) + 2;
            listPanel.MaximumRowsOrColumns = columns.Count;
        }
        if (listColumnWidth != columns.Width)
        {
            listColumnWidth = columns.Width;
            RefreshGridItems();
        }
    }

    private void ListColumnsPanel_Loaded(object sender, RoutedEventArgs e)
    {
        if (!showingList) return;
        listPanel = (ItemsWrapGrid)sender;
        ApplyListLayout();
    }

    private void LeaveListLayout()
    {
        if (!showingList) return;
        showingList = false;
        listPanel = null;
        ItemsGridView.ItemContainerStyle = gridContainerStyle;
        itemScroll = null;
        ItemsGridView.ClearValue(ItemsControl.ItemsPanelProperty);
        ItemsGridView.ClearValue(Control.PaddingProperty);
    }
}
