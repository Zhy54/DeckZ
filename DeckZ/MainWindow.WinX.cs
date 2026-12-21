using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using DeckZ.Classes;
using DeckZ.Controls.GridViewItems;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.ApplicationModel.DataTransfer;
using Tab = Microsoft.UI.Xaml.Controls.TabViewItem;

namespace DeckZ;

public sealed partial class MainWindow
{
    internal const string WinXPageId = "deckz-winx";
    private sealed record PageIdentity(string Id);
    private sealed record RemovedWinXItem(UserControl Item, string Before, string After);
    private static readonly ConditionalWeakTable<Tab, PageIdentity> PageIds = new();
    private readonly List<Tab> pageOrder = new();
    private readonly List<RemovedWinXItem> removedWinX = new();
    private Tab winXPage;
    private bool projectingPages;

    internal static string PageId(Tab page) =>
        PageIds.GetValue(page, _ => new(Guid.NewGuid().ToString("N"))).Id;

    private static void SetPageId(Tab page, string id)
    {
        if (!string.IsNullOrEmpty(id)) PageIds.Add(page, new(id));
    }

    internal static bool IsWinXPage(Tab page) => page != null && PageId(page) == WinXPageId;
    internal bool WinXVisible => winXPage != null && Pages.Contains(winXPage);
    internal bool CanChangeWinX => !Editing && !Locked(winXPage) && LoadingDialog.Visibility != Visibility.Visible;
    internal IReadOnlyList<UserControl> WinXRemoved => removedWinX.Select(x => x.Item).ToArray();
    internal IReadOnlyList<GridViewTile> WinXPresets
    {
        get
        {
            if (winXPage == null) return Array.Empty<GridViewTile>();
            if (winXPage == CurrentPage) SaveCurrentTabItems();
            return WinXTiles().Where(tile => tile.PresetId != null).ToArray();
        }
    }

    private IEnumerable<GridViewTile> WinXTiles() => Members(winXPage).SelectMany(TilesIn);

    private static IEnumerable<GridViewTile> TilesIn(UserControl item) => item switch
    {
        GridViewTile tile => new[] { tile },
        GridViewTileGroup group => group.Items,
        _ => Enumerable.Empty<GridViewTile>()
    };

    private void SynchronizePageOrder()
    {
        var visible = Pages;
        int next = 0;
        for (int i = 0; i < pageOrder.Count; i++)
        {
            if (pageOrder[i] == winXPage && !WinXVisible) continue;
            pageOrder[i] = visible[next++];
        }
        for (; next < visible.Length; next++)
            pageOrder.Add(visible[next]);
    }

    internal List<RemovedItemData> GetRemovedItemData(Tab page, List<UserControl> items) =>
        IsWinXPage(page) && removedWinX.Count != 0
            ? removedWinX.Select(entry => new RemovedItemData
            {
                Index = items.IndexOf(entry.Item), Before = entry.Before, After = entry.After
            }).ToList()
            : null;

    internal void SetWinXVisible(bool visible)
    {
        if (!CanChangeWinX || WinXVisible == visible) return;
        SaveCurrentTabItems();
        SynchronizePageOrder();
        var originalOrder = pageOrder.ToArray();
        var originalPage = CurrentPage;
        var originalWinX = winXPage;
        Tab selected = CurrentPage;

        if (visible && winXPage == null)
        {
            winXPage = new Tab
            {
                Header = "Win+X",
                Tag = WinXCommands.Presets.Select(command => (UserControl)command.CreateTile()).ToList()
            };
            SetPageId(winXPage, WinXPageId);
            tabViews.Add(winXPage, TabViewOptions.Default with { Mode = "list" });
            AttachTabContextMenu(winXPage);
            pageOrder.Add(winXPage);
        }
        if (visible) selected = winXPage;
        else if (selected == winXPage)
        {
            var index = pageOrder.IndexOf(winXPage);
            selected = index + 1 < pageOrder.Count ? pageOrder[index + 1] :
                index > 0 ? pageOrder[index - 1] : null;
        }
        if (selected == null)
        {
            selected = new Tab
            {
                Header = LocalizationManager.GetString("DefaultTabName"),
                Tag = new List<UserControl>()
            };
            AttachTabContextMenu(selected);
            pageOrder.Add(selected);
        }

        ProjectPages(visible, selected);
        try
        {
            SaveAllTabs(true);
            UpdateWinXHotkey();
        }
        catch (Exception error)
        {
            winXPage = originalWinX;
            pageOrder.Clear();
            pageOrder.AddRange(originalOrder);
            ProjectPages(!visible, originalPage);
            Notice("Win+X", error.Message);
        }
    }

