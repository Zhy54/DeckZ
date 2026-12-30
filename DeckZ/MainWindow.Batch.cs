using DeckZ.Classes;
using DeckZ.Controls.GridViewItems;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using System;
using System.Collections.Generic;
using System.Linq;
using Tab = Microsoft.UI.Xaml.Controls.TabViewItem;

namespace DeckZ;

public sealed partial class MainWindow
{
    // Keys are valid only for this editor lifetime. No paths, visible names or
    // positions in a re-ordered tab strip are used as identifiers for a write.
    sealed record SourceRow(GridViewTile Tile, Tab Page, GridViewTileGroup Group, ItemFields Fields,
        string Path, bool? Hide);
    private List<SourceRow> batchRows;
    private Dictionary<string, (Tab Page, GridViewTileGroup Group)> batchGroups;
    bool batchBackedUp;

    static SourceRow ReadSource(GridViewTile tile, Tab page, GridViewTileGroup group) =>
        new(tile, page, group, new(tile.DisplayText, tile.Link, tile.ExecutingArguments, tile.Description,
            tile.CustomImagePath), tile.ExecutingPath, tile.HideAfterLaunch);
    static string EditableLink(SourceRow row) =>
        string.IsNullOrWhiteSpace(row.Fields.Link) ? row.Path : row.Fields.Link;

    BatchData BeginBatch()
    {
        batchRows = new();
        batchGroups = new();
        batchBackedUp = false;
        var items = new List<BatchItem>();
        var groups = new List<GroupInfo>();
        foreach (var page in Pages)
        {
            void Add(GridViewTile tile, GridViewTileGroup group, string key)
            {
                var source = ReadSource(tile, page, group);
                items.Add(new(batchRows.Count, PageId(page), key,
                    new(tile.DisplayText ?? "", EditableLink(source) ?? "", tile.ExecutingArguments ?? "",
                        tile.Description ?? "", tile.CustomImagePath ?? ""),
                    tile.ExecutingPath ?? "", tile.PresetId, tile.HideAfterLaunch, Recent.Contains(tile)));
                batchRows.Add(source);
            }
            foreach (var item in Members(page))
            {
                if (item is GridViewTile tile) Add(tile, null, null);
                else if (item is GridViewTileGroup group)
                {
                    string key = groups.Count.ToString();
                    groups.Add(new(key, PageId(page), group.DisplayText));
                    batchGroups.Add(key, (page, group));
                    foreach (var child in group.Items) Add(child, group, key);
                }
            }
        }
        return new(groups.ToArray(), items.ToArray());
    }

    int? BatchKey(GridViewTile tile)
    {
        int index = batchRows.FindIndex(r => r.Tile == tile);
        return index < 0 ? null : index;
    }

    void EndBatch()
    {
        batchRows = null;
        batchGroups = null;
        batchBackedUp = false;
    }

    static void SetBatchFields(GridViewTile tile, ItemFields data, string path, bool? hide)
    {
        tile.DisplayText = data.Name;
        tile.Link = data.Link;
        tile.Description = data.Note;
        tile.ExecutingArguments = data.Args;
        tile.ExecutingPath = path;
        tile.CustomImagePath = data.Path;
        tile.HideAfterLaunch = hide;
    }

