using System;
using System.Collections.Generic;
using System.Linq;
using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;

namespace DeckZ.Controls;

// Keep the GridView's real item containers, so editing, search, launch and
// cross-tab transfers have the same item identities in all three views.
public sealed class FreeBoard : Panel
{
    private double pitchX, pitchY;
    private readonly Dictionary<UIElement, Rect> rects = new();

    public FreeBoard()
    {
        Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
    }

    protected override Size MeasureOverride(Size available)
    {
        rects.Clear();
        var owner = App.MainWindow;
        double width = Math.Max(1, owner?.ItemsGridView.ActualWidth - 16 ?? 1);
        double height = Math.Max(1, owner?.ItemsGridView.ActualHeight - 16 ?? 1);
        pitchX = pitchY = 1;
        var entries = new List<(GridViewItem Container, string Id)>();
        foreach (var child in Children)
        {
            child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            if (child is not GridViewItem container || container.Content is not UserControl item) continue;
            pitchX = Math.Max(pitchX, Math.Ceiling(child.DesiredSize.Width) + 6);
            pitchY = Math.Max(pitchY, Math.Ceiling(child.DesiredSize.Height) + 6);
            entries.Add((container, WinXItemIdentity.Ensure(item)));
        }
        if (owner?.BoardLayout is not { } layout || entries.Count == 0) return new Size(width, height);
        int columns = (int)(Math.Max(width, owner.BoardWidth) / pitchX);
        layout.Arrange(entries.Select(entry => entry.Id).ToArray(), columns);
        double right = 0, bottom = 0;
        foreach (var (container, id) in entries)
        {
            var point = layout[id];
            var rect = new Rect(point.X * pitchX, point.Y * pitchY, pitchX - 6, pitchY - 6);
            rects[container] = rect;
            right = Math.Max(right, rect.Right);
            bottom = Math.Max(bottom, rect.Bottom);
        }
        return new Size(Math.Max(width, right + 6), Math.Max(height, bottom + 6));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var child in Children) child.Arrange(rects.GetValueOrDefault(child));
        return finalSize;
    }

    internal FreePoint DropPosition(Point point, Point offset) =>
        new((point.X - offset.X) / pitchX, (point.Y - offset.Y) / pitchY);
}
