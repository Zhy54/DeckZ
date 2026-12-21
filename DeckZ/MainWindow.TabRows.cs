using System;
using System.Collections.Generic;
using System.Linq;
using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Tab = Microsoft.UI.Xaml.Controls.TabViewItem;

namespace DeckZ;

public sealed partial class MainWindow
{
    const double MaxTabWidth = 256;
    bool rowsQueued;
    bool rowsDirty = true;
    int renderedRowCount;
    readonly List<(Tab Page, double Width)> measuredTabs = new();
    bool MultiRow => ProfileStore.Options.MultiRow;

    internal void SetTabLayout(bool wrap)
    {
        if (MultiRow == wrap) return;
        try
        {
            ProfileStore.Change(ProfileStore.Options with { MultiRow = wrap });
        }
        catch (Exception error)
        {
            Notice(LocalizationManager.GetString("TabLayout"), error.Message);
        }
        preferences?.SyncLayout();
        UpdateTabLayout();
    }

    void UpdateTabLayout()
    {
        bool wrap = MultiRow;
        string tip = LocalizationManager.GetString(wrap ? "TabSingle" : "TabRows");
        ToolTipService.SetToolTip(LayoutButton, tip);
        AutomationProperties.SetName(LayoutButton, tip);
        LayoutIcon.Glyph = wrap ? "\uE921" : "\uE8FD";
        MainTabView.Visibility = wrap ? Visibility.Collapsed : Visibility.Visible;
        RowViewport.Visibility = wrap ? Visibility.Visible : Visibility.Collapsed;
        AddRowTab.Visibility = wrap && !Editing ? Visibility.Visible : Visibility.Collapsed;
        var add = LocalizationManager.GetString("TabPlus");
        ToolTipService.SetToolTip(AddRowTab, add);
        AutomationProperties.SetName(AddRowTab, add);
        if (!wrap)
        {
            TabRows.Children.Clear();
            measuredTabs.Clear();
            renderedRowCount = 0;
        }
        QueueRows();
    }

    void QueueRows(bool resizeOnly = false)
    {
        if (!resizeOnly) rowsDirty = true;
        if (!MultiRow || rowsQueued || RowViewport == null) return;
        rowsQueued = true;
        DispatcherQueue.TryEnqueue(() =>
        {
            rowsQueued = false;
            if (MultiRow && !quitting) ArrangeRows();
        });
    }

    // MainTabView remains the only owner of tab order, selection and items.
    // Move the active row to the bottom visually, never in the saved list.
    void ArrangeRows()
    {
        double available = Math.Floor(RowViewport.ActualWidth) - 12;
        if (available < 60 || CurrentPage == null) return;
        RowViewport.MaxHeight = Math.Max(88, Math.Floor(Container.ActualHeight * .44));
        if (rowsDirty)
        {
            measuredTabs.Clear();
            var measure = new TextBlock { FontSize = 14 };
            foreach (var page in Pages)
            {
                measure.Text = page.Header?.ToString() ?? "";
                measure.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                measuredTabs.Add((page, Math.Clamp(Math.Ceiling(measure.DesiredSize.Width)
                    + 50 + (_tabColors.ContainsKey(page) ? 16 : 0), 76, MaxTabWidth)));
            }
        }
        if (measuredTabs.Count == 0) return;

        // Natural widths decide only how many rows we need. For a given
        // row count, the same tabs stay together throughout a resize.
        int rowCount = 1;
        double used = 0;
        foreach (var entry in measuredTabs)
        {
            double width = Math.Min(entry.Width, available);
            if (used + width > available)
            {
                rowCount++;
                used = 0;
            }
            used += width;
        }
        if (!rowsDirty && rowCount == renderedRowCount) return;
        rowsDirty = false;
        renderedRowCount = rowCount;
        int perRow = measuredTabs.Count / rowCount;
        int remainder = measuredTabs.Count % rowCount;
        int columnCount = perRow + (remainder > 0 ? 1 : 0);
        var lines = new List<List<(Tab Page, double Width)>>(rowCount);
        for (int i = 0, offset = 0; i < rowCount; i++)
        {
            int length = perRow + (i < remainder ? 1 : 0);
            lines.Add(measuredTabs.GetRange(offset, length));
            offset += length;
        }

        var colors = ColorsNow;
        TabRows.Children.Clear();
        foreach (var line in lines.OrderBy(l => l.Any(entry => entry.Page == CurrentPage)))
        {
            var row = new Grid();
            TabRows.Children.Add(row);
            // Reserve the same columns even when this row has fewer tabs.
            for (int column = 0; column < columnCount; column++)
            {
                row.ColumnDefinitions.Add(new ColumnDefinition
                {
                    MinWidth = 60, MaxWidth = MaxTabWidth,
                    Width = new GridLength(1, GridUnitType.Star)
                });
            }
            for (int column = 0; column < line.Count; column++)
            {
                var page = line[column].Page;
                var cell = TabCell(page, colors);
                Grid.SetColumn(cell, column);
                row.Children.Add(cell);
                if (page == CurrentPage)
                    cell.Loaded += (_, _) => cell.StartBringIntoView(
                        new BringIntoViewOptions { AnimationDesired = false, VerticalAlignmentRatio = 1 });
            }
        }
    }

