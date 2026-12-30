using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using DeckZ.Classes;
using DeckZ.Controls.GridViewItems;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Windows.UI;

namespace DeckZ
{
    /// <summary>
    /// Tab management partial class for MainWindow
    /// </summary>
    public sealed partial class MainWindow
    {
   // Tab management methods
 
        /// <summary>
  /// Initialize tabs - create default tab if none exist
  /// </summary>
        private void InitializeTabs()
        {
            var first = new TabViewItem { Header = LocalizationManager.GetString("DefaultTabName"), Tag = new List<UserControl>() };
            AttachTabContextMenu(first);
            book = new();
            pageOrder.Add(first);
            book.Select(first);
            ProjectPages();
        }

        private void MainTabView_AddTabButtonClick(TabView sender, object args)
        {
            ChangePages(() =>
            {
                var tab = new TabViewItem { Header = LocalizationManager.GetString("NewTabName", pageOrder.Count + 1),
                    Tag = new List<UserControl>() };
                AttachTabContextMenu(tab);
                pageOrder.Add(tab);
                book.Select(tab);
            });
        }

        private void AttachTabContextMenu(Microsoft.UI.Xaml.Controls.TabViewItem tab)
        {
            WireTab(tab);
            tab.ContextRequested -= ShowPageCommands;
            tab.ContextRequested += ShowPageCommands;
            tab.IsClosable = false;
        }

        // Both the hidden TabView projection and the rendered strip point to the same page.
        // Build commands only when invoked, including the keyboard context-menu gesture.
        private void ShowPageCommands(UIElement source, Microsoft.UI.Xaml.Input.ContextRequestedEventArgs args)
        {
            var page = source as TabViewItem ?? (source as FrameworkElement)?.Tag as TabViewItem;
            if (page == null || args.Handled) return;
            var menu = CreateTabMenu(page);
            if (args.TryGetPosition(source, out var location)) menu.ShowAt(source, location);
            else menu.ShowAt((FrameworkElement)source);
            args.Handled = true;
        }

        MenuFlyout CreateTabMenu(TabViewItem tab)
        {
            var contextMenu = new MenuFlyout();
            var closeItem = new MenuFlyoutItem { Text = PageText("Close"), Icon = new FontIcon { Glyph = "\uE738" } };
            closeItem.Click += (_, _) => ClosePage(tab);
            if (tab == directory)
            {
                AddPageCommands(contextMenu, tab);
                closeItem.Text = PageText("Hide");
                contextMenu.Items.Add(closeItem);
                contextMenu.Opening += (_, _) => closeItem.IsEnabled = CanManagePages;
                return contextMenu;
            }
            
 // Rename menu item
     var renameItem = new MenuFlyoutItem
 {
   Text = LocalizationManager.GetString("TabRename"),
      Icon = new SymbolIcon(Symbol.Rename)
  };
   renameItem.Click += (s, e) => RenameTab_Click(tab);
  contextMenu.Items.Add(renameItem);
  AddPageCommands(contextMenu, tab);
      
   // Color submenu
  var colorItem = new MenuFlyoutSubItem
       {
  Text = LocalizationManager.GetString("TabChangeColor"),
      Icon = new SymbolIcon(Symbol.FontColor)
    };
 
 AddColorCommands(tab, colorItem);
 // Add color presets
     foreach (var colorPreset in _tabColorPresets)
    {
    // Create menu item with localized color name
         var colorMenuItem = new MenuFlyoutItem
    {
   Text = $"  {LocalizationManager.GetString($"Color{colorPreset.Key}")}"
    };
  
          colorMenuItem.Click += (s, e) => ChangeTabColor_Click(tab, colorPreset.Value);
            
       // Use a filled circle icon as preview (Segoe MDL2 Assets)
   var colorIcon = new FontIcon
         {
   Glyph = "\uE91F",  // CircleShapeSolid - filled circle
  Foreground = new SolidColorBrush(colorPreset.Value),
    FontSize = 14,
   FontFamily = new FontFamily("Segoe MDL2 Assets")
       };
     colorMenuItem.Icon = colorIcon;
          
    colorItem.Items.Add(colorMenuItem);
      }
 
       contextMenu.Items.Add(colorItem);

            var viewSettings = new MenuFlyoutItem
            {
                Text = LocalizationManager.GetString("SectionTabViews"), Icon = new FontIcon { Glyph = "\uE8A9" }
            };
            viewSettings.Click += (_, _) =>
            {
                ShowManager("views", tab);
            };
            contextMenu.Items.Add(viewSettings);

            var toggle = new MenuFlyoutItem();
            toggle.Click += (_, _) => ToggleTabLock(tab);
            contextMenu.Items.Add(toggle);
            contextMenu.Items.Add(new MenuFlyoutSeparator());
            
            contextMenu.Items.Add(closeItem);
            var deleteItem = new MenuFlyoutItem
            {
                Text = LocalizationManager.GetString("TabDelete"),
                Icon = new SymbolIcon(Symbol.Delete)
            };
            if (!IsWinXPage(tab))
            {
                deleteItem.Click += (_, _) => DeleteTab_Click(tab);
                contextMenu.Items.Add(deleteItem);
            }

            void Refresh()
            {
                toggle.Text = LocalizationManager.GetString(Locked(tab) ? "TabUnlock" : "TabLock");
                toggle.Icon = new FontIcon { Glyph = Locked(tab) ? "\uE785" : "\uE72E" };
                renameItem.IsEnabled = colorItem.IsEnabled = toggle.IsEnabled = !Editing;
                closeItem.IsEnabled = deleteItem.IsEnabled = CanManagePages && !Locked(tab);
                bool dark = Container.ActualTheme == ElementTheme.Dark;
                closeItem.Foreground = new SolidColorBrush(dark ? Microsoft.UI.Colors.White : Microsoft.UI.Colors.Black);
                deleteItem.Foreground = new SolidColorBrush(dark ? Color.FromArgb(255, 255, 134, 134) : Color.FromArgb(255, 190, 24, 38));
            }
            Refresh();
            contextMenu.Opening += (_, _) => Refresh();
            return contextMenu;
  }

