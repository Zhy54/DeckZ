using CommunityToolkit.WinUI;
using System;
using System.Runtime.CompilerServices;
using DeckZ.Classes;
using DeckZ.Controls.GridViewItems;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DeckZ;

public sealed partial class MainWindow
{
    private static readonly ConditionalWeakTable<TabViewItem, TabViewOptions> tabViews = new();
    private ItemsWrapGrid listPanel;
    private Style gridContainerStyle;
    private bool showingList;
    private double listColumnWidth = 280;

    internal static TabViewOptions SavedView(TabViewItem tab)
        => tab != null && tabViews.TryGetValue(tab, out var view) ? view : null;

    internal static TabViewOptions GlobalView => ProfileStore.Options.GlobalTabView?.Normalize() ?? TabViewOptions.Default;

    internal static TabViewOptions EffectiveView(TabViewItem tab) =>
        ProfileStore.Options.PerTabSettingsEnabled ? SavedView(tab) ?? GlobalView : GlobalView;

    private TabViewOptions CurrentView => EffectiveView(CurrentPage);
    private double ListRowPitch => TileAppearance.ListHeight(CurrentView) + 2;
    private static string ViewText(string key) => LocalizationManager.GetString("TabView" + key);

    internal static IconGridOptions IconSettingsFor(TabViewItem tab) =>
        EffectiveView(tab).Icons ?? GlobalView.Icons ?? LegacyIcons;

    internal static IconGridOptions LegacyIcons => new IconGridOptions
    {
        Width = UserSettingsClass.TileWidth, Size = UserSettingsClass.LabelSize,
        Font = UserSettingsClass.LabelFont, Alignment = UserSettingsClass.GridPosition
    }.Normalize();

    internal IconGridOptions CurrentIcons => IconSettingsFor(CurrentPage);

    internal bool CanSetTabView => singleEditor == null && !UserSettingsClass.RestartPending;

    internal void RefreshTabView()
    {
        ResetViewPaging();
        ApplyGridAlignment();
        RefreshGridItems();
    }

    internal void SetGlobalView(TabViewOptions view)
    {
        if (!CanSetTabView) return;
        view = view.Normalize();
        if (view == GlobalView) return;
        ProfileStore.Change(ProfileStore.Options with { GlobalTabView = view });
        RefreshTabView();
    }

    internal void SetTabView(TabViewItem tab, TabViewOptions view)
    {
        if (!CanSetTabView || !MainTabView.TabItems.Contains(tab)) return;
        var previous = SavedView(tab);
        view = view?.Normalize();
        if (view == previous) return;
        tabViews.Remove(tab);
        if (view != null) tabViews.Add(tab, view);
        try
        {
            SaveAllTabs(true);
        }
        catch
        {
            tabViews.Remove(tab);
            if (previous != null) tabViews.Add(tab, previous);
            throw;
        }
        if (tab == CurrentPage) RefreshTabView();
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
            listPanel.ItemHeight = ListRowPitch;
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