    private void ProjectPages(bool showWinX, Tab selected)
    {
        projectingPages = true;
        try
        {
            MainTabView.TabItems.Clear();
            foreach (var page in pageOrder)
                if (page != winXPage || showWinX) MainTabView.TabItems.Add(page);
            MainTabView.SelectedItem = selected;
            _previousTab = selected;
        }
        finally { projectingPages = false; }
        LoadCurrentTabItems();
        Guard();
        PaintTabs();
    }

    private void MoveWinXPages(Tab source, Tab target)
    {
        if (source == target || Editing || Pages.Any(Locked)) return;
        SaveCurrentTabItems();
        SynchronizePageOrder();
        var visible = Pages.ToList();
        int index = visible.IndexOf(target);
        visible.Remove(source);
        visible.Insert(index, source);
        int next = 0;
        for (int i = 0; i < pageOrder.Count; i++)
            if (pageOrder[i] != winXPage || WinXVisible) pageOrder[i] = visible[next++];
        ProjectPages(WinXVisible, CurrentPage);
        SaveAllTabs();
    }

    private void WireTabReordering(Button source, Grid target, Tab page)
    {
        const string format = "DeckZ.TabId";
        source.CanDrag = !Editing && !Pages.Any(Locked);
        source.DragStarting += (_, args) =>
        {
            if (Editing || Pages.Any(Locked)) { args.Cancel = true; return; }
            args.Data.SetData(format, PageId(page));
            args.Data.RequestedOperation = DataPackageOperation.Move;
            args.DragUI.SetContentFromDataPackage();
        };
        target.DragOver += (_, args) =>
        {
            if (!args.DataView.Contains(format) || Editing || Pages.Any(Locked)) return;
            args.AcceptedOperation = DataPackageOperation.Move;
            args.Handled = true;
        };
        target.Drop += async (_, args) =>
        {
            if (!args.DataView.Contains(format)) return;
            args.Handled = true;
            var deferral = args.GetDeferral();
            try
            {
                var id = await args.DataView.GetDataAsync(format) as string;
                var origin = Pages.FirstOrDefault(tab => PageId(tab) == id);
                if (origin != null && Pages.Contains(page)) MoveWinXPages(origin, page);
            }
            finally { deferral.Complete(); }
        };
    }

    private void RecordWinXRemoval(UserControl item, IReadOnlyList<UserControl> members, int index)
    {
        foreach (var tile in TilesIn(item)) tile.AllowUnavailableTarget = true;
        WinXItemIdentity.Ensure(item);
        removedWinX.Add(new(item,
            index > 0 ? WinXItemIdentity.Ensure(members[index - 1]) : null,
            index + 1 < members.Count ? WinXItemIdentity.Ensure(members[index + 1]) : null));
    }

    internal bool TryRemoveWinXItem(UserControl item, GridViewTileGroup group = null)
    {
        if (!IsWinXPage(CurrentPage)) return false;
        if (CanChangeWinX) ChangeWinX(() => RemoveWinXItem(item, group));
        return true;
    }

    private void RemoveWinXItem(UserControl item, GridViewTileGroup group = null)
    {
        var members = Members(winXPage);
        if (group != null)
        {
            int groupIndex = members.IndexOf(group);
            if (groupIndex < 0 || item is not GridViewTile tile) return;
            group.CloseForEdit();
            RecordWinXRemoval(tile, members, groupIndex);
            group.Items.Remove(tile);
            tile.UnassociateGroup();
            group.UpdatePreview();
            return;
        }
        int index = members.IndexOf(item);
        if (index < 0) return;
        RecordWinXRemoval(item, members, index);
        members.RemoveAt(index);
    }

    internal void SetWinXCommand(WinXCommand command, bool visible)
    {
        ChangeWinX(() =>
        {
            var existing = WinXTiles().FirstOrDefault(item => item.PresetId == command.Id);
            if (visible)
            {
                if (existing != null) return;
                var removed = removedWinX.FirstOrDefault(entry =>
                    TilesIn(entry.Item).Any(tile => tile.PresetId == command.Id));
                if (removed?.Item is GridViewTileGroup group)
                {
                    var tile = group.Items.First(item => item.PresetId == command.Id);
                    group.Items.Remove(tile);
                    tile.UnassociateGroup();
                    group.UpdatePreview();
                    removedWinX.Add(new(tile, removed.Before, removed.After));
                    RestoreWinXItemCore(removedWinX[^1]);
                }
                else if (removed != null) RestoreWinXItemCore(removed);
                else Members(winXPage).Add(command.CreateTile());
            }
            else if (existing != null) RemoveWinXItem(existing, existing.GroupParent);
        });
    }

