using System;
using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;

namespace DeckZ;

// Keep every command fully visible when the available width changes.
internal sealed class FlowLine : Panel
{
    protected override Size MeasureOverride(Size size) => LayoutLine(size.Width, true);
    protected override Size ArrangeOverride(Size size)
    {
        LayoutLine(size.Width, false);
        return size;
    }
    Size LayoutLine(double limit, bool measure)
    {
        double x=0, y=0, height=0, max=0;
        foreach (var item in Children)
        {
            if (item.Visibility == Visibility.Collapsed) continue;
            if (measure) item.Measure(new Size(limit, double.PositiveInfinity));
            var size=item.DesiredSize;
            if (x>0 && x+size.Width>limit)
            {
                y+=height+8;
                x=height=0;
            }
            if (!measure) item.Arrange(new Rect(x,y,size.Width,size.Height));
            height=Math.Max(height,size.Height);
            max=Math.Max(max,x+size.Width);
            x+=size.Width+8;
        }
        return new Size(max,y+height);
    }
}

public sealed partial class SettingsWindow
{
    ControlTemplate SettingsCheck => (ControlTemplate)Container.Resources["SettingsCheck"];

    static readonly string[] sectionKeys={"General","TabViews","TabBar","Layout","Editing","WinX","Cache","Backup","About"};
    static readonly string[] sectionGlyphs={"\uE713","\uE8A9","\uE8FD","\uE771","\uE70F","\uE756","\uE7B8","\uE896","\uE946"};
    readonly NavigationViewItem[] links = new NavigationViewItem[sectionKeys.Length];
    readonly ScrollViewer[] pages = new ScrollViewer[sectionKeys.Length];
    Action saveSchedule, refreshHistory;
    int active = -1;
    bool navigating;
    static string SectionText(string key) => T("Section"+key);

    void InitializeSections()
    {
        for (int i = 0; i < sectionKeys.Length; i++)
        {
            var item = new NavigationViewItem { Height=44, Icon=new FontIcon { Glyph=sectionGlyphs[i] }, Tag=i };
            links[i] = item;
            Navigation.MenuItems.Add(item);
        }
        Navigation.SelectionChanged += (_, e) =>
        {
            if (!navigating && e.SelectedItem is NavigationViewItem selected) Navigate((int)selected.Tag);
        };
        Navigation.RegisterPropertyChangedCallback(NavigationView.IsPaneOpenProperty, (_, _) => ShowBrand(Navigation.IsPaneOpen));
        Navigation.DisplayModeChanged += (_, _) => ShowBrand(Navigation.IsPaneOpen);
        CanvasArea.SizeChanged += (_, _) => ResizeContent();
        Activated += (_, e) =>
        {
            if (e.WindowActivationState != WindowActivationState.Deactivated && active >= 0)
                RefreshActivePage();
        };
    }

    void ShowBrand(bool expanded)
    {
        // In Minimal mode the hamburger overlays the content instead of occupying a rail.
        CompactBrand.Margin = Navigation.DisplayMode == NavigationViewDisplayMode.Minimal
            ? new Thickness(56,14,16,8) : new Thickness(16,8,16,0);
        Brand.Visibility = ShowIf(expanded);
        CompactBrand.Visibility = ShowIf(!expanded);
    }

    int pageInset;
    bool? compactFooter;
    void ResizeContent()
    {
        double width = CanvasArea.ActualWidth;
        int inset = width < 570 ? 14 : width < 740 ? 22 : 32;
        if (inset != pageInset)
        {
            pageInset = inset;
            foreach (var page in pages)
                if (page != null) ((FrameworkElement)page.Content).Margin = new Thickness(inset,16,inset,32);
        }
        bool compact = width < 600;
        if (compactFooter == compact) return;
        compactFooter = compact;
        BottomRow.ColumnDefinitions[0].Width = compact ? new GridLength(0) : new GridLength(1.6, GridUnitType.Star);
        Grid.SetColumn(Status, compact ? 1 : 0);
        Grid.SetColumnSpan(Status, compact ? 2 : 1);
        Grid.SetRow(Apply, compact ? 1 : 0);
        Grid.SetRow(Reload, compact ? 1 : 0);
        UpdateStatus();
    }

    void Navigate(int index)
    {
        if (!ready) return;
        if (closed || navigating || index < 0 || index >= pages.Length) return;
        if (active == index || (active >= 0 && HasDialog())) return;
        navigating = true;
        try
        {
            if (active >= 0)
            {
                CollectNumbers();
                pages[active].Visibility = Visibility.Collapsed;
            }
            bool fresh = pages[index] == null;
            if (fresh)
            {
                loading = true;
                try
                {
                    pages[index] = CreatePage(index);
                    ((FrameworkElement)pages[index].Content).Margin = new Thickness(pageInset,16,pageInset,32);
                    WirePage(index);
                    Populate(index);
                }
                finally { loading = false; }
            }
            active = index;
            Navigation.SelectedItem = links[index];
            pages[index].Visibility = Visibility.Visible;
            if (!fresh) RefreshActivePage();
        }
        finally { navigating = false; }
    }

    void RefreshActivePage()
    {
        if (closed || loading || disconnected) return;
        switch (active)
        {
            case 1: RefreshTabViewChoices(); break;
            case 2: RefreshRecovery(); break;
            case 5: RefreshWinXSection(); break;
            case 7: refreshHistory?.Invoke(); break;
        }
    }

    internal void QueuePageRefresh() => DispatcherQueue.TryEnqueue(() =>
    {
        if (closed || disconnected || loading) return;
        SyncExternal();
        RefreshActivePage();
    });

    internal void ShowPageViewSettings(ManagedPage page = null)
    {
        if (!ready) { requested = 1; requestedTab = page; return; }
        Navigate(1);
        if (active != 1 || HasInvalidView) return;
        RefreshTabViewChoices();
        int index = Array.FindIndex(tabViewChoices, c => c.Tab == (page ?? ManagementClient.Current.CurrentPage));
        if (index >= 0) TabViewTarget.SelectedIndex = index;
        pages[1].ChangeView(null, 0, null, true);
    }

    internal void ShowRecovery()
    {
        if (!ready) { requested = 2; return; }
        Navigate(2);
        if (active == 2) pages[2].ChangeView(null, 0, null, true);
    }
}
