using DeckZ.Classes;
using DeckZ.Controls.GridViewItems;
using Microsoft.UI.Xaml.Controls;
using System.Runtime.CompilerServices;

namespace DeckZ;

public sealed partial class MainWindow
{
    private sealed class PageBehavior { internal bool? Hide; }
    private static readonly ConditionalWeakTable<TabViewItem, PageBehavior> launchBehaviors = new();

    internal static bool? PageLaunchBehavior(TabViewItem page) =>
        page != null && launchBehaviors.TryGetValue(page, out var value) ? value.Hide : null;

    internal static void SetPageLaunchBehavior(TabViewItem page, bool? hide) =>
        launchBehaviors.GetOrCreateValue(page).Hide = hide;

    internal static bool ResolveLaunchBehavior(bool? once, bool? item, bool? page, bool global) =>
        once ?? item ?? page ?? global;

    internal bool HideAfterLaunch(GridViewTile tile = null, bool? once = null, TabViewItem source = null) =>
        ResolveLaunchBehavior(once, tile?.HideAfterLaunch, ProfileStore.Options.PerTabSettingsEnabled ? PageLaunchBehavior(source ?? CurrentPage) : null,
            UserSettingsClass.MinimizeOnItemLaunch);
}
