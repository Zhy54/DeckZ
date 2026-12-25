using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using DeckZ.Classes;
using DeckZ.Controls;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.ApplicationModel.DataTransfer;
using Windows.Foundation;

namespace DeckZ;

public sealed partial class MainWindow
{
    private static readonly ConditionalWeakTable<TabViewItem, FreeLayout> boards = new();
    private bool showingBoard;
    private Style beforeBoard;
    private UserControl draggedFreeItem;
    private Point grabOffset;

    internal FreeLayout BoardLayout => CurrentPage != null && CurrentView.IsFree
        ? boards.GetValue(CurrentPage, _ => new()) : null;
    internal double BoardWidth => Math.Max(1, GridViewBackground.ActualWidth - 56);
    private static string[] BoardIds(IEnumerable<UserControl> items) => items.Select(WinXItemIdentity.Ensure).ToArray();
    internal static Dictionary<string, FreePoint> SaveBoard(TabViewItem tab) =>
        boards.TryGetValue(tab, out var board) ? board.Snapshot(BoardIds(Members(tab))) : null;

    private void EnableBoard()
    {
        if (showingBoard) { ItemsGridView.ItemsPanelRoot?.InvalidateMeasure(); return; }
        showingBoard = true;
        _fixedColumnsPanel = null;
        previousColumns = 0;
        SetTileLimit(double.PositiveInfinity);
        ResetViewPaging();
        pageCount = 1;
        pageTail.Height = 0;
        PageNumbers.Children.Clear();
        PageStrip.Visibility = Visibility.Collapsed;
        beforeBoard = ItemsGridView.ItemContainerStyle;
        ItemsGridView.ItemContainerStyle = (Style)GridViewBackground.Resources["ListContainerStyle"];
        ItemsGridView.Margin = new Thickness(20, 10, 20, ToolbarClearance);
        ItemsGridView.VerticalAlignment = VerticalAlignment.Stretch;
        ItemsGridView.HorizontalAlignment = HorizontalAlignment.Stretch;
        ItemsGridView.Height = ItemsGridView.Width = double.NaN;
        ItemsGridView.Padding = new Thickness(0);
        ScrollViewer.SetHorizontalScrollMode(ItemsGridView, ScrollMode.Enabled);
        ScrollViewer.SetVerticalScrollMode(ItemsGridView, ScrollMode.Enabled);
        ScrollViewer.SetHorizontalScrollBarVisibility(ItemsGridView, ScrollBarVisibility.Auto);
        ScrollViewer.SetVerticalScrollBarVisibility(ItemsGridView, ScrollBarVisibility.Auto);
        ItemsGridView.ItemsPanel = (ItemsPanelTemplate)GridViewBackground.Resources["FreePanel"];
        ApplyTabLock();
    }

    private void LeaveBoard()
    {
        if (!showingBoard) return;
        showingBoard = false;
        draggedFreeItem = null;
        ItemsGridView.VerticalAlignment = VerticalAlignment.Top;
        ItemsGridView.ItemContainerStyle = beforeBoard;
        ScrollViewer.SetHorizontalScrollMode(ItemsGridView, ScrollMode.Disabled);
        ScrollViewer.SetVerticalScrollMode(ItemsGridView, ScrollMode.Disabled);
        ScrollViewer.SetHorizontalScrollBarVisibility(ItemsGridView, ScrollBarVisibility.Disabled);
        ScrollViewer.SetVerticalScrollBarVisibility(ItemsGridView, ScrollBarVisibility.Hidden);
        ItemsGridView.ClearValue(ItemsControl.ItemsPanelProperty);
        ItemsGridView.ClearValue(Control.PaddingProperty);
        ResetViewPaging();
        ApplyTabLock();
    }

