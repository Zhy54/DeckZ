using System;
using System.Collections.Generic;
using System.Linq;
using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Tab = Microsoft.UI.Xaml.Controls.TabViewItem;

namespace DeckZ;

public sealed partial class MainWindow
{
    const double MaxTabWidth = 256;
    bool rowsQueued;
    bool rowsDirty = true;
    double renderedAvailable;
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
        LayoutIcon.Data = wrap
            ? MakeLayoutIcon(false)
            : MakeLayoutIcon(true);
        RowViewport.HorizontalScrollMode = wrap ? ScrollMode.Disabled : ScrollMode.Enabled;
        RowViewport.VerticalScrollMode = wrap ? ScrollMode.Enabled : ScrollMode.Disabled;
        RowViewport.ChangeView(0, 0, null, true);
        AddRowTab.IsEnabled = !Editing;
        var add = LocalizationManager.GetString("TabPlus");
        ToolTipService.SetToolTip(AddRowTab, add);
        AutomationProperties.SetName(AddRowTab, add);
        QueueRows();
    }

    private static Geometry MakeLayoutIcon(bool wrap)
    {
        var geometry = new PathGeometry();
        void Line(double x, double y, double x2, double y2)
        {
            var figure = new PathFigure { StartPoint = new Point(x, y) };
            figure.Segments.Add(new LineSegment { Point = new Point(x2, y2) });
            geometry.Figures.Add(figure);
        }
        if (wrap)
        {
            foreach (double y in new[] { 3.0, 8.0, 13.0 })
            {
                Line(1, y, 6, y);
                Line(10, y, 15, y);
            }
        }
        else
        {
            Line(1, 8, 15, 8);
            Line(1, 8, 4, 5);
            Line(1, 8, 4, 11);
            Line(15, 8, 12, 5);
            Line(15, 8, 12, 11);
        }
        return geometry;
    }

    private void ScrollTabsWithWheel(object sender, PointerRoutedEventArgs args)
    {
        if (MultiRow || RowViewport.ScrollableWidth <= 0) return;
        var pointer = args.GetCurrentPoint(RowViewport).Properties;
        if (pointer.IsHorizontalMouseWheel) return;
        RowViewport.ChangeView(Math.Clamp(RowViewport.HorizontalOffset - pointer.MouseWheelDelta,
            0, RowViewport.ScrollableWidth), null, null, true);
        args.Handled = true;
    }

    void QueueRows(bool resizeOnly = false)
    {
        if (!resizeOnly) rowsDirty = true;
        if (rowsQueued || RowViewport == null) return;
        rowsQueued = true;
        DispatcherQueue.TryEnqueue(() =>
        {
            rowsQueued = false;
            if (!quitting) ArrangeRows();
        });
    }

    // MainTabView remains the only owner of tab order, selection and items.
    // Move the active row to the bottom visually, never in the saved list.
    void ArrangeRows()
    {
        double available = Math.Floor(RowViewport.ActualWidth) - 8;
        if (available < 60 || CurrentPage == null) return;
        RowViewport.MaxHeight = Math.Max(88, Math.Floor(Container.ActualHeight * .44));
        if (!rowsDirty && available == renderedAvailable) return;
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
            if (MultiRow && used + entry.Width > available && used > 0)
            {
                rowCount++;
                used = 0;
            }
            used += Math.Min(entry.Width, available);
        }
        rowsDirty = false;
        renderedAvailable = available;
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

        bool scrolls = !MultiRow && used > available;
        double alignedWidth = Math.Clamp(available / columnCount, 60, MaxTabWidth);
        bool restoreKeyboardFocus = FocusManager.GetFocusedElement(Container.XamlRoot) is Button oldButton &&
            oldButton.Tag is Tab && oldButton.FocusState == FocusState.Keyboard;
        var colors = ColorsNow;
        TabRows.Children.Clear();
        foreach (var line in lines.OrderBy(l => l.Any(entry => entry.Page == CurrentPage)))
        {
            var row = new Grid { Height = 34 };
            TabRows.Children.Add(row);
            // Reserve the same columns even when this row has fewer tabs.
            for (int column = 0; column < columnCount; column++)
            {
                row.ColumnDefinitions.Add(new ColumnDefinition
                {
                    Width = new GridLength(scrolls ? measuredTabs[column].Width : alignedWidth)
                });
            }
            for (int column = 0; column < line.Count; column++)
            {
                var page = line[column].Page;
                var cell = TabCell(page, colors);
                Grid.SetColumn(cell, column);
                row.Children.Add(cell);
                if (page == CurrentPage)
                    cell.Loaded += (_, _) =>
                    {
                        if (restoreKeyboardFocus && cell.Children[0] is Button select)
                            select.Focus(FocusState.Keyboard);
                        cell.StartBringIntoView(new BringIntoViewOptions
                        {
                            AnimationDesired = false, VerticalAlignmentRatio = 1
                        });
                    };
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
        select.Tag = page;
        select.Click += (_, _) => MainTabView.SelectedItem = page;
        select.KeyDown += (_, args) =>
        {
            var pages = Pages;
            int index = Array.IndexOf(pages, page);
            int destination = args.Key switch
            {
                VirtualKey.Left => Math.Max(0, index - 1),
                VirtualKey.Right => Math.Min(pages.Length - 1, index + 1),
                VirtualKey.Home => 0,
                VirtualKey.End => pages.Length - 1,
                _ => -1
            };
            if (destination < 0) return;
            MainTabView.SelectedItem = pages[destination];
            args.Handled = true;
        };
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
