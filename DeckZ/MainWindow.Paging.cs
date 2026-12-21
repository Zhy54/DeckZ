using System;
using System.Linq;
using System.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Windows.System;
using Windows.UI.Core;

namespace DeckZ;

public sealed partial class MainWindow
{
    ScrollViewer itemScroll;
    TabViewItem pagingTab;
    int pageIndex, pageCount = 1;
    double pageStep;
    long lastSwipe;
    int wheelTravel;
    readonly Border pageTail = new() { Height = 0 };
    bool pagingDrag;

    private void ResetViewPaging()
    {
        pageIndex = wheelTravel = 0;
        lastSwipe = 0;
        itemScroll = null;
        if (pageCount > 1) HighlightPage();
    }

    void InitializePaging()
    {
        ItemsGridView.Footer = pageTail;
        ItemsGridView.VerticalAlignment = VerticalAlignment.Top;
        ItemsGridView.LayoutUpdated += (_, _) => UpdatePaging();
        ItemsGridView.DragItemsStarting += (_, e) => pagingDrag = !e.Cancel;
        ItemsGridView.DragItemsCompleted += (_, _) => pagingDrag = false;
        GridViewBackground.AddHandler(UIElement.PointerWheelChangedEvent,
            new PointerEventHandler(PageWheel), true);
    }

    static T PagingAncestor<T>(DependencyObject node) where T : DependencyObject
    {
        for (; node != null; node = VisualTreeHelper.GetParent(node))
            if (node is T result) return result;
        return null;
    }

    // Navigate the existing item collection. Never remove off-screen items:
    // saving, reordering and group creation all rely on its complete order.
    void UpdatePaging()
    {
        if (quitting || ItemsGridView.ItemsPanelRoot is not Panel panel) return;
        if (itemScroll == null || itemScroll.Content == null || itemScroll.XamlRoot == null)
        {
            itemScroll = PagingAncestor<ScrollViewer>(panel);
            if (itemScroll == null) return;
        }
        var margin = ItemsGridView.Margin;
        double height = Math.Floor(GridViewBackground.ActualHeight - margin.Top - margin.Bottom);
        if (height < 1) return;
        var sample = panel.Children.OfType<GridViewItem>().FirstOrDefault();
        double row = CurrentView.IsList && panel is ItemsWrapGrid list && double.IsFinite(list.ItemHeight)
            ? list.ItemHeight
            : sample == null ? 0 : sample.ActualHeight + sample.Margin.Top + sample.Margin.Bottom;
        if (row <= 0 && ItemsGridView.Items.Count > 0) return;
        pageStep = row > 0 ? row * Math.Max(1, Math.Floor((height + .1) / row)) : height;
        double viewport = Math.Min(height, pageStep);
        if (Math.Abs(ItemsGridView.Height - viewport) > .1 || double.IsNaN(ItemsGridView.Height))
            ItemsGridView.Height = viewport;

        // Reserve unused cells on the last screen. Without this spacer
        // ChangeView clamps to the bottom and reveals part of the preceding row.
        double content = Math.Max(0, itemScroll.ExtentHeight - pageTail.ActualHeight);
        // The default template adds a small footer inset. Only whole tile
        // rows contribute to the count, even at non-integer display scales.
        int rows = CurrentView.IsList && panel is ItemsWrapGrid listColumns && listColumns.MaximumRowsOrColumns > 0
            ? (ItemsGridView.Items.Count + listColumns.MaximumRowsOrColumns - 1) / listColumns.MaximumRowsOrColumns
            : row > 0 ? (int)Math.Round(content / row) : 0;
        int perScreen = row > 0 ? Math.Max(1, (int)Math.Round(pageStep / row)) : 1;
        int count = ItemsGridView.Items.Count == 0 ? 1 :
            Math.Max(1, (rows + perScreen - 1) / perScreen);
        double tail = count > 1 ? Math.Max(0, count * pageStep - content) : 0;
        if (Math.Abs(pageTail.Height - tail) > .5) pageTail.Height = tail;
        if (pagingTab != CurrentPage)
        {
            pagingTab = CurrentPage;
            if (pageIndex != 0) { pageIndex = 0; HighlightPage(); }
            wheelTravel = 0;
            lastSwipe = 0;
        }
        if (pageCount != count)
        {
            pageCount = count;
            pageIndex = Math.Min(pageIndex, count - 1);
            PageStrip.Visibility = count > 1 ? Visibility.Visible : Visibility.Collapsed;
            PageNumbers.Children.Clear();
            if (count > 1)
            {
                for (int i = 0; i < count; i++)
                {
                    int target = i;
                    var button = new ToggleButton
                    {
                        Content = PageLabel(i + 1), MinWidth = 32, Height = 32,
                        Padding = new Thickness(7, 0, 7, 0), CornerRadius = new CornerRadius(8)
                    };
                    ToolTipService.SetToolTip(button, $"{i + 1} / {count}");
                    button.Click += (_, _) => GoToPage(target, target.CompareTo(pageIndex));
                    PageNumbers.Children.Add(button);
                }
            }
            HighlightPage();
        }
        double offset = PageOffset(pageIndex);
        if (!pagingDrag && Math.Abs(itemScroll.VerticalOffset - offset) > 1)
            itemScroll.ChangeView(null, offset, null, true);
    }