    void SaveBatchChanges(BatchChange[] edits)
    {
        if (batchRows == null || edits == null || edits.Length == 0 ||
            edits.Select(e => e.Key).Distinct().Count() != edits.Length) throw Busy();
        SaveCurrentTabItems();
        var pages = Pages.ToDictionary(t => t, t => Members(t).ToList());
        var pending = edits.Select(edit =>
        {
            if ((uint)edit.Key >= batchRows.Count || edit.Data == null) throw Busy();
            var row = batchRows[edit.Key];
            var tab = pages.Keys.SingleOrDefault(t => PageId(t) == edit.Page) ?? throw Busy();
            GridViewTileGroup group = null;
            if (edit.Group != null)
            {
                if (!batchGroups.TryGetValue(edit.Group, out var target) || target.Page != tab ||
                    !pages[tab].Contains(target.Group)) throw Busy();
                group = target.Group;
            }
            if (!pages.TryGetValue(row.Page, out var members) ||
                (row.Group == null ? !members.Contains(row.Tile) :
                    !members.Contains(row.Group) || !row.Group.Items.Contains(row.Tile)) ||
                row != ReadSource(row.Tile, row.Page, row.Group)) throw Busy();
            bool moved = tab != row.Page || group != row.Group;
            if (moved && (Locked(row.Page) || Locked(tab))) throw Busy();
            return (edit, row, tab, group, moved, image:row.Tile.ImageSource, deferred:row.Tile.DeferredIcon);
        }).ToArray();

        if (!batchBackedUp)
        {
            SaveAllTabs(true);
            ProfileStore.Backup("BeforeEdit");
            batchBackedUp = true;
        }
        var groups = pages.Values.SelectMany(x => x).OfType<GridViewTileGroup>().Distinct()
            .ToDictionary(g => g, g => g.Items.ToList());
        int removalCount = WinXRemovalCount;
        var saved = new Dictionary<int, SourceRow>();
        try
        {
            foreach (var change in pending)
            {
                var (edit, row, tab, group, moved, _, _) = change;
                var tile = row.Tile;
                var fields = edit.Data;
                bool newLink = fields.Link != EditableLink(row);
                string path = newLink && !string.IsNullOrWhiteSpace(fields.Link) ? fields.Link.Trim() : row.Path;
                SetBatchFields(tile, newLink ? fields : fields with { Link = row.Fields.Link }, path, edit.Hide);
                if ((fields.Path ?? "") != (row.Fields.Path ?? "") ||
                    (path != row.Path && string.IsNullOrEmpty(fields.Path)))
                {
                    if (!string.IsNullOrEmpty(fields.Path)) tile.ImageSource = new BitmapImage(new Uri(fields.Path));
                    else if (tile.PresetId != null) WinXCommands.UseDefaultImage(tile);
                    else { tile.ImageSource = null; tile.DeferredIcon = true; }
                }
                var destination = tile;
                if (moved)
                {
                    if (IsWinXPage(row.Page) && row.Page != tab && tile.PresetId != null)
                    {
                        NoteBatchWinXTransfer(row.Page, tile, row.Group);
                        destination = CopyWinXPreset(tile);
                    }
                    if (row.Group != null) { row.Group.Items.Remove(tile); tile.UnassociateGroup(); }
                    else Members(row.Page).Remove(tile);
                    if (group != null) { group.Items.Add(destination); destination.AssociateGroup(group); }
                    else Members(tab).Add(destination);
                }
                saved.Add(edit.Key, ReadSource(destination, tab, group));
            }
            foreach (var group in groups.Keys) group.UpdatePreview();
            RefreshBatch();
            SaveAllTabs(true);
        }
        catch
        {
            RollBackWinXTransfers(removalCount);
            foreach (var entry in pages) entry.Key.Tag = entry.Value;
            foreach (var change in pending)
            {
                var row = change.row;
                SetBatchFields(row.Tile, row.Fields, row.Path, row.Hide);
                row.Tile.ImageSource = change.image;
                row.Tile.DeferredIcon = change.deferred;
                row.Tile.UnassociateGroup();
            }
            foreach (var (group, items) in groups)
            {
                group.Items.Clear();
                foreach (var tile in items) { group.Items.Add(tile); tile.AssociateGroup(group); }
                group.UpdatePreview();
            }
            RefreshBatch();
            throw;
        }
        foreach (var (key, source) in saved)
        {
            batchRows[key] = source;
            if (source.Page == CurrentPage && source.Tile.DeferredIcon) _ = source.Tile.EnsureIconAsync();
        }
        preferences?.QueuePageRefresh();
    }
}
