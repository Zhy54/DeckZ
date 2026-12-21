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
        internal bool WinXHotkeyRegistered { get; private set; }
        internal int WinXHotkeyError { get; private set; }
        internal bool WinXHotkeyEnabled => LocalOptions.Current.WinXShortcut ?? !ProfileLocation.Current.IsTest;

        private void InitializeGlobalHotkey()
        {
            if (ProfileLocation.Current.LauncherHotkeyAllowed)
            {
                int error = HotkeyManager.Register(LauncherHotkeyId, UserSettingsClass.GlobalHotkey,
                    () => DispatcherQueue.TryEnqueue(ToggleWindowVisibility));
                if (error != 0)
                    System.Diagnostics.Debug.WriteLine($"Could not register {UserSettingsClass.GlobalHotkey}: {error}");
            }
            UpdateWinXHotkey();
        }

        private GlobalHotkeyManager HotkeyManager =>
            hotkeyManager ??= new GlobalHotkeyManager(WinRT.Interop.WindowNative.GetWindowHandle(this));

        internal bool SetWinXHotkeyEnabled(bool enabled)
        {
            if (UserSettingsClass.RestartPending) return false;
            if (enabled != WinXHotkeyEnabled &&
                !(LocalOptions.Current with { WinXShortcut = enabled }).Store()) return false;
            UpdateWinXHotkey();
            return true;
        }

        private void UpdateWinXHotkey()
        {
            bool requested = WinXVisible && WinXHotkeyEnabled;
            if (requested)
            {
                if (WinXHotkeyRegistered) return;
                WinXHotkeyError = HotkeyManager.Register(WinXHotkeyId, "Alt+X", () =>
                    DispatcherQueue.TryEnqueue(() =>
                    {
                        if (quitting || !WinXHotkeyEnabled || !WinXVisible || !WinXHotkeyRegistered) return;
                        ShowLauncher();
                        MainTabView.SelectedItem = winXPage;
                    }));
                WinXHotkeyRegistered = WinXHotkeyError == 0;
                return;
            }

            WinXHotkeyError = WinXHotkeyRegistered ? HotkeyManager.Unregister(WinXHotkeyId) : 0;
            WinXHotkeyRegistered = WinXHotkeyError != 0;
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