    internal void RestoreWinXItem(UserControl item)
    {
        var removed = removedWinX.FirstOrDefault(entry => entry.Item == item);
        if (removed != null) ChangeWinX(() => RestoreWinXItemCore(removed));
    }

    private void RestoreWinXItemCore(RemovedWinXItem entry)
    {
        var members = Members(winXPage);
        int before = entry.Before == null ? -1 :
            members.FindIndex(item => WinXItemIdentity.Read(item) == entry.Before);
        int after = entry.After == null ? -1 :
            members.FindIndex(item => WinXItemIdentity.Read(item) == entry.After);
        int index = after >= 0 ? after : before >= 0 ? before + 1 : members.Count;
        members.Insert(index, entry.Item);
        removedWinX.Remove(entry);
    }

    internal void ResetWinXItems()
    {
        ChangeWinX(() =>
        {
            var members = Members(winXPage);
            var candidates = WinXTiles().Concat(removedWinX.SelectMany(entry => TilesIn(entry.Item)))
                .Where(tile => tile.PresetId != null).ToLookup(tile => tile.PresetId);
            var ordered = new List<UserControl>();
            foreach (var command in WinXCommands.Presets)
            {
                var tile = candidates[command.Id].FirstOrDefault() ?? command.CreateTile();
                if (tile.GroupParent is GridViewTileGroup group)
                {
                    group.Items.Remove(tile);
                    tile.UnassociateGroup();
                    group.UpdatePreview();
                }
                members.Remove(tile);
                removedWinX.RemoveAll(entry => entry.Item == tile);
                ordered.Add(tile);
            }
            ordered.AddRange(members);
            winXPage.Tag = ordered;
        });
    }

    private void ChangeWinX(Action change)
    {
        if (winXPage == null || !CanChangeWinX) return;
        if (CurrentPage == winXPage) SaveCurrentTabItems();
        var oldMembers = Members(winXPage).ToList();
        var oldRemoved = removedWinX.ToArray();
        var groups = oldMembers.Concat(oldRemoved.Select(entry => entry.Item)).OfType<GridViewTileGroup>().ToDictionary(group => group, group => group.Items.ToArray());
        try
        {
            change();
            if (CurrentPage == winXPage) LoadCurrentTabItems();
            SaveAllTabs(true);
            if (undoMove is { } move && (move.from == winXPage || move.to == winXPage))
                undoMove = null;
        }
        catch (Exception error)
        {
            winXPage.Tag = oldMembers;
            removedWinX.Clear();
            removedWinX.AddRange(oldRemoved);
            foreach (var (group, tiles) in groups)
            {
                group.Items.Clear();
                foreach (var tile in tiles)
                {
                    group.Items.Add(tile);
                    tile.AssociateGroup(group);
                }
                group.UpdatePreview();
            }
            if (CurrentPage == winXPage) LoadCurrentTabItems();
            Notice("Win+X", error.Message);
        }
    }

    private static bool ContainsWinXPreset(UserControl item) =>
        TilesIn(item).Any(tile => tile.PresetId != null);

    private static UserControl CopyWinXItem(UserControl item)
    {
        if (item is GridViewTile tile) return CopyWinXPreset(tile);
        var group = (GridViewTileGroup)item;
        var copy = new GridViewTileGroup { DisplayText = group.DisplayText, Size = group.Size };
        foreach (var member in group.Items)
        {
            var clone = CopyWinXPreset(member);
            clone.AssociateGroup(copy);
            copy.Items.Add(clone);
        }
        return copy;
    }

    internal int WinXRemovalCount => removedWinX.Count;

    internal void NoteBatchWinXTransfer(Tab source, GridViewTile tile, GridViewTileGroup group)
    {
        var members = Members(source);
        RecordWinXRemoval(tile, members, members.IndexOf((UserControl)group ?? tile));
    }

    internal void RollBackWinXTransfers(int count) =>
        removedWinX.RemoveRange(count, removedWinX.Count - count);

    internal static GridViewTile CopyWinXPreset(GridViewTile tile) => new()
    {
        DisplayText = tile.DisplayText,
        Link = tile.Link,
        ExecutingPath = tile.ExecutingPath,
        ExecutingArguments = tile.ExecutingArguments,
        Description = tile.Description,
        CustomImagePath = tile.CustomImagePath,
        ImageSource = tile.ImageSource,
        SystemAction = tile.SystemAction,
        HideAfterLaunch = tile.HideAfterLaunch,
        AllowUnavailableTarget = true,
        IsLinkedFolder = tile.IsLinkedFolder,
        Size = tile.Size
    };
}
