using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Diagnostics;
using System.Xml;
using System.Text.Json.Serialization;
using DeckZ.Controls.GridViewItems;
using Windows.Storage;
using System.Threading.Tasks;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Controls;
using System.Runtime.CompilerServices;

namespace DeckZ.Classes
{
    /// <summary>
    /// Class to store variables to read/write user settings to a json file
    /// </summary>
    public class UserSettingsJson
    {
        // Intialise this class with default values, in case some values dont exist in userSettings.json
        public string headerText { get; set; } = "My files, folders, and websites";
        public double gridScale { get; set; } = 1.0f;
        public double tileWidth { get; set; } = 120;
        public double labelSize { get; set; } = 12;
        public string labelFont { get; set; } = "";
        public bool useFullscreen { get; set; } = false;
        public string gridPosition { get; set; } = "Left";
        
        // System tray settings
        public bool minimizeToTray { get; set; } = true;
        public bool startWithWindows { get; set; } = false;
        public string globalHotkey { get; set; } = "Ctrl+Space";

        // Window settings
        public bool? minimizeOnItemLaunch { get; set; }
        public bool keepInTaskbar { get; set; }
        public bool alwaysOnTop { get; set; } = false;
        
        // Localization settings
        public string language { get; set; } = "";
    }

    /// <summary>
    /// Class to store variables to read/write a GridViewTile to a json file
    /// </summary>
    public class GridViewTileJson
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string instanceId { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string presetId { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string systemAction { get; set; }
        public string itemId { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool allowUnavailableTarget { get; set; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? hideAfterLaunch { get; set; }
      public string executingPath { get; set; } = "";
   public string executingArguments { get; set; } = "";
        public string description { get; set; } = "";
     public string displayText { get; set; } = "";
  public string link { get; set; } = "";  // NEW: Actual link (path/URL)
     public string customImagePath { get; set; } = "";
        public bool isLinkedFolder { get; set; } = false;
    }

    /// <summary>
    /// Class to store variables to read/write a GridViewTileGroup to a json file
    /// </summary>
    public class GridViewTileGroupJson
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string instanceId { get; set; }
        public string displayText { get; set; }
    }

    /// <summary>
    /// To be used for json source generation
    /// </summary>
    [JsonSourceGenerationOptions(WriteIndented = true)]
    [JsonSerializable(typeof(UserSettingsJson))]
    [JsonSerializable(typeof(GridViewTileJson))]
    [JsonSerializable(typeof(GridViewTileGroupJson))]
    [JsonSerializable(typeof(TabsData))]
    [JsonSerializable(typeof(TabData))]
    internal partial class SourceGenerationContext : JsonSerializerContext
    {
    }
    

    /// <summary>
    /// Class that handles all methods and variables relating to storing and retrieving user settings
    /// </summary>
    public static class UserSettingsClass
    {
        // USER SETTINGS VARIABLES
        ///<summary>
        /// Variable which stores what is displayed on the text beside the "add" buttons in MainWindow.xaml
        ///</summary>
        public static string HeaderText = "My files, folders, and websites";

        ///<summary>
        /// Variable which stores how large the controls are rendered in the GridView in MainWindow.xaml
        ///</summary>
        internal static bool RestartPending { get; private set; }
        public static double GridScale = 1.0f;
        public static double TileWidth = 120;
        public static double LabelSize = 12;
        public static string LabelFont = "";
        public static double ScaledTileWidth => TileWidth * Math.Sqrt(GridScale);

        /// <summary>
        /// Variable which stores whether DeckZ should be in fullscreen
        /// </summary>
        public static bool UseFullscreen = false;

        /// <summary>
        /// Variable which stores which position the app grid is in
        /// Valid values are "Left" or "Center"
        /// </summary>
        public static string GridPosition = "Left";

        // System Tray Settings
        /// <summary>
        /// Variable which stores whether to minimize to tray instead of closing
        /// </summary>
        public static bool MinimizeToTray = true;

        public static bool MinimizeOnItemLaunch = true;
        public static bool KeepInTaskbar = false;

        /// <summary>
        /// Variable which stores whether to start with Windows
        /// </summary>
        public static bool StartWithWindows = false;

        /// <summary>
        /// Variable which stores the global hotkey combination
        /// </summary>
        public static string GlobalHotkey = "Ctrl+Space";
      
        /// <summary>
     /// Variable which stores whether window should always be on top
    /// </summary>
   public static bool AlwaysOnTop = false;
     
        /// <summary>
    /// Variable which stores the preferred language code (e.g., "en-US", "ko-KR", "ja-JP")
 /// </summary>
        public static string Language = "";

        // DIRECTORIES
        /// <summary>
        /// Root directory where user data for DeckZ is stored.
        /// This must be a stable per-user location (%LOCALAPPDATA%) rather than a folder next to the
        /// executable: exe-relative paths (AppDomain.CurrentDomain.BaseDirectory) live inside the build/publish
        /// output directory, which gets wiped on every rebuild, "Clean", or reinstall - causing all saved
        /// settings, items and tabs to appear to reset.
        /// </summary>
        public static string SettingsDir = Path.Combine(ProfileLocation.Current.Root, "UserCache");

        /// <summary>
        /// Directory where the items added to DeckZ are stored
        /// </summary>
        public static string DataDir = Path.Combine(SettingsDir, "Files");

        /// <summary>
        /// Variable which stores items that could not be added to DeckZ as their file paths no longer exist
        /// </summary>
        public static List<string> ErrorPaths = new List<string>();


        // HELPER METHODS
        /// <summary>
        /// Determines if a given path belongs to that of a file or folder
        /// </summary>
        /// <param name="path">Path of file/folder</param>
        /// <returns>Returns true if path is a folder, false otherwise</returns>
        /// <exception cref="ArgumentNullException">Thrown when no path argument is input.</exception>
        private static bool IsPathDirectory(string path)
        {
            if (path == null) throw new ArgumentNullException("path");
            path = path.Trim();

            if (Directory.Exists(path))
                return true;

            if (File.Exists(path))
                return false;

            // neither file nor directory exists. guess intention

            // if has trailing slash then it's a directory
            if (new[] { "\\", "/" }.Any(x => path.EndsWith(x)))
                return true; // ends with slash

            // if has extension then its a file; directory otherwise
            return string.IsNullOrWhiteSpace(Path.GetExtension(path));
        }

        // Public methods
        /// <summary>
        /// Method to create all of the directories that DeckZ will store user data in
        /// </summary>
        public static void CreateSettingsDirectories()
        {
            // Bring forward any data saved by older builds that stored it next to the executable
            if (ProfileLocation.Current.IsDefault) MigrateLegacyExeRelativeSettings();

            Directory.CreateDirectory(SettingsDir);
            ProfileStore.Recover();
            Directory.CreateDirectory(DataDir);
        }

        /// <summary>
        /// Older builds stored SettingsDir/DataDir next to the executable (AppDomain.CurrentDomain.BaseDirectory\UserCache),
        /// which is wiped by every rebuild/clean/reinstall. If such data exists next to the currently running
        /// executable and nothing has been migrated to the new stable location yet, copy it over so the user
        /// doesn't lose settings/items/tabs they already configured.
        /// </summary>
        private static void MigrateLegacyExeRelativeSettings()
        {
            try
            {
                string legacyDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "UserCache");

                if (!Directory.Exists(legacyDir))
                {
                    return;
                }

                // Migration already done (or user already has settings in the new location)
                if (File.Exists(Path.Combine(SettingsDir, "userSettings.json")))
                {
                    return;
                }

                Directory.CreateDirectory(SettingsDir);

                foreach (string file in Directory.GetFiles(legacyDir))
                {
                    string destFile = Path.Combine(SettingsDir, Path.GetFileName(file));
                    if (!File.Exists(destFile))
                    {
                        File.Copy(file, destFile);
                    }
                }

                string legacyDataDir = Path.Combine(legacyDir, "Files");
                if (Directory.Exists(legacyDataDir) && !Directory.Exists(DataDir))
                {
                    CopyDirectoryRecursive(legacyDataDir, DataDir);
                }
            }
            catch
            {
                // Best-effort migration only; if anything goes wrong just continue with whatever
                // is already present in the new SettingsDir/DataDir location
            }
        }

        /// <summary>
        /// Helper method to recursively copy a directory and its contents
        /// </summary>
        private static void CopyDirectoryRecursive(string sourceDir, string destDir)
        {
            Directory.CreateDirectory(destDir);

            foreach (string file in Directory.GetFiles(sourceDir))
            {
                File.Copy(file, Path.Combine(destDir, Path.GetFileName(file)), overwrite: false);
            }

            foreach (string subDir in Directory.GetDirectories(sourceDir))
            {
                CopyDirectoryRecursive(subDir, Path.Combine(destDir, Path.GetFileName(subDir)));
            }
        }

        /// <summary>
        /// Exports the current settings, saved items and tabs to a single zip file, so a user can move
        /// their data to another PC (or back it up) even though it now lives in a stable per-user
        /// location instead of a portable folder next to the executable. FaviconCache is intentionally
        /// excluded - it's just a regenerable cache, not user configuration.
        /// </summary>
        /// <param name="destinationZipPath">Path to the zip file to create</param>
        public static void ExportSettings(string destinationZipPath)
        {
            if (File.Exists(destinationZipPath))
            {
                File.Delete(destinationZipPath);
            }

            using ZipArchive archive = ZipFile.Open(destinationZipPath, ZipArchiveMode.Create);

            string library=Path.Combine(SettingsDir,"Icons");
            if(Directory.Exists(library))
                foreach(var image in Directory.GetFiles(library))
                    if(!image.EndsWith(".tmp"))archive.CreateEntryFromFile(image,"Icons/"+Path.GetFileName(image));
            foreach (string file in Directory.GetFiles(SettingsDir))
            {
                archive.CreateEntryFromFile(file, Path.GetFileName(file));
            }

            foreach (string file in Directory.GetFiles(DataDir, "*", SearchOption.AllDirectories))
            {
                string relativePath = Path.Combine("Files", Path.GetRelativePath(DataDir, file)).Replace('\\', '/');
                archive.CreateEntryFromFile(file, relativePath);
            }
        }

        /// <summary>
        /// Imports settings, saved items and tabs from a zip file previously created by ExportSettings,
        /// overwriting whatever is currently saved. The app must be restarted for the imported data to
        /// take effect, since settings/items/tabs are only read once at startup.
        /// </summary>
        /// <param name="sourceZipPath">Path to the zip file to import</param>
        public static void ImportSettings(string sourceZipPath)
        {
            using ZipArchive archive = ZipFile.OpenRead(sourceZipPath);

            if (!archive.Entries.Any(entry => entry.FullName == "userSettings.json"))
            {
                throw new InvalidDataException(LocalizationManager.GetString("Backup_InvalidFileMessage"));
            }

            // Stage the entire archive before touching the active profile.
            string staging = SettingsDir + ".import-" + Guid.NewGuid().ToString("N");
            string previous = SettingsDir + ".previous-" + Guid.NewGuid().ToString("N");
            try
            {
                archive.ExtractToDirectory(staging);
                Directory.CreateDirectory(Path.Combine(staging, "Files"));
                foreach (string path in Directory.EnumerateFiles(staging, "*.json", SearchOption.AllDirectories))
                {
                    using var document = JsonDocument.Parse(File.ReadAllText(path));
                }
                var settings = File.ReadAllText(Path.Combine(staging, "userSettings.json"));
                if (JsonSerializer.Deserialize(settings, SourceGenerationContext.Default.UserSettingsJson) == null)
                    throw new InvalidDataException(LocalizationManager.GetString("Backup_InvalidFileMessage"));

                if (Directory.Exists(SettingsDir)) Directory.Move(SettingsDir, previous);
                try
                {
                    Directory.Move(staging, SettingsDir);
                }
                catch
                {
                    if (Directory.Exists(previous)) Directory.Move(previous, SettingsDir);
                    throw;
                }
            }
            finally
            {
                if (Directory.Exists(staging)) Directory.Delete(staging, true);
            }
            RestartPending = true;
        }

        /// <summary>
        /// Method to write the settings to a json file to store user settings
        /// </summary>
     public static void WriteSettingsFile()
        {
            if (RestartPending) return;
       // Use the UserSettingsJson class to write a json file
      var userSettingsJson = new UserSettingsJson
            {
 headerText = HeaderText,
            gridScale = GridScale,
            tileWidth = TileWidth,
            labelSize = LabelSize,
            labelFont = LabelFont,
                useFullscreen = UseFullscreen,
      gridPosition = GridPosition,
                minimizeToTray = MinimizeToTray,
                minimizeOnItemLaunch = MinimizeOnItemLaunch,
                keepInTaskbar = KeepInTaskbar,
   startWithWindows = StartWithWindows,
           globalHotkey = GlobalHotkey,
         alwaysOnTop = AlwaysOnTop,
                language = Language
    };

        string settingsFilePath = Path.Combine(SettingsDir, "userSettings.json");
          string jsonString = JsonSerializer.Serialize(userSettingsJson!, SourceGenerationContext.Default.UserSettingsJson);
            File.WriteAllText(settingsFilePath, jsonString);
        }

        /// <summary>
        /// Method to try read user settings from a json file if it exists
   /// </summary>
    public static void TryReadSettingsFile()
        {
  string settingsFilePath = Path.Combine(SettingsDir, "userSettings.json");

    if (File.Exists(settingsFilePath))
      {
    string jsonString = File.ReadAllText(settingsFilePath);
 UserSettingsJson userSettingsJson = JsonSerializer.Deserialize<UserSettingsJson>(jsonString, SourceGenerationContext.Default.UserSettingsJson);

            // Assign variables
    HeaderText = userSettingsJson.headerText;
     GridScale = userSettingsJson.gridScale;
            TileWidth = Math.Clamp(userSettingsJson.tileWidth, 80, 240);
            LabelSize = Math.Clamp(userSettingsJson.labelSize, 10, 24);
            LabelFont = userSettingsJson.labelFont ?? "";
      UseFullscreen = userSettingsJson.useFullscreen;
 GridPosition = userSettingsJson.gridPosition;
  MinimizeToTray = userSettingsJson.minimizeToTray;
                MinimizeOnItemLaunch = userSettingsJson.minimizeOnItemLaunch ?? userSettingsJson.minimizeToTray;
                KeepInTaskbar = userSettingsJson.keepInTaskbar;
  StartWithWindows = userSettingsJson.startWithWindows;
   GlobalHotkey = userSettingsJson.globalHotkey;
       AlwaysOnTop = userSettingsJson.alwaysOnTop;
                Language = userSettingsJson.language ?? "";
    }
    }

   /// <summary>
        /// Get the saved language preference
   /// </summary>
      public static string GetLanguage()
        {
    return Language;
  }

  /// <summary>
 /// Set the language preference
    /// </summary>
  public static void SetLanguage(string languageCode)
        {
       Language = languageCode;
        }

        /// <summary>
        /// Method that checks whether there were any errors adding items to DeckZ
        /// </summary>
        /// <returns></returns>
        public static bool ErrorAddingItems()
        {
            return ErrorPaths.Count > 0;
        }

        // Helper methods for saving items
        /// <summary>
      /// Method that serialises a GridViewTile object to a Json file
        /// </summary>
        /// <param name="gridViewTile">GridViewTile to save</param>
   /// <param name="jsonFilePath">Path to save Json file at</param>
        private static void SerialiseGridViewTileToJson(GridViewTile gridViewTile, string jsonFilePath)
        {
 // Use the GridViewTileJson class to write a json file
      var gridViewTileJson = new GridViewTileJson
     {
          presetId = gridViewTile.PresetId,
          systemAction = gridViewTile.SystemAction,
          executingPath = gridViewTile.ExecutingPath,
          itemId = gridViewTile.ItemId,
          allowUnavailableTarget = gridViewTile.AllowUnavailableTarget,
     hideAfterLaunch = gridViewTile.HideAfterLaunch,
          executingArguments = gridViewTile.ExecutingArguments,
          description = gridViewTile.Description,
  displayText = gridViewTile.DisplayText,
     link = gridViewTile.Link ?? "", // NEW: Save Link property
     customImagePath = gridViewTile.CustomImagePath,
        isLinkedFolder = gridViewTile.IsLinkedFolder
       };

            string itemFilePath = Path.Combine(DataDir, jsonFilePath);
         string jsonString = JsonSerializer.Serialize(gridViewTileJson!, SourceGenerationContext.Default.GridViewTileJson);
  File.WriteAllText(itemFilePath, jsonString);
        }

        /// <summary>
        /// Method that serialises a GridViewTileGroup object to a Json file
        /// </summary>
        /// <param name="gridViewTileGroup">GridViewTileGroup to save</param>
        /// <param name="gridViewTileGroupDir">Path to the directory where files relating to the GridViewTileGroup will be stored</param>
        private static void SerialiseGridViewTileGroupToJson(GridViewTileGroup gridViewTileGroup, string gridViewTileGroupDir)
        {
            // Use the GridViewTileGroupJson class to write a json file
            // Save details about the GridViewTileGroup in a props.json file
            var gridViewTileGroupJson = new GridViewTileGroupJson
            {
                instanceId = WinXItemIdentity.Read(gridViewTileGroup),
                displayText = gridViewTileGroup.DisplayText,

            };

            string grpJsonFilePath = Path.Combine(gridViewTileGroupDir, "props.json");
            string grpJsonString = JsonSerializer.Serialize(gridViewTileGroupJson!, SourceGenerationContext.Default.GridViewTileGroupJson);
            File.WriteAllText(grpJsonFilePath, grpJsonString);

            // Next, iterate through the items in the GridViewTileGroup, and save the GridViewItems inside to json files
            int localFilename = 0;
            foreach (GridViewTile gridViewTile in gridViewTileGroup.Items)
            {
                SerialiseGridViewTileToJson(gridViewTile, Path.Combine(gridViewTileGroupDir, localFilename.ToString() + ".json"));
                localFilename += 1;
            }
        }

        /// <summary>
        /// Method to write the items in DeckZ to disk
        /// </summary>
        /// <param name="gridViewItems">GridView.Items property</param>
        public static void SaveItems(ItemCollection gridViewItems)
{
            if (RestartPending) return;
    var itemsList = new List<UserControl>();
    foreach (var item in gridViewItems)
    {
if (item is UserControl control)
{
      itemsList.Add(control);
   }
    }
  SaveItems(itemsList);
        }

        /// <summary>
  /// Method to write the items in DeckZ to disk
   /// </summary>
  /// <param name="items">List of UserControl items</param>
  public static void SaveItems(List<UserControl> items)
   {
            if (RestartPending) return;
      try
            {
     System.Diagnostics.Debug.WriteLine($"DEBUG SaveItems: Saving {items.Count} items");

  // Clear the DataDir
      System.IO.DirectoryInfo di = new DirectoryInfo(DataDir);

      foreach (FileInfo file in di.GetFiles())
     {
     file.Delete();
   }
     foreach (DirectoryInfo dir in di.GetDirectories())
    {
      dir.Delete(true);
            }

       int globalFilename = 0;

     // Start saving the items in the GridView
            // Name each file 1.json, 2.json in order for each GridViewTile
      // For a GridViewTileGroup, create a folder
      foreach (UserControl userControl in items)
        {
       if (userControl is GridViewTile)
       {
    GridViewTile gridViewTile = userControl as GridViewTile;
       SerialiseGridViewTileToJson(gridViewTile, globalFilename.ToString() + ".json");
System.Diagnostics.Debug.WriteLine($"  Saved item {globalFilename}: {gridViewTile.DisplayText}");
        }
    else if (userControl is GridViewTileGroup)
     {
     GridViewTileGroup gridViewTileGroup = userControl as GridViewTileGroup;
          string tileGroupDir = Path.Combine(DataDir, globalFilename.ToString());
     Directory.CreateDirectory(tileGroupDir);

        SerialiseGridViewTileGroupToJson(gridViewTileGroup, tileGroupDir);
System.Diagnostics.Debug.WriteLine($"  Saved group {globalFilename}: {gridViewTileGroup.DisplayText} ({gridViewTileGroup.Items.Count} items)");
       }

         globalFilename += 1;
   }
   
  System.Diagnostics.Debug.WriteLine($"DEBUG SaveItems: Successfully saved {globalFilename} items/groups");
  }
  catch (Exception ex)
   {
    System.Diagnostics.Debug.WriteLine($"ERROR SaveItems: {ex.Message}\n{ex.StackTrace}");
    throw;
  }
        }

        /// <summary>
  /// Method to save tabs information to a JSON file
  /// </summary>
        /// <param name="tabs">List of TabViewItem objects</param>
        /// <param name="allItems">All items that should be indexed</param>
   /// <param name="tabColors">Dictionary of tab colors</param>
        /// <param name="selectedTabIndex">Currently selected tab index</param>
     public static void SaveTabs(
    System.Collections.IList tabs,
  ItemCollection allItems,
  Dictionary<Microsoft.UI.Xaml.Controls.TabViewItem, Windows.UI.Color> tabColors,
      int selectedTabIndex)
      {
  // Convert WinRT collection to standard list
     var tabsList = new List<Microsoft.UI.Xaml.Controls.TabViewItem>();
   for (int i = 0; i < tabs.Count; i++)
 {
     if (tabs[i] is Microsoft.UI.Xaml.Controls.TabViewItem tab)
          {
          tabsList.Add(tab);
     }
  }
  
   var itemsList = new List<UserControl>();
   foreach (var item in allItems)
  {
    if (item is UserControl control)
     {
     itemsList.Add(control);
}
 }
 SaveTabsWithItemList(tabsList, itemsList, tabColors, selectedTabIndex);
 }

      /// <summary>
  /// Method to save tabs information to a JSON file (with List<UserControl>)
  /// </summary>
        public static void SaveTabsWithItemList(
  List<Microsoft.UI.Xaml.Controls.TabViewItem> tabs,  // ? Changed from IList
   List<UserControl> allItems,
  Dictionary<Microsoft.UI.Xaml.Controls.TabViewItem, Windows.UI.Color> tabColors,
      int selectedTabIndex)
      {
            if (RestartPending) return;
      try
  {
     System.Diagnostics.Debug.WriteLine("DEBUG SaveTabsWithItemList START");
        var tabsData = new TabsData
  {
            HomeTabId = DeckZ.App.MainWindow.HomeId,
            DirectoryBadgeHidden = DeckZ.App.MainWindow.DirectoryBadgeHidden,
            DirectoryHidden = !DeckZ.App.MainWindow.DirectoryVisible,
            DirectorySelected = DeckZ.App.MainWindow.DirectorySelected,
            SelectedTabIndex = selectedTabIndex,
            SelectedTabId = selectedTabIndex >= 0 && selectedTabIndex < tabs.Count
                ? DeckZ.MainWindow.PageId(tabs[selectedTabIndex]) : null,
            TabNamesVersion = 1
         };

    System.Diagnostics.Debug.WriteLine($"Total items for indexing: {allItems.Count}");

  // Save each tab
  for (int tabIndex = 0; tabIndex < tabs.Count; tabIndex++)
   {
  var tab = tabs[tabIndex];  // ? Direct access, no casting needed

  var tabData = new TabData
  {
 Id = DeckZ.MainWindow.PageId(tab),
      Badge = DeckZ.App.MainWindow.BadgeFor(tab),
      Hidden = DeckZ.App.MainWindow.IsPageHidden(tab),
      Removed = DeckZ.App.MainWindow.GetRemovedItemData(tab, allItems),
      Name = tab.Header?.ToString() ?? $"Tab {tabIndex + 1}",
Locked = DeckZ.MainWindow.Locked(tab),
HideAfterLaunch = DeckZ.MainWindow.PageLaunchBehavior(tab),
      View = DeckZ.MainWindow.SavedView(tab),
      Positions = DeckZ.MainWindow.SaveBoard(tab),
IsSelected = tabIndex == selectedTabIndex
   };

   // Get icon symbol
          if (tab.IconSource is Microsoft.UI.Xaml.Controls.SymbolIconSource symbolIcon)
 {
tabData.Icon = symbolIcon.Symbol.ToString();
        }

    // Get tab color
        if (tabColors.ContainsKey(tab))
      {
     var color = tabColors[tab];
          tabData.Color = $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";
 }

 // Get items in this tab
   if (tab.Tag is List<UserControl> tabItems)
      {
   System.Diagnostics.Debug.WriteLine($"Tab '{tabData.Name}' has {tabItems.Count} items");
      
foreach (var item in tabItems)
      {
int itemIndex = allItems.IndexOf(item);
       if (itemIndex >= 0)
   {
  // Add "/" suffix for groups
 string indexStr = item is GridViewTileGroup ? $"{itemIndex}/" : itemIndex.ToString();
  tabData.ItemIndices.Add(indexStr);
   }
   else
    {
  System.Diagnostics.Debug.WriteLine($"  WARNING: Item not found in allItems!");
      }
   }
  }
   else
  {
  System.Diagnostics.Debug.WriteLine($"Tab '{tabData.Name}' has no items (Tag is null or not a list)");
  }

 tabsData.Tabs.Add(tabData);
    }

  // Write to file
        string tabsFilePath = Path.Combine(SettingsDir, "tabs.json");
     string jsonString = JsonSerializer.Serialize(tabsData, SourceGenerationContext.Default.TabsData);
    File.WriteAllText(tabsFilePath, jsonString);
 
 System.Diagnostics.Debug.WriteLine($"Successfully wrote tabs.json to {tabsFilePath}");
   }
 catch (Exception ex)
    {
  System.Diagnostics.Debug.WriteLine($"ERROR SaveTabsWithItemList: {ex.Message}\n{ex.StackTrace}");
    throw;
     }
 }

      /// <summary>
        /// Method to load tabs information from a JSON file
        /// </summary>
        /// <returns>TabsData object, or null if file doesn't exist</returns>
        public static TabsData LoadTabs()
      {
       try
     {
         string tabsFilePath = Path.Combine(SettingsDir, "tabs.json");

  if (!File.Exists(tabsFilePath))
    {
        System.Diagnostics.Debug.WriteLine("tabs.json not found");
   return null;
         }

      string jsonString = File.ReadAllText(tabsFilePath);
       System.Diagnostics.Debug.WriteLine($"DEBUG LoadTabs: Read tabs.json:\n{jsonString}");
     
                var tabsData = JsonSerializer.Deserialize<TabsData>(jsonString, SourceGenerationContext.Default.TabsData);
 System.Diagnostics.Debug.WriteLine($"DEBUG LoadTabs: Loaded {tabsData?.Tabs.Count ?? 0} tabs");
    
      return tabsData;
        }
      catch (Exception ex)
     {
         System.Diagnostics.Debug.WriteLine($"ERROR LoadTabs: {ex.Message}\n{ex.StackTrace}");
        return null;
 }
        }

 /// <summary>
        /// Method to distribute items into tabs based on saved tab data
        /// </summary>
  /// <param name="allItems">All loaded items</param>
/// <param name="tabsData">Saved tabs data</param>
        /// <returns>Dictionary mapping tab IDs to their items</returns>
        public static Dictionary<string, List<UserControl>> DistributeItemsToTabs(
     List<UserControl> allItems,
      TabsData tabsData)
        {
  var tabItemsMap = new Dictionary<string, List<UserControl>>();

       foreach (var tabData in tabsData.Tabs)
         {
var tabItems = new List<UserControl>();

   foreach (var indexStr in tabData.ItemIndices)
      {
        // Remove "/" suffix if present
string cleanIndexStr = indexStr.TrimEnd('/');
           
       if (int.TryParse(cleanIndexStr, out int itemIndex))
      {
       if (itemIndex >= 0 && itemIndex < allItems.Count && allItems[itemIndex] != null)
   {
      tabItems.Add(allItems[itemIndex]);
                }
   }
                }

            tabItemsMap[tabData.Id] = tabItems;
    System.Diagnostics.Debug.WriteLine($"Distributed {tabItems.Count} items to tab '{tabData.Name}'");
  }

          return tabItemsMap;
        }

        // Helper methods for loading items

     /// <summary>
        /// Create a GridViewTile object from a Json file
/// </summary>
        /// <param name="jsonFile">Path to Json file</param>
 /// <returns>GridViewTile</returns>
    private async static Task<GridViewTile> DeserialiseJsonToGridViewTile(string jsonFile)
    {
  // Deserialise the json
      string jsonString = File.ReadAllText(jsonFile);
         GridViewTileJson gridViewTileJson = JsonSerializer.Deserialize<GridViewTileJson>(jsonString, SourceGenerationContext.Default.GridViewTileJson);

          // Create a new GridViewTile
 GridViewTile gridViewTile = new GridViewTile();
       gridViewTile.PresetId = gridViewTileJson.presetId;
       gridViewTile.SystemAction = gridViewTileJson.systemAction;
       var persistedId = gridViewTileJson.itemId ?? gridViewTileJson.instanceId;
       if (Guid.TryParse(persistedId, out var id) && id != Guid.Empty) gridViewTile.ItemId = persistedId;
       gridViewTile.HideAfterLaunch = gridViewTileJson.hideAfterLaunch;
       gridViewTile.AllowUnavailableTarget = gridViewTileJson.allowUnavailableTarget || gridViewTileJson.instanceId != null;
       if (gridViewTile.PresetId == "Search" && gridViewTileJson.executingPath == "search-ms:")
           gridViewTile.SystemAction = "SearchPanel";
       gridViewTile.ExecutingPath = gridViewTileJson.executingPath;
     gridViewTile.ExecutingArguments = gridViewTileJson.executingArguments;
            gridViewTile.Description = gridViewTileJson.description;
     gridViewTile.DisplayText = gridViewTileJson.displayText;
            gridViewTile.Link = gridViewTileJson.link ?? "";  // NEW: Load Link property
            gridViewTile.IsLinkedFolder = gridViewTileJson.isLinkedFolder;
     gridViewTile.Size = GridScale;

            // Depending on if a custom icon is used, we need to retrieve the icon in different ways
       if (!string.IsNullOrEmpty(gridViewTileJson.customImagePath))
       {
           var localIcon = Path.Combine(SettingsDir,"Icons",Path.GetFileName(gridViewTileJson.customImagePath));
           if(File.Exists(localIcon)) gridViewTileJson.customImagePath=localIcon;
       }
       if (gridViewTileJson.customImagePath != "" && File.Exists(gridViewTileJson.customImagePath))
            {
    // Load the custom image in GridViewTile
      BitmapImage image = new BitmapImage();
     image.UriSource = new Uri(gridViewTileJson.customImagePath, UriKind.Absolute);
      gridViewTile.CustomImagePath = gridViewTileJson.customImagePath;
          gridViewTile.ImageSource = image;
     }
     else if (gridViewTile.PresetId != null)
     {
         WinXCommands.UseDefaultImage(gridViewTile);
     }
      // Manually retrieve the icon depending on if its a website, folder, or file
    else if (gridViewTileJson.executingPath.StartsWith("https://") || gridViewTileJson.executingPath.StartsWith("http://"))
     {
     // Website
     gridViewTile.ImageSource = IconHelpers.GetWebsiteIcon(gridViewTileJson.executingPath);
 }
 else if (IsPathDirectory(gridViewTileJson.executingPath) && Path.Exists(gridViewTileJson.executingPath))
{
  // Folder
    BitmapImage folderIcon = await IconHelpers.GetFolderIcon(gridViewTileJson.executingPath);
 gridViewTile.ImageSource = folderIcon;
    }
            else if (!IsPathDirectory(gridViewTileJson.executingPath) && Path.Exists(gridViewTileJson.executingPath))
    {
    // File
        gridViewTile.ImageSource = await IconHelpers.GetFileIcon(gridViewTileJson.executingPath);
      }
          else if (!Path.Exists(gridViewTileJson.executingPath) && gridViewTileJson.isLinkedFolder == false)
{
  // Shell targets, and user-edited preset and recovery targets, may be unavailable.
       if (gridViewTile.PresetId != null || gridViewTile.SystemAction != null ||
           gridViewTile.AllowUnavailableTarget)
       {
           WinXCommands.UseDefaultImage(gridViewTile);
           return gridViewTile;
       }
  // Not a website, not part of a linked folder, and path doesn't exist
       ErrorPaths.Add(gridViewTileJson.executingPath);
       // A temporarily missing external target must not erase the shortcut and
       // its saved position when another page is closed or the app exits.
       WinXCommands.UseDefaultImage(gridViewTile);
       return gridViewTile;
            }

  return gridViewTile;
        }

        /// <summary>
      /// Create a GridViewTileGroup object from a json file
        /// </summary>
  /// <param name="tileGroupDir">Directory where the group is serialised</param>
        /// <returns>GridViewTileGroup</returns>
        private async static Task<GridViewTileGroup> DeserialiseDirectoryToGridViewTileGroup(string tileGroupDir)
        {
            // Find the props.json file and deserialise it

            // Create a new GridViewTileGroup
            GridViewTileGroup gridViewTileGroup = new GridViewTileGroup();
 gridViewTileGroup.Size = GridScale;

          string jsonString = File.ReadAllText(Path.Combine(tileGroupDir, "props.json"));
            GridViewTileGroupJson gridViewTileGroupJson = JsonSerializer.Deserialize<GridViewTileGroupJson>(jsonString, SourceGenerationContext.Default.GridViewTileGroupJson);

       // Assign props to GridViewTileGroup
            WinXItemIdentity.Restore(gridViewTileGroup, gridViewTileGroupJson.instanceId);
            gridViewTileGroup.DisplayText = gridViewTileGroupJson.displayText;

      // Next, get all the Json files in the directory where the Group was serialised to
            string[] jsonFiles = Directory.GetFiles(tileGroupDir);
  Array.Sort(jsonFiles, new AlphanumComparatorFast());
foreach (string jsonFile in jsonFiles)
      {
     if (Path.GetExtension(jsonFile) == ".json" && Path.GetFileNameWithoutExtension(jsonFile) != "props")
       {
        // Deserialise it to a GridViewTile
        GridViewTile gridViewTile = await DeserialiseJsonToGridViewTile(jsonFile);
  if (gridViewTile != null)
 {
gridViewTile.AssociateGroup(gridViewTileGroup);
       gridViewTileGroup.Items.Add(gridViewTile);
      }
   }
            }

   return gridViewTileGroup;
        }

   /// <summary>
        /// Method that finds all the GridViewTiles in DeckZ that belong to a linked folder
        /// </summary>
        /// <param name="items">List of UserControls in DeckZ</param>
        /// <returns>List of GridViewTiles that belong to a linked folder</returns>
        public static List<GridViewTile> FindAllLinkedFolderGridViewTiles(List<UserControl> items)
        {
            List<GridViewTile> LinkedFolderItems = new List<GridViewTile>();
 foreach (UserControl gridViewItem in items)
 {
           if (gridViewItem is GridViewTile)
     {
         GridViewTile gridViewTile = gridViewItem as GridViewTile;

         if (gridViewTile.IsLinkedFolder == true)
       {
          LinkedFolderItems.Add(gridViewTile);
   }
             }
    else if (gridViewItem is GridViewTileGroup)
    {
           GridViewTileGroup gridViewTileGroup = gridViewItem as GridViewTileGroup;
     foreach (GridViewTile tile in gridViewTileGroup.Items)
          {
       if (tile.IsLinkedFolder == true)
        {
                LinkedFolderItems.Add(tile);
      }
   }
    }
            }

            return LinkedFolderItems;
 }

    /// <summary>
        /// Method that retrieves a list of linked folders to DeckZ, based on the list of items that are marked as belonging to a linked folder in DeckZ
     /// </summary>
  /// <param name="linkedFolderItems">List of items that are marked as belonging to a linked folder in DeckZ</param>
        /// <returns>List containing all the paths of linked folders</returns>
        public static List<string> FindLinkedFolderPaths(List<GridViewTile> linkedFolderItems)
        {
      List<string> LinkedFolderPaths = new List<string>();
        foreach (GridViewTile viewTile in linkedFolderItems)
    {
 string parentDir = Path.GetDirectoryName(viewTile.ExecutingPath);

     if (!Directory.Exists(parentDir))
 {
     string missingFolder = parentDir + LocalizationManager.GetString("LinkedFolder_MissingSuffix");
     if (!ErrorPaths.Contains(missingFolder))
         {
        ErrorPaths.Add(missingFolder);
          }
     continue;
        }

        if (LinkedFolderPaths.Contains(parentDir) == true)
                {
            continue;
      }

         LinkedFolderPaths.Add(parentDir);
            }

            return LinkedFolderPaths;
        }

        /// <summary>
  /// Method that removes a specific GridViewTile from a list of UserControls that store a record of the items in DeckZ
   /// </summary>
   /// <param name="items">List of UserControls in DeckZ</param>
        /// <param name="itemToRemove">GridViewTile to remove</param>
    private static void RemoveGridViewTileFromItemsList(List<UserControl> items, GridViewTile itemToRemove)
        {
            // Iterate backwards because we are removing items
            for (int i = items.Count - 1; i >= 0; i--)
    {
         if (items[i] is GridViewTile)
                {
        GridViewTile gridViewTile = items[i] as GridViewTile;

    if (gridViewTile == itemToRemove)
              {
       items.RemoveAt(i);
           break;
     }
            }
       else if (items[i] is GridViewTileGroup)
    {
       GridViewTileGroup gridViewTileGroup = items[i] as GridViewTileGroup;
            if (gridViewTileGroup.Items.Contains(itemToRemove))
{
   gridViewTileGroup.Items.Remove(itemToRemove);
            break;
        }
    }
      }
        }

        /// <summary>
        /// Method that updates the items in DeckZ from the linked folders
        /// </summary>
        /// <returns>A list of GridViewTiles/GridViewTileGroups, that can be used in MainWindow to load the items in the GridView</returns>
        public async static Task UpdateItemsFromLinkedFolders(List<UserControl> loadedItems)
   {
            // First, we find all the items in DeckZ that belong to linked folders
            List<GridViewTile> LinkedFolderGridViewTiles = FindAllLinkedFolderGridViewTiles(loadedItems);

    if (LinkedFolderGridViewTiles.Count <= 0)
 {
// No linked folders at all, do not proceed
    return;
          }

          // The user updates a linked folder by creating new files or deleting files from the folder
       // Account for both types of updates
       // Update type 1: file is deleted from linked folder, remove the corresponding item in DeckZ
            foreach (GridViewTile linkedTile in LinkedFolderGridViewTiles)
    {
     if (!Path.Exists(linkedTile.ExecutingPath))
         {
         int index = loadedItems.IndexOf(linkedTile);
         if (index >= 0) loadedItems[index] = null;
         else RemoveGridViewTileFromItemsList(loadedItems, linkedTile);
            }
       }

        // Update type 2: New files/folders are added to the linked folder
            // Retrieve the list of linked folders added to DeckZ
            List<string> LinkedFolderPaths = FindLinkedFolderPaths(LinkedFolderGridViewTiles);
      if (LinkedFolderPaths.Count <= 0)
            {
 // No linked folders at all, do not proceed
    return;
            }

            // Retrieve the list of all the executingPaths of all items marked as belonging to a linked folder in DeckZ
      List<string> LinkedFolderGridViewTilesExecutingPaths = LinkedFolderGridViewTiles.Select(x => x.ExecutingPath).ToList();

       foreach (string linkedFolder in LinkedFolderPaths)
   {
       // Get all files in the linkedFolder
      // Exclude system files
       List<string> linkedFolderContents = Directory.GetFiles(linkedFolder).Where(x => (new FileInfo(x).Attributes & System.IO.FileAttributes.System) == 0).ToList();
      List<string> linkedFolderFolders = Directory.GetDirectories(linkedFolder).ToList();
         linkedFolderContents.AddRange(linkedFolderFolders);

                foreach (string linkedFolderContent in linkedFolderContents)
          {
          if (LinkedFolderGridViewTilesExecutingPaths.Contains(linkedFolderContent) == true)
 {
     continue;
   }

               // Create a new GridViewTile
    GridViewTile gridViewTile = new GridViewTile();
     gridViewTile.ExecutingPath = linkedFolderContent;
         gridViewTile.ExecutingArguments = "";
gridViewTile.IsLinkedFolder = true;
 gridViewTile.Size = GridScale;

     if (IsPathDirectory(linkedFolderContent))
    {
           // Folder
          gridViewTile.DisplayText = new DirectoryInfo(linkedFolderContent).Name;
   gridViewTile.ImageSource = await IconHelpers.GetFolderIcon(linkedFolderContent);
     }
        else
            {
          // File
          gridViewTile.DisplayText = Path.GetFileName(linkedFolderContent);
               gridViewTile.ImageSource = await IconHelpers.GetFileIcon(linkedFolderContent);
}

       loadedItems.Add(gridViewTile);
         }
   }
        }

        /// <summary>
        /// Method that loads GridViewTiles/GridViewTileGroups from Json files
        /// </summary>
        /// <returns>A list of GridViewTiles/GridViewTileGroups, that can be used in MainWindow to load the items in the GridView</returns>
        public async static Task<List<UserControl>> LoadItems()
        {
     System.Diagnostics.Debug.WriteLine("DEBUG LoadItems: Start loading items");

 // List to return
  List<UserControl> loadedItems = new List<UserControl>();

            // Get a list of all paths in the DataDir, and sort them numerically
      List<string> files = Directory.GetFiles(DataDir).ToList();
   List<string> folders = Directory.GetDirectories(DataDir).ToList();
            files.AddRange(folders);

   // allPaths stores the serialised items from DeckZ, in order
     string[] allPaths = files.ToArray();
            Array.Sort(allPaths, new AlphanumComparatorFast());

            System.Diagnostics.Debug.WriteLine($"DEBUG LoadItems: Found {allPaths.Length} items in Files directory");

   foreach (string path in allPaths)
            {
if (Path.GetExtension(path) == ".json")
   {
           GridViewTile gridViewTile = await DeserialiseJsonToGridViewTile(path);
       loadedItems.Add(gridViewTile);
                }
  else if (IsPathDirectory(path))
            {
       // Create a new GridViewTileGroup
          GridViewTileGroup gridViewTileGroup = await DeserialiseDirectoryToGridViewTileGroup(path);
           loadedItems.Add(gridViewTileGroup);
      }
            }

   // Now, we need to deal with linked folders
        await UpdateItemsFromLinkedFolders(loadedItems);

    System.Diagnostics.Debug.WriteLine($"DEBUG LoadItems: Loaded {loadedItems.Count} total items");
         
    return loadedItems;
        }
    }
}