    /// <summary>
        /// Handle tab color change
     /// </summary>
        private void ChangeTabColor_Click(Microsoft.UI.Xaml.Controls.TabViewItem tab, Color color)
 {
      if (color.A == 0)
      {
          _tabColors.Remove(tab);
          tab.IconSource = null;
          PaintTabs();
          SaveAllTabs();
          return;
      }
      // Store the color in the dictionary
      _tabColors[tab] = color;

          // Apply the color with a separator for visual distinction
            UpdateTabColorSeparator(tab, color);
            PaintTabs();

          // Persist immediately - see the comment in MainTabView_AddTabButtonClick
          SaveAllTabs();
  }

        /// <summary>
  /// Update tab color with a colored circle instead of border
     /// </summary>
        private void UpdateTabColorSeparator(Microsoft.UI.Xaml.Controls.TabViewItem tab, Color color)
        {
   tab.IconSource = new Microsoft.UI.Xaml.Controls.FontIconSource
   {
    Glyph = "\uE91F",  // Segoe MDL2 Assets: CircleShapeSolid
       Foreground = new SolidColorBrush(color),
       FontSize = 12,
       FontFamily = new FontFamily("Segoe MDL2 Assets")
   };
        }

        /// <summary>
        /// Handle tab rename
        /// </summary>
        private async void RenameTab_Click(Microsoft.UI.Xaml.Controls.TabViewItem tab)
     {
            if (Editing) return;
        var textBox = new TextBox
       {
 Text = tab.Header?.ToString() ?? "",
 PlaceholderText = LocalizationManager.GetString("TabRenamePlaceholder"),
      Width = 250
   };
 
 var dialog = new ContentDialog
     {
        Title = LocalizationManager.GetString("TabRenameTitle"),
       Content = textBox,
  PrimaryButtonText = LocalizationManager.GetString("ButtonOK"),
 CloseButtonText = LocalizationManager.GetString("ButtonCancel"),
  DefaultButton = ContentDialogButton.Primary,
XamlRoot = this.Content.XamlRoot
       };
  
  var result = await dialog.ShowAsync();
 
    if (result == ContentDialogResult.Primary && !string.IsNullOrWhiteSpace(textBox.Text))
       {
 tab.Header = textBox.Text;
 if (book.DirectorySelected) SyncDirectory();
 preferences?.QueuePageRefresh();
 PaintTabs();

            // Persist immediately - see the comment in MainTabView_AddTabButtonClick
            SaveAllTabs();
        }
        }

