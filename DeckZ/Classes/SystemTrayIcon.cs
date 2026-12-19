using System;
using System.Runtime.InteropServices;

namespace DeckZ.Classes
{
    /// <summary>
    /// Simple system tray icon helper using Win32 API
    /// </summary>
    public class SystemTrayIcon : IDisposable
    {
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern bool Shell_NotifyIcon(NotifyIconAction dwMessage, ref NOTIFYICONDATA lpData);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll")]
        private static extern IntPtr CallWindowProc(IntPtr lpPrevWndFunc, IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern IntPtr CreatePopupMenu();

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetMenuInfo(IntPtr menu, ref MENUINFO info);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool AppendMenu(IntPtr hMenu, uint uFlags, UIntPtr uIDNewItem, string lpNewItem);

        [DllImport("user32.dll")]
        private static extern uint TrackPopupMenuEx(IntPtr hMenu, uint uFlags, int x, int y, IntPtr hWnd, IntPtr lptpm);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr CreateWindowEx(uint extendedStyle, string className, string windowName, uint style,
            int x, int y, int width, int height, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr parameter);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr window, int command);

        [DllImport("user32.dll")]
        private static extern bool DestroyWindow(IntPtr window);

        [DllImport("user32.dll")]
        private static extern bool DestroyMenu(IntPtr hMenu);

        [DllImport("user32.dll")]
        private static extern bool GetCursorPos(out POINT lpPoint);

        private const int GWL_WNDPROC = -4;
        private const int WM_LBUTTONUP = 0x0202;
        private const int WM_RBUTTONUP = 0x0205;
        private const uint WM_USER = 0x0400;
        private const uint WM_TRAYICON = WM_USER + 1;
        private const uint WM_COMMAND = 0x0111;
        private const uint WM_NULL = 0;

        // Menu IDs
        private const uint MENU_OPEN = 1000;
        private const uint MENU_SETTINGS = 1001;
        private const uint MENU_EXIT = 1002;

        // Menu flags
        private const uint MF_STRING = 0x00000000;
        private const uint MF_SEPARATOR = 0x00000800;
        private const uint MIM_STYLE = 0x00000010;
        private const uint MNS_NOCHECK = 0x80000000;
        private const uint TPM_BOTTOMALIGN = 0x0020;
        private const uint TPM_RIGHTBUTTON = 0x0002;
        private const uint TPM_RETURNCMD = 0x0100;
        private const uint TPM_NONOTIFY = 0x0080;
        private const uint WS_POPUP = 0x80000000;
        private const uint WS_EX_TOPMOST = 0x00000008;
        private const uint WS_EX_TOOLWINDOW = 0x00000080;
        private const int SW_SHOWNOACTIVATE = 4;

        private NOTIFYICONDATA _iconData;
        private IntPtr _windowHandle;
        private Action _onLeftClick;
        private Action _onOpenMenu;
        private Action _onSettingsMenu;
        private Action _onExitMenu;
        private IntPtr _oldWndProc;
        private WndProcDelegate _newWndProc;