    static string PageLabel(int n)
    {
        if (n > 39) return n.ToString();
        var s = new StringBuilder().Append('X', n / 10);
        return s.Append(new[] { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX" }[n % 10]).ToString();
    }

    double PageOffset(int index) => Math.Min(index * pageStep, itemScroll.ScrollableHeight);

    void HighlightPage()
    {
        for (int i = 0; i < PageNumbers.Children.Count; i++)
        {
            var button = (ToggleButton)PageNumbers.Children[i];
            button.IsChecked = i == pageIndex;
            if (i == pageIndex && button.IsLoaded)
                button.StartBringIntoView(new BringIntoViewOptions { AnimationDesired = false });
        }
    }

    void GoToPage(int index, int direction)
    {
        if (pageCount < 2 || pagingDrag) return;
        pageIndex = (index + pageCount) % pageCount;
        itemScroll.ChangeView(null, PageOffset(pageIndex), null, true);
        HighlightPage();
        if (direction == 0 || !new Windows.UI.ViewManagement.UISettings().AnimationsEnabled) return;
        var transform = new TranslateTransform();
        ItemsGridView.RenderTransform = transform;
        var slide = new DoubleAnimation
        {
            From = direction * Math.Min(96, ItemsGridView.ActualWidth / 4), To = 0,
            Duration = TimeSpan.FromMilliseconds(160), EasingFunction = new QuadraticEase()
        };
        Storyboard.SetTarget(slide, transform);
        Storyboard.SetTargetProperty(slide, "X");
        var story = new Storyboard();
        story.Children.Add(slide);
        story.Begin();
    }

    void PageWheel(object sender, PointerRoutedEventArgs e)
    {
        if (pagingDrag || pageCount < 2) return;
        var point = e.GetCurrentPoint(GridViewBackground);
        if (point.Position.Y >= GridViewBackground.ActualHeight - ToolbarClearance ||
            point.Properties.IsHorizontalMouseWheel ||
            Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control)
                .HasFlag(CoreVirtualKeyStates.Down)) return;
        e.Handled = true;
        PageWheelDelta(-point.Properties.MouseWheelDelta, Environment.TickCount64);
    }

    void PageWheelDelta(int delta, long now)
    {
        if (delta == 0) return;
        bool fresh = now - lastSwipe > 180;
        lastSwipe = now;
        if (fresh) wheelTravel = 0;
        if (wheelTravel == int.MaxValue && Math.Abs(delta) < 120) return;
        if (wheelTravel == int.MaxValue || Math.Sign(delta) != Math.Sign(wheelTravel)) wheelTravel = 0;
        wheelTravel += delta;
        if (Math.Abs(wheelTravel) < 40) return;
        int direction = Math.Sign(wheelTravel);
        wheelTravel = int.MaxValue;
        GoToPage(pageIndex + direction, direction);
    }
}