        /// <summary>
        /// Handle tab delete
        /// </summary>
        private async void DeleteTab_Click(TabViewItem tab)
        {
            if (!CanManagePages || Locked(tab) || IsWinXPage(tab) || !Pages.Contains(tab)) return;
            if (!book.CanDelete(tab, winXPage))
            {
                Notice(LocalizationManager.GetString("TabCannotDeleteTitle"), PageText("Last"));
                return;
            }
            SaveCurrentTabItems();
            int count = Members(tab).Count;
            var dialog = new ContentDialog
            {
                Title = LocalizationManager.GetString("TabDeleteTitle") + " · " + tab.Header,
                Content = count == 0 ? LocalizationManager.GetString("TabDeleteMessage") :
                    LocalizationManager.GetString("TabDeleteWithItemsMessage", count),
                PrimaryButtonText = LocalizationManager.GetString("ButtonDelete"),
                CloseButtonText = LocalizationManager.GetString("ButtonCancel"),
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = Container.XamlRoot
            };
            var result = await dialog.ShowAsync();
            if (result != ContentDialogResult.Primary || Locked(tab) || !book.CanDelete(tab, winXPage)) return;
            ChangePages(() => book.Remove(tab, winXPage, true, result == ContentDialogResult.Primary, Locked(tab)));
            if (!pageOrder.Contains(tab)) _tabColors.Remove(tab);
        }

        private void MainTabView_SelectionChanged(object sender, Microsoft.UI.Xaml.Controls.SelectionChangedEventArgs e)
      {
          HandleSelectedTab();
      }

        private void SelectTab(Microsoft.UI.Xaml.Controls.TabViewItem page)
        {
            if (quitting || LoadingDialog.Visibility == Visibility.Visible) return;
            if (page == directory)
            {
                if (!book.DirectoryVisible || Editing) return;
                SaveCurrentTabItems();
                book.Select(CurrentPage, true);
                SyncDirectory();
                Guard();
                return;
            }
            if (!Pages.Contains(page)) return;
            // Repeated requests for the visible page need only raise the window.
            if (!book.Recovery && !book.DirectorySelected && page == CurrentPage &&
                page == _previousTab && ReferenceEquals(MainTabView.SelectedItem, page)) return;
            book.Select(page);
            MainTabView.SelectedItem = page;
            HandleSelectedTab();
            SyncDirectory();
            Guard();
        }

        private void HandleSelectedTab()
        {
            if (projectingPages || CurrentPage == null || CurrentPage == _previousTab) return;
            if (_previousTab != null) _previousTab.Tag = ItemsGridView.Items.OfType<UserControl>().ToList();
            _previousTab = CurrentPage;
            book.Select(CurrentPage);
            LoadCurrentTabItems();
            ApplyTabLock();
            PaintTabs();
        }

        /// <summary>
        /// Save current ItemsGridView items to current tab's Tag
        /// </summary>
        private void SaveCurrentTabItems()
        {
System.Diagnostics.Debug.WriteLine("SaveCurrentTabItems called");
   
       if (MainTabView.SelectedItem is Microsoft.UI.Xaml.Controls.TabViewItem currentTab)
      {
        System.Diagnostics.Debug.WriteLine($"Current tab: {currentTab.Header}");
        System.Diagnostics.Debug.WriteLine($"ItemsGridView.Items.Count: {ItemsGridView.Items.Count}");
        
        var items = new List<UserControl>();
   foreach (var item in ItemsGridView.Items)
   {
      if (item is UserControl control)
{
                items.Add(control);
  }
      }
      
     System.Diagnostics.Debug.WriteLine($"Saving {items.Count} items to tab.Tag");
      currentTab.Tag = items;
   }
   else
   {
       System.Diagnostics.Debug.WriteLine("ERROR: MainTabView.SelectedItem is NOT a TabViewItem!");
   }
      }

