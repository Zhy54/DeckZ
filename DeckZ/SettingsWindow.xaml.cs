using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using System;

namespace DeckZ
{
    /// <summary>
    /// Settings window - partial classes split into:
    /// - SettingsWindow.Localization.cs (localization and UI updates)
    /// - SettingsWindow.Cache.cs (cache management)
    /// - SettingsWindow.Hotkey.cs (hotkey configuration)
  /// - SettingsWindow.Settings.cs (toggle switches and settings)
    /// </summary>
    public sealed partial class SettingsWindow : WinUIEx.WindowEx
    {
  public SettingsWindow()
     {
            this.InitializeComponent();
            AboutDetails.DeveloperRequested += RevealDeveloper;
            InitializeSections();
            PlaceOnLauncherScreen();
  
            // Subscribe to language change event
 LocalizationManager.LanguageChanged += OnLanguageChanged;
            this.Closed += (sender, args) => LocalizationManager.LanguageChanged -= OnLanguageChanged;
   }

   /// <summary>
        /// Handle language change event
        /// </summary>
        private void OnLanguageChanged(object sender, EventArgs e)
        {
      // Update UI on the UI thread
            DispatcherQueue.TryEnqueue(() =>
          {
         UpdateSettingsWindowUI();
            });
        }

  // Event Handlers
        private void Container_Loaded(object sender, RoutedEventArgs e)
        {
          PlaceOnLauncherScreen();
          // Set placeholder titlebar for now, before WASDK 1.6
      this.ExtendsContentIntoTitleBar = true;
            this.SetTitleBar(AppTitleBar);

        // Set Window icon
          UIFunctionsClass.SetWindowIcon(this);

     // Set Window Background
        UIFunctionsClass.SetWindowBackground(this, ContainerFallbackBackgroundBrush);

  // Disable maximise
         UIFunctionsClass.PreventWindowMaximise(this);

    // Initialize UI with localized text
  UpdateSettingsWindowUI();

            // Update the textbox and slider to show correct values
        FullscreenToggleSwitch.IsOn = UserSettingsClass.UseFullscreen;
        // UpdateSettingsWindowUI restores the selection by its stable index.
    
            // Reading a legacy preference or opening Settings must never register this copy.
            StartWithWindowsToggleSwitch.Toggled -= StartWithWindowsToggleSwitch_Toggled;
            StartWithWindowsToggleSwitch.IsOn = StartupManager.IsRegistered();
            if (ProfileLocation.Current.IsTest)
            {
                StartWithWindowsToggleSwitch.IsEnabled = false;
                HotkeyButton.IsEnabled = false;
            }
            StartWithWindowsToggleSwitch.Toggled += StartWithWindowsToggleSwitch_Toggled;

            WindowTitleSuffixBox.Text = ProfileStore.Options.WindowTitleSuffix ?? "";
            SyncLayout();
            MultiRowTabs.Toggled += (_,_) => App.MainWindow.SetTabLayout(MultiRowTabs.IsOn);
            DefaultBatch.IsOn = ProfileStore.Options.Batch;
            DefaultBatch.Toggled += (_, _) => ProfileStore.Change(ProfileStore.Options with { Batch = DefaultBatch.IsOn });
            InitializeTileOptions();
            KeepOpenOnLaunchToggleSwitch.IsOn = !UserSettingsClass.MinimizeOnItemLaunch;
            KeepInTaskbarToggleSwitch.IsOn = UserSettingsClass.KeepInTaskbar;
            AlwaysOnTopToggleSwitch.IsOn = UserSettingsClass.AlwaysOnTop;
            KeepOpenOnLaunchToggleSwitch.Toggled += KeepOpenOnLaunchToggleSwitch_Toggled;
            KeepInTaskbarToggleSwitch.Toggled += KeepInTaskbarToggleSwitch_Toggled;
            AlwaysOnTopToggleSwitch.Toggled += AlwaysOnTopToggleSwitch_Toggled;
            KeepOpenOnLaunchToggleSwitch.Unloaded += (s, e) => KeepOpenOnLaunchToggleSwitch.Toggled -= KeepOpenOnLaunchToggleSwitch_Toggled;
            KeepInTaskbarToggleSwitch.Unloaded += (s, e) => KeepInTaskbarToggleSwitch.Toggled -= KeepInTaskbarToggleSwitch_Toggled;
            AlwaysOnTopToggleSwitch.Unloaded += (s, e) => AlwaysOnTopToggleSwitch.Toggled -= AlwaysOnTopToggleSwitch_Toggled;

    // Update hotkey button text
            UpdateHotkeyButtonText();

        // Update cache information
            UpdateCacheInfo();

       // Set language selection
            SetLanguageSelection();

 // Create event handlers for the textbox and slider to update settings when their value is changed
     // We only create the event handlers here to prevent them from firing when the window loads
  // Since we are updating the settings using these event handlers, if they fire when the window is created, 
            // they will write wrong (blank) values to the UserSettingsClass
  FullscreenToggleSwitch.Toggled += FullscreenToggleSwitch_Toggled;
            GridAlignComboBox.SelectionChanged += GridAlignComboBox_SelectionChanged;

 // Make sure to unsubscribe from the event handlers after
        FullscreenToggleSwitch.Unloaded += (s, e) => FullscreenToggleSwitch.Toggled -= FullscreenToggleSwitch_Toggled;
     GridAlignComboBox.Unloaded += (s, e) => GridAlignComboBox.SelectionChanged -= GridAlignComboBox_SelectionChanged;
      }

        private async void ApplyWindowTitleSuffix_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ProfileStore.Change(ProfileStore.Options with { WindowTitleSuffix = WindowTitleSuffixBox.Text.Trim() });
                WindowTitleSuffixBox.Text = ProfileStore.Options.WindowTitleSuffix ?? "";
                App.MainWindow.UpdateWindowTitle();
            }
            catch (Exception error)
            {
                await new ContentDialog
                {
                    XamlRoot = Container.XamlRoot,
                    Title = LocalizationManager.GetString("WindowTitleSuffix"),
                    Content = error.Message,
                    CloseButtonText = LocalizationManager.GetString("ButtonClose")
                }.ShowAsync();
            }
        }

      private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            // Close Window
 this.Close();
        }
    }
}