    Grid TabCell(Tab page, string[] colors)
    {
        bool selected = page == CurrentPage;
        bool colored = _tabColors.TryGetValue(page, out var color);
        string name = page.Header?.ToString() ?? "";
        var ink = Palette.Brush(colors[selected ? 7 : 5]);
        var cell = new Grid
        {
            Tag = page, Margin = new Thickness(1), CornerRadius = new CornerRadius(4),
            Background = Palette.Brush(colors[selected ? 6 : 4]),
            BorderThickness = new Thickness(0, 0, 0, 3),
            BorderBrush = selected ? ThemeColors.Accent && colored ? new SolidColorBrush(color) :
                Palette.Brush(colors[8]) : new SolidColorBrush(Microsoft.UI.Colors.Transparent),
            ContextFlyout = CreateTabMenu(page)
        };
        cell.ColumnDefinitions.Add(new ColumnDefinition());
        cell.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var label = new Grid { ColumnSpacing = 5 };
        label.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        label.ColumnDefinitions.Add(new ColumnDefinition());
        if (colored)
            label.Children.Add(new Microsoft.UI.Xaml.Shapes.Ellipse
                { Width = 10, Height = 10, Fill = new SolidColorBrush(color) });
        var title = new TextBlock
        {
            Text = name, Foreground = ink, FontSize = 14, TextTrimming = TextTrimming.CharacterEllipsis,
            FontWeight = selected ? Microsoft.UI.Text.FontWeights.SemiBold : Microsoft.UI.Text.FontWeights.Normal
        };
        Grid.SetColumn(title, 1);
        label.Children.Add(title);
        Button ButtonFor(object content, string help)
        {
            var button = new Button { Content = content, Foreground = ink, Padding = new Thickness(4, 3, 4, 3),
                MinWidth = 0, MinHeight = 29, HorizontalAlignment = HorizontalAlignment.Stretch,
                Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent), BorderThickness = new Thickness(0) };
            AutomationProperties.SetName(button, help);
            ToolTipService.SetToolTip(button, help);
            return button;
        }
        var select = ButtonFor(label, name);
        select.Click += (_, _) => MainTabView.SelectedItem = page;
        cell.Children.Add(select);
        if (Locked(page))
        {
            var indicator = new FontIcon { Glyph = "\uE72E", FontSize = 12, Width = 24, Foreground = ink };
            Grid.SetColumn(indicator, 1);
            cell.Children.Add(indicator);
        }
        else if (!Editing)
        {
            var close = ButtonFor(new FontIcon { Glyph = "\uE711", FontSize = 10 },
                LocalizationManager.GetString(IsWinXPage(page) ? "WinXHide" : "TabDelete") + " · " + name);
            close.Width = 24;
            close.Click += (_, _) => DeleteTab_Click(page);
            Grid.SetColumn(close, 1);
            cell.Children.Add(close);
        }
        WireDropTarget(cell, page);
        WireTabReordering(select, cell, page);
        return cell;
    }
}

public sealed partial class SettingsWindow
{
    internal void SyncLayout() => MultiRowTabs.IsOn = ProfileStore.Options.MultiRow;
}