        /// <summary>
        /// Load items from current tab's Tag to ItemsGridView
        /// </summary>
    private void LoadCurrentTabItems()
   {
       ItemsGridView.Items.Clear();
       ApplyGridAlignment();
       if (showingBoard) DispatcherQueue.TryEnqueue(() =>
       {
           if (ItemsGridView.ItemsPanelRoot is DeckZ.Controls.FreeBoard panel)
               PagingAncestor<ScrollViewer>(panel)?.ChangeView(0, 0, null, true);
       });
            
    if (MainTabView.SelectedItem is Microsoft.UI.Xaml.Controls.TabViewItem currentTab)
            {
 if (currentTab.Tag is List<UserControl> items)
   {
       foreach (var item in items)
    {
  if (item is GridViewTile tile)
     {
   tile.EnsureVisual();
   RefreshItem(tile);
   // Tiles persist across tab switches (they live in tab.Tag), so unsubscribe first to
   // avoid stacking duplicate handlers each time this tab is reloaded - otherwise dropping
   // one tile onto another after switching tabs a few times fires GridViewTile_Drop multiple
   // times for a single drop, corrupting/duplicating group creation.
   tile.Drop -= GridViewTile_Drop;
   tile.DragEnter -= GridViewTile_DragEnter;
   tile.DragLeave -= GridViewTile_DragLeave;
   tile.Drop += GridViewTile_Drop;
        tile.DragEnter += GridViewTile_DragEnter;
            tile.DragLeave += GridViewTile_DragLeave;
              ItemsGridView.Items.Add(tile);
        }
          else if (item is GridViewTileGroup group)
          {
       RefreshItem(group);
       // Same idempotency concern as GridViewTile above
       group.DragEnter -= GridViewTileGroup_DragEnter;
       group.DragLeave -= GridViewTileGroup_DragLeave;
       group.Drop -= GridViewTileGroup_Drop;
       group.DragEnter += GridViewTileGroup_DragEnter;
    group.DragLeave += GridViewTileGroup_DragLeave;
   group.Drop += GridViewTileGroup_Drop;
      ItemsGridView.Items.Add(group);
    }
  }
       }
          }
        }

        /// <summary>
  /// Save all tabs to disk
 /// </summary>
    public void SaveAllTabs(bool strict = false)
     {
    try
    {
        if (UserSettingsClass.RestartPending) return;
        if (projectingPages)
        {
            if (strict) throw new InvalidOperationException("Cannot save while projecting tabs.");
            return;
        }
        SaveCurrentTabItems();
        var items = pageOrder.SelectMany(Members).Concat(removedWinX.Select(entry => entry.Item))
            .Distinct().ToList();
        int selectedIndex = CurrentPage == null ? -1 : pageOrder.IndexOf(CurrentPage);
        ProfileStore.Commit(() =>
        {
            UserSettingsClass.SaveItems(items);
            UserSettingsClass.SaveTabsWithItemList(pageOrder, items, _tabColors, selectedIndex);
        });
 }
   catch (Exception ex)
  {
 if (strict) throw;
 System.Diagnostics.Debug.WriteLine($"ERROR in SaveAllTabs: {ex.Message}\n{ex.StackTrace}");
  }
   }

