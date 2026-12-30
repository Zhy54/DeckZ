using DeckZ.Classes;
using DeckZ.Controls.GridViewItems;
using DeckZ.Controls.Dialogs;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using CommunityToolkit.WinUI;
using System.IO;
using Windows.UI;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

namespace DeckZ
{
    /// <summary>
    /// Main window - partial classes split into:
    /// - MainWindow.Tabs.cs (tab management)
    /// - MainWindow.Items.cs (item management)
    /// - MainWindow.DragDrop.cs (drag and drop)
    /// - MainWindow.Search.cs (search functionality)
    /// - MainWindow.UI.cs (UI updates)
    /// - MainWindow.Hotkeys.cs (hotkeys and system tray)
    /// </summary>
    public sealed partial class MainWindow : WinUIEx.WindowEx, INotifyPropertyChanged
    {
        // Dynamically created controls for icon scale slider
        private Slider IconScaleSlider;
        private TextBox ScaleValueText;

        // System tray icon
        private SystemTrayIcon trayIcon;

        // Global hotkey manager

        // Tab management - track previous tab for saving
        private Microsoft.UI.Xaml.Controls.TabViewItem _previousTab;

        // Tab color presets - use English keys that match Resources.resw
        private readonly Dictionary<string, Color> _tabColorPresets = new Dictionary<string, Color>
        {
         { "Default", Color.FromArgb(0, 0, 0, 0) },
     { "Red", Color.FromArgb(80, 255, 69, 58) },
            { "Orange", Color.FromArgb(80, 255, 159, 10) },
            { "Yellow", Color.FromArgb(80, 255, 214, 10) },
        { "Green", Color.FromArgb(80, 48, 209, 88) },
            { "Blue", Color.FromArgb(80, 10, 132, 255) },
      { "Indigo", Color.FromArgb(80, 94, 92, 230) },
    { "Purple", Color.FromArgb(80, 191, 90, 242) },
            { "Pink", Color.FromArgb(80, 255, 55, 95) },
            { "Gray", Color.FromArgb(80, 142, 142, 147) }
        };

        // Dictionary to store tab colors (to persist across selection changes)
        private readonly Dictionary<Microsoft.UI.Xaml.Controls.TabViewItem, Color> _tabColors = new Dictionary<Microsoft.UI.Xaml.Controls.TabViewItem, Color>();

        // Tabs collection
        private ObservableCollection<TabItem> _tabs = new ObservableCollection<TabItem>();
        public ObservableCollection<TabItem> Tabs
        {
 get => _tabs;
     set
            {
           _tabs = value;
         OnPropertyChanged();
            }
      }