        // Delegate for window procedure
        private delegate IntPtr WndProcDelegate(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MENUINFO
        {
            public uint cbSize;
            public uint fMask;
            public uint dwStyle;
            public uint cyMax;
            public IntPtr hbrBack;
            public uint dwContextHelpID;
            public UIntPtr dwMenuData;
        }

        public SystemTrayIcon(IntPtr windowHandle, string iconPath, string tooltip)
        {
            _windowHandle = windowHandle;

            _iconData = new NOTIFYICONDATA();
            _iconData.cbSize = Marshal.SizeOf(_iconData);
            _iconData.hWnd = windowHandle;
            _iconData.uID = 1;
            _iconData.uFlags = NotifyIconFlags.NIF_ICON | NotifyIconFlags.NIF_MESSAGE | NotifyIconFlags.NIF_TIP;
            _iconData.uCallbackMessage = WM_TRAYICON;

            // Load icon
            _iconData.hIcon = LoadIcon(iconPath);

            // Set tooltip
            _iconData.szTip = tooltip;

            // Subclass the window to receive tray icon messages
            _newWndProc = new WndProcDelegate(WndProc);
            _oldWndProc = SetWindowLongPtr(windowHandle, GWL_WNDPROC, Marshal.GetFunctionPointerForDelegate(_newWndProc));

            // Add tray icon
            Shell_NotifyIcon(NotifyIconAction.NIM_ADD, ref _iconData);
        }

        private IntPtr WndProc(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam)
        {
            if (msg == WM_TRAYICON)
            {
                switch ((int)lParam)
                {
                    case WM_LBUTTONUP:
                        _onLeftClick?.Invoke();
                        break;
                    case WM_RBUTTONUP:
                        ShowContextMenu();
                        break;
                }
            }
            else if (msg == WM_COMMAND)
            {
                RunMenuCommand((uint)(wParam.ToInt64() & 0xFFFF));
            }

            // Call the original window procedure
            return CallWindowProc(_oldWndProc, hWnd, msg, wParam, lParam);
        }

        private void ShowContextMenu()
        {
            IntPtr hMenu = CreatePopupMenu();
            if (hMenu == IntPtr.Zero) return;
            IntPtr popupOwner = IntPtr.Zero;
            uint command = 0;
            try
            {
                var style = new MENUINFO
                {
                    cbSize = (uint)Marshal.SizeOf<MENUINFO>(),
                    fMask = MIM_STYLE,
                    dwStyle = MNS_NOCHECK
                };
                SetMenuInfo(hMenu, ref style);
                AppendMenu(hMenu, MF_STRING, (UIntPtr)MENU_OPEN, LocalizationManager.GetString("TrayMenuOpen"));
                AppendMenu(hMenu, MF_STRING, (UIntPtr)MENU_SETTINGS, LocalizationManager.GetString("SettingsTitle"));
                AppendMenu(hMenu, MF_SEPARATOR, UIntPtr.Zero, null);
                AppendMenu(hMenu, MF_STRING, (UIntPtr)MENU_EXIT, LocalizationManager.GetString("TrayMenuExit"));

                if (!GetCursorPos(out POINT cursor)) return;
                // The overflow panel stays above ordinary windows. Give the menu a topmost owner
                // without bringing the launcher forward or adding a second taskbar button.
                popupOwner = CreateWindowEx(WS_EX_TOPMOST | WS_EX_TOOLWINDOW, "STATIC", "", WS_POPUP,
                    cursor.X, cursor.Y, 0, 0, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
                if (popupOwner != IntPtr.Zero)
                    ShowWindow(popupOwner, SW_SHOWNOACTIVATE);
                IntPtr owner = popupOwner != IntPtr.Zero ? popupOwner : _windowHandle;
                SetForegroundWindow(owner);
                command = TrackPopupMenuEx(hMenu, TPM_BOTTOMALIGN | TPM_RIGHTBUTTON | TPM_RETURNCMD | TPM_NONOTIFY,
                    cursor.X, cursor.Y, owner, IntPtr.Zero);
                PostMessage(owner, WM_NULL, IntPtr.Zero, IntPtr.Zero);
            }
            finally
            {
                DestroyMenu(hMenu);
                if (popupOwner != IntPtr.Zero) DestroyWindow(popupOwner);
            }
            RunMenuCommand(command);
        }

        private void RunMenuCommand(uint command)
        {
            switch (command)
            {
                case MENU_OPEN: _onOpenMenu?.Invoke(); break;
                case MENU_SETTINGS: _onSettingsMenu?.Invoke(); break;
                case MENU_EXIT: _onExitMenu?.Invoke(); break;
            }
        }

        private IntPtr LoadIcon(string iconPath)
        {
            try
            {
                if (System.IO.File.Exists(iconPath))
                {
                    return LoadImage(IntPtr.Zero, iconPath, 1, 0, 0, 0x00000010);
                }
            }
            catch { }

            // Return default application icon if file not found
            return LoadIcon(IntPtr.Zero, new IntPtr(32512)); // IDI_APPLICATION
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr LoadImage(IntPtr hinst, string lpszName, uint uType, int cxDesired, int cyDesired, uint fuLoad);

        [DllImport("user32.dll")]
        private static extern IntPtr LoadIcon(IntPtr hInstance, IntPtr lpIconName);

        /// <summary>
        /// Update the tray icon's tooltip text (e.g. after the display language changes)
        /// </summary>
        public void UpdateTooltip(string tooltip)
        {
            _iconData.szTip = tooltip;
            Shell_NotifyIcon(NotifyIconAction.NIM_MODIFY, ref _iconData);
        }

        public void SetOnLeftClick(Action action)
        {
            _onLeftClick = action;
        }

        public void SetOnOpenMenu(Action action)
        {
            _onOpenMenu = action;
        }

        public void SetOnSettingsMenu(Action action)
        {
            _onSettingsMenu = action;
        }

        public void SetOnExitMenu(Action action)
        {
            _onExitMenu = action;
        }

        private bool disposed;
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            // Restore original window procedure
            if (_oldWndProc != IntPtr.Zero && _windowHandle != IntPtr.Zero)
            {
                SetWindowLongPtr(_windowHandle, GWL_WNDPROC, _oldWndProc);
            }

            Shell_NotifyIcon(NotifyIconAction.NIM_DELETE, ref _iconData);

            if (_iconData.hIcon != IntPtr.Zero)
            {
                DestroyIcon(_iconData.hIcon);
            }
        }

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr hIcon);

        private enum NotifyIconAction
        {
            NIM_ADD = 0x00000000,
            NIM_MODIFY = 0x00000001,
            NIM_DELETE = 0x00000002,
        }

        [Flags]
        private enum NotifyIconFlags
        {
            NIF_MESSAGE = 0x00000001,
            NIF_ICON = 0x00000002,
            NIF_TIP = 0x00000004,
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct NOTIFYICONDATA
        {
            public int cbSize;
            public IntPtr hWnd;
            public int uID;
            public NotifyIconFlags uFlags;
            public uint uCallbackMessage;
            public IntPtr hIcon;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string szTip;
        }
    }
}
