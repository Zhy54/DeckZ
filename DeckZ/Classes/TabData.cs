using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace DeckZ.Classes
{
    /// <summary>
    /// Class to store tab information for JSON serialization
  /// </summary>
    public class TabData
    {
      /// <summary>
 /// Unique identifier for the tab
        /// </summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("badge")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public TabBadge Badge { get; set; }

        [JsonPropertyName("hidden")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool Hidden { get; set; }

        [JsonPropertyName("removed")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<RemovedItemData> Removed { get; set; }
        [JsonPropertyName("hideAfterLaunch")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? HideAfterLaunch { get; set; }
        [JsonPropertyName("positions")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Dictionary<string, FreePoint> Positions { get; set; }

        [JsonPropertyName("view")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public TabViewOptions View { get; set; }

        [JsonPropertyName("locked")]
        public bool Locked { get; set; }

        /// <summary>
        /// Display name of the tab
      /// </summary>
        [JsonPropertyName("name")]
 public string Name { get; set; } = "New Tab";

        /// <summary>
        /// Tab icon symbol (e.g., "Home", "Document", "Folder")
        /// </summary>
        [JsonPropertyName("icon")]
        public string Icon { get; set; } = "Document";

        /// <summary>
        /// Tab color in ARGB format (e.g., "#50FF4545" for semi-transparent red)
        /// </summary>
   [JsonPropertyName("color")]
   public string Color { get; set; } = "#00000000"; // Transparent by default

        /// <summary>
  /// List of item indices that belong to this tab
        /// Format: "0", "1", "2/" (where "/" suffix indicates a group)
    /// </summary>
        [JsonPropertyName("itemIndices")]
        public List<string> ItemIndices { get; set; } = new List<string>();

     /// <summary>
    /// Whether this tab is currently selected
   /// </summary>
        [JsonPropertyName("isSelected")]
    public bool IsSelected { get; set; } = false;
    }

    /// <summary>
    /// Root class to store all tabs data
    /// </summary>
    public class RemovedItemData
    {
        public int Index { get; set; }
        public string Before { get; set; }
        public string After { get; set; }
    }

    public class TabsData
    {
        /// <summary>
        /// List of all tabs
  /// </summary>
        [JsonPropertyName("tabs")]
  public List<TabData> Tabs { get; set; } = new List<TabData>();

        /// <summary>
        /// Index of the currently selected tab
        /// </summary>
        [JsonPropertyName("resumeLastPage")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool ResumeLastPage { get; set; }

        [JsonPropertyName("homeTabId")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string HomeTabId { get; set; }

        [JsonPropertyName("directoryBadgeHidden")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool DirectoryBadgeHidden { get; set; }

        [JsonPropertyName("directoryHidden")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool DirectoryHidden { get; set; }

        [JsonPropertyName("directorySelected")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool DirectorySelected { get; set; }

        [JsonPropertyName("selectedTabId")]
        public string SelectedTabId { get; set; }

        [JsonPropertyName("selectedTabIndex")]
        public int SelectedTabIndex { get; set; } = 0;

        // Older files have no marker. Allow a deliberate rename back to 主 after migration.
        [JsonPropertyName("tabNamesVersion")]
        public int TabNamesVersion { get; set; }

        public string GetTabName(int index, string language, string defaultName)
        {
            string name = Tabs[index].Name;
            return TabNamesVersion == 0 && index == 0 && language == "zh-CN" && name == "主"
                ? defaultName : name;
        }
    }
}
