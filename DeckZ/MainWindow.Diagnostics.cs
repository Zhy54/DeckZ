using DeckZ.Classes;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using System;
using Windows.Foundation;

namespace DeckZ;

public sealed partial class MainWindow
{
    private Button windowLock;
    private readonly DispatcherTimer boundsTimer = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private readonly TextBlock gridReadout = new()
    {
        FontSize = 12, Foreground = new SolidColorBrush(Microsoft.UI.Colors.White),
        FontFamily = new FontFamily("Consolas")
    };

    private void AddWindowLock(StackPanel row)
    {
        windowLock = SizeButton();
        windowLock.Click += (_, _) =>
        {
            if (AppWindow.Presenter is not OverlappedPresenter { State: OverlappedPresenterState.Restored })
            {
                ShowPresetHint("Windowed");
                return;
            }
            var options = LocalOptions.Current;
            if (!(options with { SizeLocked = !options.SizeLocked }).Store()) ShowPresetHint("Error");
            ApplyWindowLock();
            preferences?.QueuePageRefresh();
        };
        row.Children.Add(windowLock);
        boundsTimer.Tick += (_, _) => DrawTileBounds();
        Closed += (_, _) => boundsTimer.Stop();
        ApplyWindowLock();
        ShowTileBounds();
    }

    private void ApplyWindowLock()
    {
        bool locked = LocalOptions.Current.SizeLocked;
        if (AppWindow.Presenter is OverlappedPresenter p)
        {
            if (locked && p.State == OverlappedPresenterState.Maximized) p.Restore();
            p.IsMaximizable = !locked;
            p.IsResizable = !locked;
        }
        if (windowLock == null) return;
        windowLock.IsEnabled = AppWindow.Presenter is OverlappedPresenter;
        windowLock.Content = new FontIcon { Glyph = locked ? "\uE72E" : "\uE785", FontSize = 15 };
        DescribeSize(windowLock, PresetText(locked ? "UnlockWindow" : "LockWindow"));
    }

    internal void ShowTileBounds()
    {
        boundsTimer.Stop();
        if (gridReadout.Parent is Border previous) previous.Child = null;
        BoundsCanvas.Children.Clear();
        if (!LocalOptions.Current.Developer || !LocalOptions.Current.Bounds) return;
        BoundsCanvas.Children.Add(new Border
        {
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(224, 17, 25, 35)),
            CornerRadius = new CornerRadius(4), Padding = new Thickness(6, 3, 6, 3), Child = gridReadout
        });
        Canvas.SetLeft(BoundsCanvas.Children[0], 6);
        boundsTimer.Start();
        DrawTileBounds();
    }

    private void DrawTileBounds()
    {
        if (!AppWindow.IsVisible || BoundsCanvas.ActualHeight <= 0) return;
        int count = 1;
        double w = BoundsCanvas.ActualWidth, h = BoundsCanvas.ActualHeight;
        BoundsCanvas.Clip = new RectangleGeometry { Rect = new Rect(0, 0, w, h) };
        double first = double.MaxValue, last = 0, tile = 0;
        if (ItemsGridView.ItemsPanelRoot is Panel panel)
        {
            foreach (var child in panel.Children)
            {
                if (child is not GridViewItem { Content: FrameworkElement item } ||
                    item.XamlRoot == null || item.ActualWidth <= 0 || item.Visibility != Visibility.Visible) continue;
                var pos = item.TransformToVisual(BoundsCanvas).TransformPoint(new Point());
                if (pos.Y + item.ActualHeight < 0 || pos.Y >= h - ToolbarClearance) continue;
                if (count == BoundsCanvas.Children.Count)
                    BoundsCanvas.Children.Add(new Border
                    {
                        BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 0, 155, 184)),
                        Background = new SolidColorBrush(Windows.UI.Color.FromArgb(22, 0, 170, 200)),
                        BorderThickness = new Thickness(1)
                    });
                var box = (Border)BoundsCanvas.Children[count++];
                Canvas.SetLeft(box, pos.X);
                Canvas.SetTop(box, pos.Y);
                box.Width = item.ActualWidth;
                box.Height = Math.Min(item.ActualHeight, h - ToolbarClearance - pos.Y);
                first = Math.Min(first, pos.X);
                last = Math.Max(last, pos.X + item.ActualWidth);
                tile = item.ActualWidth;
            }
        }
        while (BoundsCanvas.Children.Count > count) BoundsCanvas.Children.RemoveAt(count);
        Canvas.SetTop(BoundsCanvas.Children[0], Math.Max(0, h - ToolbarClearance - 24));
        string grid = _fixedColumnsPanel == null ? CurrentIcons.Alignment :
            $"{_fixedColumnsPanel.MaximumRowsOrColumns} × {_fixedColumnsPanel.ItemWidth:0.#}";
        gridReadout.Text = $"DIP  W {w:0.#}  |  {grid}" +
            (count == 1 ? "" : $"  |  L {first:0.#}  R {w-last:0.#}  |  tile {tile:0.#}");
    }
}
