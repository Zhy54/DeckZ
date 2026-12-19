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
        private string TrayTitle => "DeckZ" +
            (ProfileLocation.Current.IsTest ? " [TEST]" : "");

        private void ShowTraySettings()
        {
            ShowLauncher();
            SettingsButton_Click(null, null);
        }

        private void InitializeTrayIcon()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Resources", "icon.ico");
            try
            {
                trayIcon = new SystemTrayIcon(WinRT.Interop.WindowNative.GetWindowHandle(this), path, TrayTitle);
                trayIcon.SetOnLeftClick(() => DispatcherQueue.TryEnqueue(ShowLauncher));
                trayIcon.SetOnOpenMenu(() => DispatcherQueue.TryEnqueue(ShowLauncher));
                trayIcon.SetOnSettingsMenu(() => DispatcherQueue.TryEnqueue(ShowTraySettings));
                trayIcon.SetOnExitMenu(() => DispatcherQueue.TryEnqueue(QuitLauncher));
            }
            catch (Exception error)
            {
                System.Diagnostics.Debug.WriteLine(error);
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