        /// <summary>
   /// Load tabs from disk
        /// </summary>
   public void LoadSavedTabs(List<UserControl> allItems)
        {
            try
 {
   var tabsData = UserSettingsClass.LoadTabs();
       if (tabsData == null || tabsData.Tabs.Count == 0)
  {
 System.Diagnostics.Debug.WriteLine("No saved tabs found, using default tab");
         return;
 }

          // Clear existing tabs
  projectingPages = true;
  book = new() { ResumeLastPage = tabsData.ResumeLastPage, DirectoryVisible = !tabsData.DirectoryHidden, DirectoryBadgeHidden = tabsData.DirectoryBadgeHidden };
  removedWinX.Clear();
  winXPage = null;
  MainTabView.TabItems.Clear();
       _tabColors.Clear();

      // Distribute items to tabs
   var seen = new HashSet<string>(StringComparer.Ordinal);
   foreach (var savedTab in tabsData.Tabs)
   {
       if (string.IsNullOrWhiteSpace(savedTab.Id) || !seen.Add(savedTab.Id))
       {
           do { savedTab.Id = Guid.NewGuid().ToString("N"); }
           while (!seen.Add(savedTab.Id));
       }
   }
   var tabItemsMap = UserSettingsClass.DistributeItemsToTabs(allItems, tabsData);

       // Create tabs from saved data
   for (int i = 0; i < tabsData.Tabs.Count; i++)
  {
    var tabData = tabsData.Tabs[i];
     var tab = new Microsoft.UI.Xaml.Controls.TabViewItem();
     SetPageId(tab, tabData.Id);
     if (tabData.Id == tabsData.HomeTabId && !IsWinXPage(tab)) book.Home = tab;
     book.SetBadge(tab, tabData.Badge, IsWinXPage(tab));
     if (IsWinXPage(tab))
     {
         winXPage = tab;
         foreach (var removed in tabData.Removed ?? new List<RemovedItemData>())
             if (removed.Index >= 0 && removed.Index < allItems.Count && allItems[removed.Index] != null)
                 removedWinX.Add(new(allItems[removed.Index], removed.Before, removed.After));
     }
     SetPageLaunchBehavior(tab, tabData.HideAfterLaunch);
     if (tabData.Positions != null) boards.GetValue(tab, _ => new()).Load(tabData.Positions);
     if (tabData.View != null) tabViews.Add(tab, tabData.View.Normalize());
        
  // Set tab header
            tab.Header = tabsData.GetTabName(i, LocalizationManager.GetCurrentLanguage(),
                LocalizationManager.GetString("DefaultTabName"));

   // Don't set icon initially - will be set if tab has a color

   // Set tab color - this will set the colored circle icon
  if (!string.IsNullOrEmpty(tabData.Color) && tabData.Color != "#00000000")
 {
         try
  {
 var colorStr = tabData.Color.TrimStart('#');
byte a = Convert.ToByte(colorStr.Substring(0, 2), 16);
    byte r = Convert.ToByte(colorStr.Substring(2, 2), 16);
  byte g = Convert.ToByte(colorStr.Substring(4, 2), 16);
 byte b = Convert.ToByte(colorStr.Substring(6, 2), 16);
var color = Color.FromArgb(a, r, g, b);
    _tabColors[tab] = color;
     UpdateTabColorSeparator(tab, color);  // This will set the colored circle icon
  }
   catch
      {
     // Invalid color format, ignore
       }
     }

  // Set tab items
    if (tabItemsMap.ContainsKey(tabData.Id))
   {
 tab.Tag = tabItemsMap[tabData.Id];
  }
   else
  {
  tab.Tag = new List<UserControl>();
       }

  // Add context menu
     if (tabData.Locked) lockedTabs.Add(tab, new object());
     AttachTabContextMenu(tab);

      // Add tab to TabView
 pageOrder.Add(tab);
 if (tabData.Hidden) book.Hidden.Add(tab);
   }
   var preferred = pageOrder.FirstOrDefault(tab => PageId(tab) == tabsData.SelectedTabId);
   if (preferred == null && tabsData.SelectedTabIndex >= 0 && tabsData.SelectedTabIndex < pageOrder.Count)
       preferred = pageOrder[tabsData.SelectedTabIndex];
   book.Select(preferred, tabsData.DirectorySelected);
   ProjectPages();

     System.Diagnostics.Debug.WriteLine($"Loaded {tabsData.Tabs.Count} tabs");
       }
   catch (Exception ex)
     {
        System.Diagnostics.Debug.WriteLine($"Error loading tabs: {ex}");
 projectingPages = false;
 pageOrder.Clear();
 removedWinX.Clear();
 winXPage = null;
 MainTabView.TabItems.Clear();
 // Fall back to default tab
    InitializeTabs();
    }
    finally { projectingPages = false; }
   }
    }
}