        private TabItem _currentTab;
        public TabItem CurrentTab
 {
         get => _currentTab;
            set
            {
   _currentTab = value;
     OnPropertyChanged();
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

  private void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
   }

        public MainWindow()
  {
            this.InitializeComponent();
            InitializeEdgeActions();

       // Initialize tabs - will be replaced by LoadSavedTabs if save exists
     // InitializeTabs();  // Commented out - will be called in Container_Loaded

           // Create a new event handler for when the items in the ItemsGridView have changed (either new items added/removed or items are reset)
      ItemsGridView.Items.VectorChanged += ItemsGridViewItems_VectorChanged;

       // Subscribe to language change event
     LocalizationManager.LanguageChanged += OnLanguageChanged;

          // Workaround for full screen window messing up the taskbar
         // https://github.com/microsoft/microsoft-ui-xaml/issues/8431
       // This property should only be set if the "Automatically hide the taskbar" in Windows 11,
 // or "Automatically hide the taskbar in desktop mode" in Windows 10 is enabled.
            // Setting this property when the setting is disabled will result in the taskbar overlapping the application
     if (Shell32.IsAutoHideTaskbarEnabled())
        Shell32.SetPropW(WinRT.Interop.WindowNative.GetWindowHandle(this), "NonRudeHWND", new IntPtr(1));

         // Used in-tandem with the code in App.xaml.cs, for WinUIEx to save window position: https://github.com/dotMorten/WinUIEx/issues/61
      this.PersistenceId = "DeckZ-250f2258-1995-4edb-9db7-329a61a90a07";
 }

   /// <summary>
   /// Handle language change event - update UI in real-time
  /// </summary>
        private void OnLanguageChanged(object sender, EventArgs e)
{
       // Update UI on the UI thread
  DispatcherQueue.TryEnqueue(() =>
       {
   System.Diagnostics.Debug.WriteLine("[MainWindow] Language changed, updating UI...");
      InitializeLocalizedUI();
      UpdateTabLayout();
      SyncDirectory();
         System.Diagnostics.Debug.WriteLine("[MainWindow] UI updated with new language");
      });
  }

  // Event Handlers
        private async void Container_Loaded(object sender, RoutedEventArgs e)
        {
       System.Diagnostics.Debug.WriteLine("DEBUG Container_Loaded START");

        // Run localization diagnostics
          LocalizationDiagnostics.RunDiagnostics();

   // Initialize localized UI text
    InitializeLocalizedUI();

       // Set placeholder titlebar for now, before WASDK 1.6
            this.ExtendsContentIntoTitleBar = true;
            this.SetTitleBar(AppTitleBar);
            Container.XamlRoot.Changed += Root_Changed;
            UpdateCaptionLayout();

     // Set Window icon
            UIFunctionsClass.SetWindowIcon(this);

  // Set Window Background
      UIFunctionsClass.SetWindowBackground(this, ContainerFallbackBackgroundBrush);

        // Create icon scale slider dynamically to avoid XAML compiler bug
  CreateIconScaleSlider();

         // Add mouse wheel event handler for Ctrl + Wheel scaling
            ItemsGridView.PointerWheelChanged += ItemsGridView_PointerWheelChanged;
     
       // Initialize system tray icon
            InitializeTrayIcon();
   
        // Hook up window closing event
            this.AppWindow.Closing += Window_Closing;

 // Closed is registered once in MainWindow.xaml.
    // Initialize global hotkey (Ctrl+Space)

   // Show LoadingDialog while loading items and settings
            LoadingDialog.Visibility = Visibility.Visible;

       // Create settings directories
   UserSettingsClass.CreateSettingsDirectories();
   bool newTrial;
   
            {
                UserSettingsClass.TryReadSettingsFile();
                UpdateUIFromSettings();
                this.SizeChanged += WindowEx_SizeChanged;

                // Load DeckZ items as normal
    List<UserControl> controls = await UserSettingsClass.LoadItems();

      // Try to load saved tabs
     var tabsData = UserSettingsClass.LoadTabs();
     newTrial = tabsData == null && controls.Count == 0 &&
         !System.IO.File.Exists(System.IO.Path.Combine(UserSettingsClass.SettingsDir, "tabs.json")) &&
         !System.IO.File.Exists(System.IO.Path.Combine(UserSettingsClass.SettingsDir, "userSettings.json"));
      if (tabsData != null && tabsData.Tabs.Count > 0)
      {
   // Load tabs from saved data
        LoadSavedTabs(controls);
        }
         else
         {
     // No saved tabs, use default tab and load all items
               System.Diagnostics.Debug.WriteLine("No saved tabs found, creating default tab");
       InitializeTabs();
  System.Diagnostics.Debug.WriteLine($"After InitializeTabs: MainTabView.TabItems.Count = {MainTabView.TabItems.Count}");
       
        DeserialiseListToGridViewItems(controls.FindAll(control => control != null));
     System.Diagnostics.Debug.WriteLine($"After DeserialiseListToGridViewItems: ItemsGridView.Items.Count = {ItemsGridView.Items.Count}");

     // ? IMPORTANT: Save loaded items to the default tab's Tag
                SaveCurrentTabItems();
          
     if (MainTabView.SelectedItem is Microsoft.UI.Xaml.Controls.TabViewItem defaultTab)
    {
     System.Diagnostics.Debug.WriteLine($"Default tab Tag after SaveCurrentTabItems: {(defaultTab.Tag as List<UserControl>)?.Count ?? -1} items");
 }
  }
            }

         // Check if there were errors adding files
          if (UserSettingsClass.ErrorAddingItems() == true)
       {
     AddItemsErrorWindow addItemsErrorWindow = new AddItemsErrorWindow();

   foreach (string path in UserSettingsClass.ErrorPaths)
        {
         addItemsErrorWindow.Items.Add(path);
                }

 UIFunctionsClass.CreateModalWindow(addItemsErrorWindow, this);
            }

    // Hide LoadingDialog once done
         await Task.Delay(20);
          LoadingDialog.Visibility = Visibility.Collapsed;

      InitializeEditorFeatures();
      SyncDirectory();
      Guard();
      // A new isolated profile has a usable Win+X page. Respect saved hidden pages.
      if (newTrial) SetWinXVisible(true);
      InitializeShortcuts();
      if (launchQueue.Loaded() is { } request) RequestShow(request);
      InitializeSnap();
      Container.AddHandler(UIElement.KeyDownEvent, new Microsoft.UI.Xaml.Input.KeyEventHandler((_, e) =>
      {
          if (showingResults && e.Key == Windows.System.VirtualKey.Escape)
          {
              e.Handled = true;
              LeaveSearch(null, null);
          }
      }), true);
      var find = new Microsoft.UI.Xaml.Input.KeyboardAccelerator {
          Key = Windows.System.VirtualKey.F, Modifiers = Windows.System.VirtualKeyModifiers.Control };
      find.Invoked += (_, e) => { e.Handled = true; OpenSearch(null, null); };
      Container.KeyboardAccelerators.Add(find);
      // Set focus to SearchBox
            FocusSearch();
      }

        // The last event handler - save items when the window is closed
        private void WindowEx_Closed(object sender, WindowEventArgs args)
        {
            if (Container.XamlRoot != null) Container.XamlRoot.Changed -= Root_Changed;
            ReleaseShortcuts();
            weekly.Stop();
            if (!quitting) SaveAllTabs();

       // Dispose resources
       trayIcon?.Dispose();
        }
    }
}


