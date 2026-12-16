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
        private string TrayTitle => LocalizationManager.GetString("TrayTooltip") +
            (ProfileLocation.Current.IsTest ? " [TEST]" : "");

        private void ShowTraySettings()
        {
            ShowLauncher();
            SettingsButton_Click(null, null);
        }

        private Microsoft.UI.Xaml.Controls.MenuFlyout TrayMenu()
        {
            var menu = new Microsoft.UI.Xaml.Controls.MenuFlyout();
            void Add(string key, string glyph, Action action)
            {
                var item = new Microsoft.UI.Xaml.Controls.MenuFlyoutItem
                {
                    Text = LocalizationManager.GetString(key),
                    MinHeight = 36,
                    Icon = new Microsoft.UI.Xaml.Controls.FontIcon { Glyph = glyph, FontSize = 16 }
                };
                item.Click += (_, _) => DispatcherQueue.TryEnqueue(() => action());
                menu.Items.Add(item);
            }
            Add("TrayMenuOpen", "\uE8A7", ShowLauncher);
            Add("SettingsTitle", "\uE713", ShowTraySettings);
            menu.Items.Add(new Microsoft.UI.Xaml.Controls.MenuFlyoutSeparator());
            Add("TrayMenuExit", "\uE711", QuitLauncher);
            return menu;
        }

        private void InitializeTrayIcon()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Resources", "icon.ico");
            try
            {
                trayIcon = new WinUIEx.TrayIcon(1, path, TrayTitle);
                trayIcon.LeftDoubleClick += (_, _) => DispatcherQueue.TryEnqueue(ShowLauncher);
                trayIcon.ContextMenu += (_, e) => e.Flyout = TrayMenu();
                trayIcon.IsVisible = true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                trayIcon?.Dispose();
                trayIcon = null;
                try
                {
                    legacyTray = new SystemTrayIcon(WinRT.Interop.WindowNative.GetWindowHandle(this), path, TrayTitle);
                    legacyTray.SetOnLeftClick(() => DispatcherQueue.TryEnqueue(ShowLauncher));
                    legacyTray.SetOnOpenMenu(() => DispatcherQueue.TryEnqueue(ShowLauncher));
                    legacyTray.SetOnSettingsMenu(() => DispatcherQueue.TryEnqueue(ShowTraySettings));
                    legacyTray.SetOnExitMenu(() => DispatcherQueue.TryEnqueue(QuitLauncher));
                }
                catch (Exception fallback) { System.Diagnostics.Debug.WriteLine(fallback); }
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
