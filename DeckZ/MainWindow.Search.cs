using DeckZ.Classes;
using DeckZ.Controls.GridViewItems;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Tab = Microsoft.UI.Xaml.Controls.TabViewItem;

namespace DeckZ;

public sealed partial class SearchSuggestion
{
    public string Label { get; }
    public string Source { get; }
    public string Details => Label + "\n" + Source;
    internal GridViewTile Tile { get; }
    internal Tab Page { get; }
    internal int Score { get; }

    internal SearchSuggestion(string label, string source, Tab page = null, GridViewTile tile = null, int score = -1)
        => (Label, Source, Page, Tile, Score) = (label, source, page, tile, score);

    public override string ToString() => Label;
}

public sealed partial class MainWindow
{
    // The live grid can be ahead of the current page's saved list. Inactive
    // pages already own their tiles, including items in unopened groups.
    private IEnumerable<UserControl> SearchMembers(Tab page) =>
        page == CurrentPage ? ItemsGridView.Items.OfType<UserControl>() : Members(page);

    private SearchSuggestion[] FindSuggestions(string text)
    {
        var query = new LauncherSearch(text);

        if (query.Invalid) return SearchError("InvalidRegex");

        var hits = new List<SearchSuggestion>();
        var current = CurrentPage;
        foreach (var page in pageOrder)
        {
            string title = ItemCaption.Inline(page.Header?.ToString());
            foreach (var item in SearchMembers(page))
            {
                string group = ItemCaption.Inline((item as GridViewTileGroup)?.DisplayText);
                foreach (var tile in TilesIn(item))
                {
                    string label = ItemCaption.Inline(tile.DisplayText);
                    int score = query.Empty ? 5 : query.Score(label, tile.Description, tile.Link, tile.ExecutingPath,
                        tile.ExecutingArguments, group, title);
                    if (query.TimedOut) return SearchError("RegexTimeout");
                    if (score < 0) continue;
                    string source = string.IsNullOrEmpty(group) ? title : title + "  ›  " + group;
                    if (IsPageHidden(page)) source += " · " + PageText("Closed");
                    hits.Add(new(label, source, page, tile, score));
                }
            }
        }
        return hits.OrderBy(hit => hit.Score).ThenBy(hit => IsPageHidden(hit.Page))
            .ThenByDescending(hit => hit.Page == current).ToArray();
    }

    private static SearchSuggestion[] SearchError(string key) =>
        [new(LocalizationManager.GetString(key), LocalizationManager.GetString("SearchHint"))];

    bool compactSearch, showingResults;

    private void SearchSlotChanged(object sender, SizeChangedEventArgs args)
    {
        if (args.NewSize.Width <= 0 || FindButton == null) return;
        bool compact = args.NewSize.Width < 180;
        if (compact == compactSearch) return;
        compactSearch = compact;
        PlaceSearch();
    }

    private void PlaceSearch()
    {
        bool inPage = compactSearch && showingResults;
        bool focus = SearchBox.FocusState != FocusState.Unfocused;
        var target = inPage ? SearchPageHost : InlineHost;
        if (!ReferenceEquals(target.Content, SearchBox))
        {
            (inPage ? InlineHost : SearchPageHost).Content = null;
            target.Content = SearchBox;
            if (focus && showingResults) DispatcherQueue.TryEnqueue(() => SearchBox.Focus(FocusState.Programmatic));
        }
        InlineHost.Visibility = compactSearch ? Visibility.Collapsed : Visibility.Visible;
        FindButton.Visibility = compactSearch ? Visibility.Visible : Visibility.Collapsed;
        ResultsTitle.Visibility = inPage ? Visibility.Collapsed : Visibility.Visible;
    }

    private void OpenSearch(object sender, RoutedEventArgs e)
    {
        RenderSearch();
        DispatcherQueue.TryEnqueue(() =>
        {
            if (!showingResults) return;
            SearchBox.Focus(FocusState.Programmatic);
            SearchBox.SelectAll();
        });
    }

    private void LeaveSearch(object sender, RoutedEventArgs e)
    {
        ClearSearch();
        FocusSearch();
    }

    private void FocusSearch()
    {
        if (compactSearch && !showingResults) FindButton.Focus(FocusState.Programmatic);
        else SearchBox.Focus(FocusState.Programmatic);
    }

    private void SearchChanged(object sender, TextChangedEventArgs e)
    {
        if (SearchBox == null || Results == null || !SearchBox.IsLoaded) return;
        if (!string.IsNullOrWhiteSpace(SearchBox.Text) || (showingResults && compactSearch)) RenderSearch();
        else if (showingResults) ClearSearch();
    }

