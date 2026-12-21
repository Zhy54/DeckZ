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
            // Create default tab
      var defaultTab = new Microsoft.UI.Xaml.Controls.TabViewItem();
        defaultTab.Header = LocalizationManager.GetString("DefaultTabName");

      // Initialize Tag with empty list
defaultTab.Tag = new List<UserControl>();
      
   // Add context menu to tab
  AttachTabContextMenu(defaultTab);
   
   MainTabView.TabItems.Add(defaultTab);
  MainTabView.SelectedItem = defaultTab;
        
 // Set as previous tab
  _previousTab = defaultTab;
        }

/// <summary>
        /// Handle adding a new tab
  /// </summary>
private void MainTabView_AddTabButtonClick(Microsoft.UI.Xaml.Controls.TabView sender, object args)
      {
            if (Editing) return;
     // Save current tab items before creating new tab
   SaveCurrentTabItems();
  
    // Create new tab
 var newTab = new Microsoft.UI.Xaml.Controls.TabViewItem();
 newTab.Header = LocalizationManager.GetString("NewTabName", MainTabView.TabItems.Count + 1);

  // Initialize Tag with empty list
  newTab.Tag = new List<UserControl>();

// Add context menu to tab
  AttachTabContextMenu(newTab);
   
    // Add to TabView
   MainTabView.TabItems.Add(newTab);
   SelectTab(newTab);

        // Clear items for new tab (already empty, but for consistency)
   ItemsGridView.Items.Clear();

        // Persist the new tab list immediately - previously tabs were only written to disk on
        // a clean app exit, so a crash, force-kill, or minimize-to-tray-then-relaunch (a second
        // instance reading the stale tabs.json) would make newly created tabs appear to vanish.
        SaveAllTabs();
     }

        /// <summary>
        /// Attach context menu to a tab
        /// </summary>
        private void AttachTabContextMenu(Microsoft.UI.Xaml.Controls.TabViewItem tab)
        {
            WireTab(tab);
            tab.ContextFlyout = CreateTabMenu(tab);
            tab.IsClosable = !Editing && !Locked(tab);
        }

        MenuFlyout CreateTabMenu(TabViewItem tab)
        {
            var contextMenu = new MenuFlyout();
            
 // Rename menu item
     var renameItem = new MenuFlyoutItem
 {
   Text = LocalizationManager.GetString("TabRename"),
      Icon = new SymbolIcon(Symbol.Rename)
  };
   renameItem.Click += (s, e) => RenameTab_Click(tab);
  contextMenu.Items.Add(renameItem);
      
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

            var toggle = new MenuFlyoutItem();
            toggle.Click += (_, _) => ToggleTabLock(tab);
            contextMenu.Items.Add(toggle);
            contextMenu.Items.Add(new MenuFlyoutSeparator());
            
 // Delete menu item
   var deleteItem = new MenuFlyoutItem
     {
           Text = LocalizationManager.GetString(IsWinXPage(tab) ? "WinXHide" : "TabDelete"),
       Icon = new SymbolIcon(Symbol.Delete)
       };
     deleteItem.Click += (s, e) => DeleteTab_Click(tab);
         contextMenu.Items.Add(deleteItem);
     
            void Refresh()
            {
                toggle.Text = LocalizationManager.GetString(Locked(tab) ? "TabUnlock" : "TabLock");
                toggle.Icon = new FontIcon { Glyph = Locked(tab) ? "\uE785" : "\uE72E" };
                renameItem.IsEnabled = colorItem.IsEnabled = toggle.IsEnabled = !Editing;
                deleteItem.IsEnabled = !Editing && !Locked(tab);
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
 PaintTabs();

            // Persist immediately - see the comment in MainTabView_AddTabButtonClick
            SaveAllTabs();
        }
        }

        /// <summary>
        /// Handle tab delete
        /// </summary>
      private async void DeleteTab_Click(Microsoft.UI.Xaml.Controls.TabViewItem tab)
     {
            if (IsWinXPage(tab) && !Editing && !Locked(tab)) { SetWinXVisible(false); return; }
            if (Editing || Locked(tab)) return;
     // Don't allow deleting the last tab
    if (MainTabView.TabItems.Count <= 1)
  {
 var errorDialog = new ContentDialog
 {
      Title = LocalizationManager.GetString("TabCannotDeleteTitle"),
       Content = LocalizationManager.GetString("TabCannotDeleteMessage"),
            CloseButtonText = LocalizationManager.GetString("ButtonOK"),
       XamlRoot = this.Content.XamlRoot
          };
    await errorDialog.ShowAsync();
        return;
    }
    
      // Count items in the tab
 int itemCount = 0;
        if (tab.Tag is List<UserControl> items)
 {
     itemCount = items.Count;
   }
    else if (ReferenceEquals(tab, MainTabView.SelectedItem))
{
    // If this is the current tab, count from ItemsGridView
  itemCount = ItemsGridView.Items.Count;
    }
    
   // Show confirmation dialog
      string message = itemCount > 0
         ? LocalizationManager.GetString("TabDeleteWithItemsMessage", itemCount)
       : LocalizationManager.GetString("TabDeleteMessage");
     
    var confirmDialog = new ContentDialog
      {
  Title = LocalizationManager.GetString("TabDeleteTitle"),
     Content = message,
  PrimaryButtonText = LocalizationManager.GetString("ButtonDelete"),
        CloseButtonText = LocalizationManager.GetString("ButtonCancel"),
 DefaultButton = ContentDialogButton.Close,
       XamlRoot = this.Content.XamlRoot
  };
     
  var result = await confirmDialog.ShowAsync();
   
      if (result == ContentDialogResult.Primary)
    {
// If deleting current tab, save it first
    if (ReferenceEquals(tab, MainTabView.SelectedItem))
      {
  SaveCurrentTabItems();
 }
    
      // Remove tab color from dictionary
if (_tabColors.ContainsKey(tab))
     {
     _tabColors.Remove(tab);
      }
   
           // Remove the tab
   pageOrder.Remove(tab);
   MainTabView.TabItems.Remove(tab);
            QueueRows();
      
      if (MainTabView.TabItems.Count == 0)
 {
     InitializeTabs();
     pageOrder.Add(Pages[0]);
 }
 projectingPages = false;
 // Update previous tab reference
   if (MainTabView.SelectedItem is Microsoft.UI.Xaml.Controls.TabViewItem selectedTab)
   {
    _previousTab = selectedTab;
   
   // Restore selected tab's color
           if (_tabColors.ContainsKey(selectedTab))
{
          UpdateTabColorSeparator(selectedTab, _tabColors[selectedTab]);
       }
     }

            // Persist immediately - see the comment in MainTabView_AddTabButtonClick
            SaveAllTabs();
       }
   }

        /// <summary>
        /// Handle tab selection changed
        /// </summary>
        private void MainTabView_SelectionChanged(object sender, Microsoft.UI.Xaml.Controls.SelectionChangedEventArgs e)
      {
          HandleSelectedTab();
      }

        private void SelectTab(Microsoft.UI.Xaml.Controls.TabViewItem page)
        {
            MainTabView.SelectedItem = page;
            HandleSelectedTab();
        }

        private void HandleSelectedTab()
        {
      if (projectingPages || CurrentPage == null || CurrentPage == _previousTab) return;
      // Save items from the PREVIOUS tab (before selection changed)
 if (_previousTab != null)
    {
  var items = new List<UserControl>();
  foreach (var item in ItemsGridView.Items)
   {
      if (item is UserControl control)
      {
     items.Add(control);
    }
}
       _previousTab.Tag = items;
     
      // Restore previous tab's color if it had one
if (_tabColors.ContainsKey(_previousTab))
      {
     UpdateTabColorSeparator(_previousTab, _tabColors[_previousTab]);
       }
    }
 
     // Update previous tab reference
     if (MainTabView.SelectedItem is Microsoft.UI.Xaml.Controls.TabViewItem newTab)
          {
     _previousTab = newTab;
  
       // Restore newly selected tab's color if it has one (full brightness)
      if (_tabColors.ContainsKey(newTab))
       {
        UpdateTabColorSeparator(newTab, _tabColors[newTab]);
    }
      }
      
 PaintTabs();
 ApplyTabLock();
 // Load items for newly selected tab
        LoadCurrentTabItems();
        }
        /// <summary>
        /// Handle tab close request
        /// </summary>
     private async void MainTabView_TabCloseRequested(Microsoft.UI.Xaml.Controls.TabView sender, Microsoft.UI.Xaml.Controls.TabViewTabCloseRequestedEventArgs args)
     {
            if (IsWinXPage(args.Tab) && !Editing && !Locked(args.Tab)) { SetWinXVisible(false); return; }
            if (Editing || Locked(args.Tab)) return;
   // Don't allow closing the last tab
 if (MainTabView.TabItems.Count <= 1)
    {
     var errorDialog = new ContentDialog
  {
 Title = LocalizationManager.GetString("TabCannotDeleteTitle"),
       Content = LocalizationManager.GetString("TabCannotDeleteMessage"),
      CloseButtonText = LocalizationManager.GetString("ButtonOK"),
       XamlRoot = this.Content.XamlRoot
  };
   await errorDialog.ShowAsync();
  return;
     }
    
       // Count items in the tab
 int itemCount = 0;
        if (args.Tab.Tag is List<UserControl> items)
            {
     itemCount = items.Count;
   }
    else if (ReferenceEquals(args.Tab, MainTabView.SelectedItem))
{
    // If this is the current tab, count from ItemsGridView
  itemCount = ItemsGridView.Items.Count;
    }
 
      // Show confirmation dialog
  string message = itemCount > 0
  ? LocalizationManager.GetString("TabDeleteWithItemsMessage", itemCount)
       : LocalizationManager.GetString("TabDeleteMessage");
    
          var confirmDialog = new ContentDialog
         {
  Title = LocalizationManager.GetString("TabDeleteTitle"),
     Content = message,
  PrimaryButtonText = LocalizationManager.GetString("ButtonDelete"),
        CloseButtonText = LocalizationManager.GetString("ButtonCancel"),
 DefaultButton = ContentDialogButton.Close,
  XamlRoot = this.Content.XamlRoot
  };
      
     var result = await confirmDialog.ShowAsync();
   
  if (result != ContentDialogResult.Primary)
         {
   // User cancelled
     return;
   }
  
         // Save current tab before closing
          SaveCurrentTabItems();

         // Remove tab color from dictionary
    if (_tabColors.ContainsKey(args.Tab))
       {
     _tabColors.Remove(args.Tab);
          }

         // Remove the tab
            pageOrder.Remove(args.Tab);
            MainTabView.TabItems.Remove(args.Tab);
            QueueRows();

 // Update previous tab reference
  if (MainTabView.SelectedItem is Microsoft.UI.Xaml.Controls.TabViewItem selectedTab)
          {
    _previousTab = selectedTab;
        
// Restore selected tab's color
 if (_tabColors.ContainsKey(selectedTab))
    {
    UpdateTabColorSeparator(selectedTab, _tabColors[selectedTab]);
      }
  }

            // Persist immediately - see the comment in MainTabView_AddTabButtonClick
            SaveAllTabs();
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
       if (showingList || CurrentView.IsList) ApplyGridAlignment();
            
    if (MainTabView.SelectedItem is Microsoft.UI.Xaml.Controls.TabViewItem currentTab)
            {
 if (currentTab.Tag is List<UserControl> items)
   {
       foreach (var item in items)
    {
  if (item is GridViewTile tile)
     {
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
        SynchronizePageOrder();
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
  pageOrder.Clear();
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
     if (IsWinXPage(tab))
     {
         winXPage = tab;
         foreach (var removed in tabData.Removed ?? new List<RemovedItemData>())
             if (removed.Index >= 0 && removed.Index < allItems.Count && allItems[removed.Index] != null)
                 removedWinX.Add(new(allItems[removed.Index], removed.Before, removed.After));
     }
     SetPageLaunchBehavior(tab, tabData.HideAfterLaunch);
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
 if (!IsWinXPage(tab) || !tabData.Hidden) MainTabView.TabItems.Add(tab);
    }

 // Saved indices refer to the complete order, including a hidden Win+X.
   var preferred = Pages.FirstOrDefault(tab => PageId(tab) == tabsData.SelectedTabId);
   if (preferred == null && tabsData.SelectedTabIndex >= 0 && tabsData.SelectedTabIndex < pageOrder.Count)
   {
       var indexed = pageOrder[tabsData.SelectedTabIndex];
       if (Pages.Contains(indexed)) preferred = indexed;
   }
   if (Pages.Length == 0) InitializeTabs();
   MainTabView.SelectedItem = preferred ?? Pages.FirstOrDefault();

 // Update previous tab reference
     _previousTab = MainTabView.SelectedItem as Microsoft.UI.Xaml.Controls.TabViewItem;

    // Load items for selected tab
    LoadCurrentTabItems();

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
