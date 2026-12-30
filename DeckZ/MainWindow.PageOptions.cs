using DeckZ.Classes;
using System;
using System.Collections.Generic;
using System.Linq;
using Tab = Microsoft.UI.Xaml.Controls.TabViewItem;

namespace DeckZ;

public sealed partial class MainWindow
{
    internal string HomeId => book.Home == null ? null : PageId(book.Home);
    internal bool DirectoryBadgeHidden => book.DirectoryBadgeHidden;
    internal TabBadge BadgeFor(Tab page) => page == directory
        ? new TabBadge { Hidden = book.DirectoryBadgeHidden } : book.Badges.GetValueOrDefault(page);
    internal Tab[] HomeChoices => pageOrder.Where(p => !IsWinXPage(p)).ToArray();

    internal bool ResumeLastPage => book.ResumeLastPage;

    internal void ChooseHome(Tab page, bool resumeLast = false)
    {
        if (page != null && (!pageOrder.Contains(page) || IsWinXPage(page))) return;
        SavePageOptions(() =>
        {
            book.ResumeLastPage = resumeLast;
            // An explicit --show-home request still has a destination in resume mode.
            if (!resumeLast) book.Home = page;
        });
    }

    private void SelectHome()
    {
        var page = book.HomeTarget(winXPage);
        if (page != null) SelectTab(page);
        else if (book.DirectoryVisible && !Editing) SelectTab(directory);
        else if (!Editing)
        {
            // Only Win+X or no tab is visible. Keep all hidden pages hidden.
            // Keep the underlying page intact for the editor and persistence.
            book.Recovery = true;
            SyncDirectory();
            Guard();
        }
    }

    private void ChangeBadge(Tab page, TabBadge badge)
    {
        if (page != directory && !pageOrder.Contains(page)) return;
        SavePageOptions(() =>
        {
            if (page == directory) book.DirectoryBadgeHidden = badge?.Hidden == true;
            else book.SetBadge(page, badge, IsWinXPage(page));
        });
    }

    private void SavePageOptions(Action change)
    {
        if (!CanManagePages) return;
        var before = book.Copy();
        try
        {
            change();
            SaveAllTabs(true);
        }
        catch (Exception error)
        {
            book = before;
            Notice(PageText("Manage"), error.Message);
        }
        PaintTabs();
        preferences?.QueuePageRefresh();
    }

    private bool HasBadge(Tab page)
    {
        var badge = BadgeFor(page);
        if (badge?.Hidden == true) return false;
        return page == directory || IsWinXPage(page) || TabBadge.Glyph(badge?.Art) != null ||
            TabBadge.FilePath(ProfileLocation.Current.Settings, badge?.Art) != null;
    }
}
