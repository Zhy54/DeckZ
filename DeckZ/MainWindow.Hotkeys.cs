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

        private const int LauncherHotkeyId = 9000;
        private const int WinXHotkeyId = 9001;
        private bool winXHotkeyRegistered;
        internal int WinXHotkeyError { get; private set; }

        private void InitializeGlobalHotkey()
        {
            if (hotkeyManager != null || !ProfileLocation.Current.HotkeysAllowed) return;
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
            hotkeyManager = new GlobalHotkeyManager(hwnd);
            int error = hotkeyManager.Register(LauncherHotkeyId, UserSettingsClass.GlobalHotkey,
                () => DispatcherQueue.TryEnqueue(ToggleWindowVisibility));
            if (error != 0)
                System.Diagnostics.Debug.WriteLine($"Could not register {UserSettingsClass.GlobalHotkey}: {error}");
            UpdateWinXHotkey();
        }

        private void UpdateWinXHotkey()
        {
            if (hotkeyManager == null || WinXVisible == winXHotkeyRegistered) return;
            if (WinXVisible)
            {
                WinXHotkeyError = hotkeyManager.Register(WinXHotkeyId, "Alt+X", () =>
                    DispatcherQueue.TryEnqueue(() =>
                    {
                        if (quitting || !WinXVisible) return;
                        ShowLauncher();
                        MainTabView.SelectedItem = winXPage;
                    }));
                winXHotkeyRegistered = WinXHotkeyError == 0;
            }
            else
            {
                WinXHotkeyError = hotkeyManager.Unregister(WinXHotkeyId);
                winXHotkeyRegistered = WinXHotkeyError != 0;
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