    private void InitializeBoard()
    {
        GridViewBackground.AllowDrop = true;
        GridViewBackground.AddHandler(UIElement.DragOverEvent, new DragEventHandler(BoardOver), true);
        GridViewBackground.AddHandler(UIElement.DropEvent, new DragEventHandler(BoardDrop), true);
        ItemsGridView.SizeChanged += (_, _) =>
        {
            if (ItemsGridView.ItemsPanelRoot is FreeBoard panel) panel.InvalidateMeasure();
        };
    }

    private void BindFreeDrag(UserControl item)
    {
        item.DragStarting -= StartBoardDrag;
        item.DropCompleted -= EndBoardDrag;
        item.CanDrag = CurrentView.IsFree && CanMoveItems;
        if (!item.CanDrag) return;
        item.DragStarting += StartBoardDrag;
        item.DropCompleted += EndBoardDrag;
    }

    private void StartBoardDrag(UIElement sender, DragStartingEventArgs args)
    {
        if (!CanMoveItems || !showingBoard || sender is not UserControl item || !ItemsGridView.Items.Contains(item))
        {
            args.Cancel = true;
            return;
        }
        draggedFreeItem = item;
        grabOffset = args.GetPosition(item);
        args.Data.Properties["DraggedControl"] = item;
        args.Data.SetData("DeckZ.Free", WinXItemIdentity.Ensure(item));
        args.Data.RequestedOperation = DataPackageOperation.Move;
    }

    private void EndBoardDrag(UIElement sender, DropCompletedEventArgs args)
    {
        draggedFreeItem = null;
        if (transfer == null) return;
        FinishTransfer();
        SaveAllTabs();
    }

    private bool AcceptBoardDrag(DragEventArgs args) => showingBoard && CanMoveItems && draggedFreeItem != null &&
        ItemsGridView.Items.Contains(draggedFreeItem) && args.DataView.Contains("DeckZ.Free");

    private void BoardOver(object sender, DragEventArgs args)
    {
        if (!AcceptBoardDrag(args)) return;
        args.AcceptedOperation = DataPackageOperation.Move;
        args.Handled = true;
        args.DragUIOverride.IsCaptionVisible = false;
    }

    private void BoardDrop(object sender, DragEventArgs args)
    {
        if (!AcceptBoardDrag(args) || ItemsGridView.ItemsPanelRoot is not FreeBoard panel ||
            BoardLayout is not { } layout) return;
        args.Handled = true;
        args.AcceptedOperation = DataPackageOperation.Move;
        var ids = BoardIds(ItemsGridView.Items.OfType<UserControl>());
        var before = layout.Snapshot(ids);
        var point = panel.DropPosition(args.GetPosition(panel), grabOffset);
        if (!layout.Move(WinXItemIdentity.Ensure(draggedFreeItem), ids, point.X, point.Y)) return;
        SavePlacement(layout, before);
    }

    private void SavePlacement(FreeLayout layout, Dictionary<string, FreePoint> before)
    {
        try { SaveAllTabs(true); }
        catch (Exception error)
        {
            layout.Load(before);
            Notice(ViewText("Free"), error.Message);
        }
        ItemsGridView.ItemsPanelRoot?.InvalidateMeasure();
    }

    private async void RepackBoard()
    {
        var page = CurrentPage;
        if (!CanMoveItems || BoardLayout is not { } layout) return;
        var dialog = new ContentDialog { XamlRoot = Container.XamlRoot, Title = ViewText("Repack"),
            Content = ViewText("RepackPrompt"), PrimaryButtonText = LocalizationManager.GetString("ButtonOK"),
            CloseButtonText = LocalizationManager.GetString("ButtonCancel"), DefaultButton = ContentDialogButton.Close };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary || page != CurrentPage || !CanMoveItems ||
            BoardLayout != layout) return;
        var before = layout.Snapshot(BoardIds(ItemsGridView.Items.OfType<UserControl>()));
        layout.Load(null);
        SavePlacement(layout, before);
        if (ItemsGridView.ItemsPanelRoot is FreeBoard panel)
            PagingAncestor<ScrollViewer>(panel)?.ChangeView(0, 0, null, true);
    }
}
