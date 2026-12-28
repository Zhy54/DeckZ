using System;
using System.Collections.Generic;
using System.Linq;
using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Tab = Microsoft.UI.Xaml.Controls.TabViewItem;

namespace DeckZ;

public sealed partial class MainWindow
{
    private PageBook<Tab> book = new();
    private readonly Tab directory = new() { IsClosable = false };
    private Tab[] StripPages => book.DirectoryVisible ? Pages.Append(directory).ToArray() : Pages;
    private Tab SelectedStripPage => book.Recovery ? null : book.DirectorySelected ? directory : CurrentPage;
    private bool ShowingItems => CurrentPage != null && !book.DirectorySelected && !book.Recovery;
    internal bool IsPageHidden(Tab tab) => book.Hidden.Contains(tab);
    internal bool DirectoryVisible => book.DirectoryVisible;
    internal bool DirectorySelected => book.DirectorySelected;
    internal bool CanManagePages => !Editing && !quitting && LoadingDialog.Visibility != Visibility.Visible;
    private static string PageText(string key) => LocalizationManager.GetString("Pages" + key);

    private void ProjectPages()
    {
        projectingPages = true;
        try
        {
            MainTabView.TabItems.Clear();
            foreach (var page in book.Visible) MainTabView.TabItems.Add(page);
            MainTabView.SelectedItem = book.Selected;
            _previousTab = book.Selected;
        }
        finally { projectingPages = false; }
        LoadCurrentTabItems();
        SyncDirectory();
        Guard();
        PaintTabs();
    }

    private void ChangePages(Action change)
    {
        if (!CanManagePages) return;
        SaveCurrentTabItems();
        var before = book.Copy();
        var oldWinX = winXPage;
        bool wasVisible = WinXVisible;
        try
        {
            change();
            ProjectPages();
            SaveAllTabs(true);
        }
        catch (Exception error)
        {
            book = before;
            winXPage = oldWinX;
            ProjectPages();
            Notice(PageText("Manage"), error.Message);
            return;
        }
        undoMove = null;
        if (wasVisible != WinXVisible) RefreshShortcuts();
        preferences?.QueuePageRefresh();
    }

    private void ClosePage(Tab page)
    {
        if (page == directory) { ToggleDirectory(false); return; }
        if (Locked(page) || !Pages.Contains(page)) return;
        ChangePages(() => book.Remove(page, winXPage, false, false, Locked(page)));
    }

    internal void ToggleDirectory(bool show)
    {
        if (show != book.DirectoryVisible) ChangePages(() => book.SetDirectory(show));
    }

    private void RestorePage(Tab page)
    {
        if (!book.Hidden.Contains(page)) return;
        ChangePages(() => book.Restore(page));
    }

