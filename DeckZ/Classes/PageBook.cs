using System;
using System.Collections.Generic;
using System.Linq;

namespace DeckZ.Classes;

// Order includes the closed pages. The directory is a view of this collection,
// never a target for a shortcut or a candidate for the last-page check.
internal sealed class PageBook<T> where T : class
{
    internal readonly List<T> Order = new();
    internal readonly HashSet<T> Hidden = new();
    internal bool DirectoryVisible = true;
    internal T Home;
    internal bool ResumeLastPage;
    internal bool Recovery;
    internal bool DirectoryBadgeHidden;
    internal readonly Dictionary<T, TabBadge> Badges = new();

    internal T HomeTarget(T winX) =>
        Home != null && Home != winX && Order.Contains(Home) && !Hidden.Contains(Home)
            ? Home : Visible.FirstOrDefault(page => page != winX);

    internal void SetBadge(T page, TabBadge badge, bool special)
    {
        if (badge?.Normalize(special) is { } normalized) Badges[page] = normalized;
        else Badges.Remove(page);
    }
    internal bool DirectorySelected;
    internal T Selected;
    internal IEnumerable<T> Visible => Order.Where(page => !Hidden.Contains(page));

    internal void Select(T page, bool directory = false)
    {
        Recovery = false;
        Selected = page != null && Order.Contains(page) && !Hidden.Contains(page)
            ? page : Visible.FirstOrDefault();
        DirectorySelected = DirectoryVisible && (directory || Selected == null);
    }

    internal void SetDirectory(bool visible)
    {
        Recovery = false;
        DirectoryVisible = visible;
        DirectorySelected = visible;
    }

    internal void Restore(T page)
    {
        if (!Order.Contains(page)) return;
        Hidden.Remove(page);
        Select(page);
    }

    internal bool CanDelete(T page, T winX) =>
        page != null && page != winX && Order.Contains(page) && !Hidden.Contains(page) &&
        Order.Any(other => other != page && other != winX);

    internal bool Remove(T page, T winX, bool delete, bool confirmed, bool locked)
    {
        if (locked || !Order.Contains(page) || Hidden.Contains(page) ||
            (delete && (!confirmed || !CanDelete(page, winX)))) return false;
        int index = Order.IndexOf(page);
        if (delete)
        {
            Order.RemoveAt(index);
            Badges.Remove(page);
            if (Home == page) Home = null;
        }
        else Hidden.Add(page);
        if (Selected == page)
        {
            var neighbour = Order.Skip(index).FirstOrDefault(p => !Hidden.Contains(p)) ??
                Visible.LastOrDefault();
            Select(neighbour, DirectorySelected);
        }
        return true;
    }

    internal void Move(T from, T to)
    {
        var visible = Visible.ToList();
        int index = visible.IndexOf(to);
        if (from == to || index < 0 || !visible.Remove(from)) return;
        visible.Insert(index, from);
        for (int i = 0, n = 0; i < Order.Count; i++)
            if (!Hidden.Contains(Order[i])) Order[i] = visible[n++];
    }

    internal PageBook<T> Copy()
    {
        var copy = new PageBook<T> { DirectoryVisible = DirectoryVisible,
            Home = Home, ResumeLastPage = ResumeLastPage, Recovery = Recovery, DirectoryBadgeHidden = DirectoryBadgeHidden,
            DirectorySelected = DirectorySelected, Selected = Selected };
        foreach (var pair in Badges) copy.Badges.Add(pair.Key, pair.Value);
        copy.Order.AddRange(Order);
        copy.Hidden.UnionWith(Hidden);
        return copy;
    }
}
