using DeckZ.Classes;
using Microsoft.UI.Xaml.Media.Imaging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace DeckZ.Controls.GridViewItems;

public sealed partial class GridViewTile
{
    // UI-thread only. Do not retain detached controls or evict custom art, presets or edits.
    private static readonly SemaphoreSlim conversions = new(2);
    private static readonly Queue<(WeakReference<GridViewTile> tile, int version)> parked = new();
    private const int InactiveIconLimit = 32;
    private int parkVersion;
    private Task loadingIcon;
    private BitmapImage generated;
    private bool requestedByEditor;
    internal bool DeferredIcon { get; set; }

    private bool InUse => IsLoaded || (GroupParent?.IsLoaded == true && GroupParent.Items.IndexOf(this) is >= 0 and < 4);
    private bool NeedsIcon => DeferredIcon && ImageSource == null && string.IsNullOrEmpty(CustomImagePath);

    internal void ParkIcon()
    {
        if (generated == null || InUse) return;
        parked.Enqueue((new(this), ++parkVersion));
        while (parked.Count > InactiveIconLimit)
        {
            var item = parked.Dequeue();
            if (item.tile.TryGetTarget(out var tile) && tile.parkVersion == item.version &&
                !tile.InUse && tile.generated != null && ReferenceEquals(tile.generated, tile.ImageSource) &&
                string.IsNullOrEmpty(tile.CustomImagePath))
            {
                tile.ImageSource = null;
                tile.generated = null;
                tile.GroupParent?.UpdatePreview();
            }
        }
    }

    internal Task EnsureIconAsync(bool editor = false)
    {
        if (!NeedsIcon) return Task.CompletedTask;
        requestedByEditor |= editor;
        return loadingIcon ??= LoadIconAsync();
    }

    private async Task LoadIconAsync()
    {
        // Let the first frame and the current layout pass finish before shell extraction.
        await Task.Yield();
        await conversions.WaitAsync();
        try
        {
            if (!NeedsIcon || (!InUse && !requestedByEditor)) return;
            string path = ExecutingPath;
            BitmapImage result;
            try
            {
                result = Directory.Exists(path) ? await IconHelpers.GetFolderIcon(path)
                                                 : await IconHelpers.GetFileIcon(path);
            }
            catch (Exception) { result = null; }
            if (path != ExecutingPath || !NeedsIcon) return;
            ImageSource = result ?? WinXCommands.Artwork(null);
            generated = ImageSource;
            GroupParent?.UpdatePreview();
            if (!InUse) ParkIcon();
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
        finally
        {
            loadingIcon = null;
            requestedByEditor = false;
            conversions.Release();
        }
    }
}
