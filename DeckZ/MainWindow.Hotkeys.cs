using Microsoft.UI.Xaml;
using DeckZ.Classes;
using System;
using System.IO;

namespace DeckZ
{
    /// <summary>
    /// Hotkeys and system tray partial class for MainWindow
    /// </summary>
    public sealed partial class MainWindow
    {
        /// <summary>
        /// Initialize system tray icon
        /// </summary>
        private void InitializeTrayIcon()
        {
try
   {
     var iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "icon.ico");
          var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);

      trayIcon = new SystemTrayIcon(hwnd, iconPath, LocalizationManager.GetString("TrayTooltip") + (ProfileLocation.Current.IsTest ? " [TEST]" : ""));

    // Set left click handler (double-click)
     trayIcon.SetOnLeftClick(() =>
    {
   this.DispatcherQueue.TryEnqueue(() =>
     {
          ShowLauncher();
      });
 });

// Set context menu handlers
     trayIcon.SetOnOpenMenu(() =>
         {
     this.DispatcherQueue.TryEnqueue(() =>
 {
          ShowLauncher();
    });
   });

    trayIcon.SetOnSettingsMenu(() =>
  {
   this.DispatcherQueue.TryEnqueue(() =>
{
          ShowLauncher();
  
 SettingsButton_Click(null, null);
          });
    });

    trayIcon.SetOnExitMenu(() => DispatcherQueue.TryEnqueue(QuitLauncher));
    }
catch (Exception ex)
   {
  System.Diagnostics.Debug.WriteLine($"Error initializing tray icon: {ex}");
            }
        }

        private void Window_Closing(object sender, Microsoft.UI.Windowing.AppWindowClosingEventArgs args)
        {
            if (quitting) return;
            if (UserSettingsClass.KeepInTaskbar || UserSettingsClass.MinimizeToTray)
            {
                args.Cancel = true;
                MinimizeOrHide();
            }
            else
            {
                args.Cancel = true;
                DispatcherQueue.TryEnqueue(QuitLauncher);
            }
        }

        internal void MinimizeAfterItemLaunch(bool? minimize = null)
        {
            if (minimize ?? UserSettingsClass.MinimizeOnItemLaunch)
                MinimizeOrHide();
        }

        private void MinimizeOrHide()
        {
            if (UserSettingsClass.KeepInTaskbar)
                UIFunctionsClass.MinimizeWindow(this);
            else
                AppWindow.Hide();
        }

        internal void ShowLauncher()
        {
            if (!AppWindow.IsVisible)
                AppWindow.Show();

            if (UIFunctionsClass.IsWindowMinimized(this))
                UIFunctionsClass.BringWindowToFront(this);

            Activate();
            SearchBox.Focus(FocusState.Programmatic);
        }

        /// <summary>
        /// Initialize global hotkey (Ctrl+Space)
        /// </summary>
 private void InitializeGlobalHotkey()
  {
try
    {
    if (ProfileLocation.Current.IsTest) return;
    var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
    hotkeyManager = new GlobalHotkeyManager(hwnd);

   // Register hotkey from settings
             bool success = hotkeyManager.RegisterHotkey(UserSettingsClass.GlobalHotkey, () =>
     {
    this.DispatcherQueue.TryEnqueue(() =>
       {
    ToggleWindowVisibility();
        });
   });

     if (!success)
     {
  System.Diagnostics.Debug.WriteLine($"Warning: Failed to register {UserSettingsClass.GlobalHotkey} hotkey. It may already be in use by another application.");
  }
     }
    catch (Exception ex)
        {
     System.Diagnostics.Debug.WriteLine($"Error initializing global hotkey: {ex}");
        }
        }

        private void ToggleWindowVisibility()
        {
            if (AppWindow.IsVisible && !UIFunctionsClass.IsWindowMinimized(this) &&
                (UserSettingsClass.AlwaysOnTop || UIFunctionsClass.IsForeground(this)))
                MinimizeOrHide();
            else
                ShowLauncher();
        }
    }
}