    private void RenderSearch()
    {
        if (!showingResults)
        {
            showingResults = true;
            HomeFrame.Visibility = Visibility.Collapsed;
            SearchPage.Visibility = Visibility.Visible;
            PlaceSearch();
        }
        var hits = FindSuggestions(SearchBox.Text);
        bool error = hits.Length != 0 && hits[0].Tile == null;
        Results.ItemsSource = error ? Array.Empty<SearchSuggestion>() : hits;
        Results.SelectedIndex = -1;
        if (Results.Items.Count > 0) Results.ScrollIntoView(Results.Items[0]);
        ResultCount.Text = string.Format(LocalizationManager.GetString("ResultCount"), Results.Items.Count);
        SearchMessage.Text = error ? hits[0].Label : hits.Length == 0 ? LocalizationManager.GetString("ResultEmpty") : "";
    }

    private async void ResultIconChanged(FrameworkElement sender, DataContextChangedEventArgs args)
    {
        var image = (Image)sender;
        image.Source = null;
        if (args.NewValue is not SearchSuggestion hit || hit.Tile == null) return;
        await hit.Tile.EnsureIconAsync(true);
        if (ReferenceEquals(image.DataContext, hit)) image.Source = hit.Tile.ImageSource ?? WinXCommands.Artwork(null);
    }

    private async void ResultClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is SearchSuggestion hit) await LaunchSuggestion(hit);
    }

    private async void SearchKeys(object sender, KeyRoutedEventArgs e)
    {
        if (!showingResults) return;
        if (e.Key == VirtualKey.Enter)
        {
            e.Handled = true;
            if (Results.SelectedItem is SearchSuggestion hit) await LaunchSuggestion(hit);
            else await SubmitSearch();
        }
        else if (e.Key is VirtualKey.Down or VirtualKey.Up && Results.Items.Count > 0)
        {
            e.Handled = true;
            Results.SelectedIndex = Math.Clamp(Results.SelectedIndex + (e.Key == VirtualKey.Down ? 1 : -1),0,Results.Items.Count-1);
            Results.ScrollIntoView(Results.SelectedItem);
        }
    }

    private async Task LaunchSuggestion(SearchSuggestion hit)
    {
        if (hit?.Tile == null) return;
        // A batch edit may have moved or removed the result while the popup was open.
        if (!pageOrder.Contains(hit.Page) || !SearchMembers(hit.Page).SelectMany(TilesIn).Contains(hit.Tile))
        {
            RenderSearch();
            return;
        }
        bool hide = HideAfterLaunch(hit.Tile, source: hit.Page);
        ClearSearch();
        await hit.Tile.StartAssociatedProcess(minimize: hide);
    }

    private void ClearSearch()
    {
        showingResults = false;
        SearchBox.Text = "";
        Results.ItemsSource = null;
        SearchPage.Visibility = Visibility.Collapsed;
        HomeFrame.Visibility = Visibility.Visible;
        PlaceSearch();
    }

    private async Task SubmitSearch()
    {
        string query = SearchBox.Text?.Trim();
        if (string.IsNullOrWhiteSpace(query)) return;
        if (!LauncherSearch.IsUrl(query) && !LauncherSearch.IsPath(query))
        {
            var matches = FindSuggestions(query);
            if (matches.Length == 0) return;
            // Looking up a whole page or group should not start a random member.
            if (matches[0].Score == 5 || matches[0].Tile == null)
            {
                RenderSearch();
                return;
            }
            await LaunchSuggestion(matches[0]);
            return;
        }

        bool url = LauncherSearch.IsUrl(query);
        bool hide = HideAfterLaunch();
        if (query.StartsWith("www.", StringComparison.OrdinalIgnoreCase)) query = "https://" + query;
        try
        {
            bool folder = !url && Directory.Exists(query);
            if (!url && !folder && !File.Exists(query))
            {
                await ShowSearchError("PathNotFound", "Search_PathNotFoundMessage", query);
                return;
            }
            var info = new ProcessStartInfo { FileName = folder ? "explorer.exe" : query, UseShellExecute = true };
            if (folder) info.Arguments = $"\"{query}\"";
            Process.Start(info);
            ClearSearch();
            MinimizeAfterItemLaunch(hide);
        }
        catch (Exception error)
        {
            await ShowSearchError("Error", url ? "Search_OpenUrlError" : "Search_OpenPathError", query, error.Message);
        }
    }

    private async Task ShowSearchError(string titleKey, string messageKey, string query, string error = null)
    {
        var dialog = new ContentDialog
        {
            Title = LocalizationManager.GetString(titleKey),
            Content = LocalizationManager.FormatSearchMessage(messageKey, query, error),
            CloseButtonText = LocalizationManager.GetString("ButtonOK"),
            XamlRoot = Content.XamlRoot
        };
        await dialog.ShowAsync();
    }
}