    private void SyncDirectory()
    {
        directory.Header = PageText("Directory");
        var content = ShowingItems ? Visibility.Visible : Visibility.Collapsed;
        GridViewBackground.Visibility = ItemActions.Visibility = content;
        SearchBox.IsEnabled = ShowingItems;
        DirectoryScroll.Visibility = ShowingItems ? Visibility.Collapsed : Visibility.Visible;
        DirectoryList.Children.Clear();
        if (!ShowingItems)
        {
            var heading = new TextBlock { Text = PageText(book.DirectorySelected ? "Directory" : CurrentPage == null ? "Empty" : "NoHome"),
                FontSize = 20, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
            DirectoryList.Children.Add(heading);
            var options = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            if (book.DirectorySelected)
            {
                var hide = new Button { Content = PageText("Hide"), IsEnabled = CanManagePages };
                hide.Click += (_, _) => ToggleDirectory(false);
                options.Children.Add(hide);
            }
            var settings = new Button { Content = PageText("Manage") };
            settings.Click += (_, _) => { ShowManager("recovery"); };
            options.Children.Add(settings);
            DirectoryList.Children.Add(options);
            if (book.DirectorySelected) FillPageRows(DirectoryList, false);
        }
        QueueRows();
    }

    internal void FillPageRows(StackPanel list, bool hiddenOnly)
    {
        foreach (var page in pageOrder)
        {
            bool hidden = book.Hidden.Contains(page);
            if (hiddenOnly && !hidden) continue;
            var row = new Grid { ColumnSpacing = 12, Padding = new Thickness(10, 6, 10, 6),
                CornerRadius = new CornerRadius(6), Background = new SolidColorBrush(Windows.UI.Color.FromArgb(16, 128, 128, 128)) };
            row.ColumnDefinitions.Add(new ColumnDefinition());
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var name = new TextBlock { Text = page.Header?.ToString(), VerticalAlignment = VerticalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis };
            ToolTipService.SetToolTip(name, name.Text);
            var state = new TextBlock { Text = PageText(hidden ? "Closed" : "Visible"),
                Opacity = .75, VerticalAlignment = VerticalAlignment.Center };
            var action = new Button { Content = PageText(hidden ? "Restore" : "Open"), IsEnabled = CanManagePages };
            AutomationProperties.SetName(action, action.Content + " · " + name.Text);
            action.Click += (_, _) => { if (hidden) RestorePage(page); else SelectTab(page); };
            Grid.SetColumn(state, 1);
            Grid.SetColumn(action, 2);
            row.Children.Add(name);
            row.Children.Add(state);
            row.Children.Add(action);
            list.Children.Add(row);
        }
    }
}

public sealed partial class SettingsWindow
{
    (string Id, string Title, bool Hidden, bool WinX)[] recoveryPages;
    (string Language, bool Manage, bool Directory, HomePreferences Home) recoverySelection;
    private void RefreshRecovery()
    {
        var main = ManagementClient.Current;
        if (main == null || RecoveryRows == null) return;
        var selection = (LocalizationManager.GetCurrentLanguage(), main.CanManagePages, main.DirectoryVisible, draft.Home);
        var rows = main.State.All.Select(p => (p.Id, p.Header, p.Hidden, p.IsWinX)).ToArray();
        if (!loading && recoveryPages != null && recoverySelection == selection && rows.SequenceEqual(recoveryPages)) return;
        var choices = main.HomeChoices;
        recoverySelection = selection;
        recoveryPages = rows;
        RecoveryRows.Children.Clear();
        var home = new ComboBox
        {
            Header = LocalizationManager.GetString("PagesHome"),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            IsEnabled = main.CanManagePages
        };
        home.Items.Add(LocalizationManager.GetString("PagesAutomatic"));
        home.Items.Add(LocalizationManager.GetString("OpenLast"));
        int selected = 0;
        for (int i = 0; i < choices.Length; i++)
        {
            var page = choices[i];
            string suffix = main.IsPageHidden(page) ? " · " + LocalizationManager.GetString("PagesClosed") : "";
            home.Items.Add($"{LocalizationManager.GetString("OpenSpecific")} · {i + 1}. {page.Header}{suffix}");
            if (page.Id == draft.Home.Id) selected = i + 2;
        }
        if (draft.Home.Resume) selected = 1;
        home.SelectedIndex = selected;
        home.SelectionChanged += (sender, _) =>
        {
            if (RecoveryRows.Children.Count == 0 || !ReferenceEquals(sender, RecoveryRows.Children[0])) return;
            int index = ((ComboBox)sender).SelectedIndex;
            if (index >= 0 && index < choices.Length + 2)
                ChangeHome(new(index == 1 ? basis.Home.Id : index == 0 ? null : choices[index - 2].Id, index == 1));
        };
        RecoveryRows.Children.Add(home);
        RecoveryRows.Children.Add(new TextBlock { Text = LocalizationManager.GetString("PagesHomeHint"),
            TextWrapping = TextWrapping.Wrap, Opacity = .75 });
        RecoveryTitle.Text = LocalizationManager.GetString("PagesManage");
        var control = new Button { Content = LocalizationManager.GetString(
            main.DirectoryVisible ? "PagesHide" : "PagesRestoreDirectory"), IsEnabled = main.CanManagePages };
        control.Click += (_, _) => main.ToggleDirectory(!main.DirectoryVisible);
        RecoveryRows.Children.Add(control);
        int controls = RecoveryRows.Children.Count;
        main.FillPageRows(RecoveryRows, true);
        if (RecoveryRows.Children.Count == controls)
            RecoveryRows.Children.Add(new TextBlock { Text = LocalizationManager.GetString("PagesNone"), Opacity = .75 });
    }
}
