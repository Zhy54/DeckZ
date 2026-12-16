using System;
using System.Linq;
using System.Runtime.CompilerServices;
using DeckZ.Classes;
using Microsoft.UI.Xaml.Controls;

namespace DeckZ;

public sealed partial class MainWindow
{
    static readonly ConditionalWeakTable<TabViewItem, object> lockedTabs = new();
    internal static bool Locked(TabViewItem tab) => tab != null && lockedTabs.TryGetValue(tab, out _);
    internal bool CanMoveItems => !Editing && !Locked(CurrentPage);

    void ApplyTabLock()
    {
        ItemsGridView.CanReorderItems = ItemsGridView.CanDragItems = CanMoveItems;
        // Reordering a neighbour would also shift the locked tab's position.
        MainTabView.CanReorderTabs = !Editing && !Pages.Any(Locked);
    }

    void ToggleTabLock(TabViewItem tab)
    {
        if (Editing || !Pages.Contains(tab)) return;
        void Flip()
        {
            if (!lockedTabs.Remove(tab)) lockedTabs.Add(tab, new object());
        }
        Flip();
        try { SaveAllTabs(true); }
        catch (Exception error)
        {
            Flip();
            Notice(LocalizationManager.GetString("TabLock"), error.Message);
            return;
        }
        undoMove = null;
        Guard();
    }
}
