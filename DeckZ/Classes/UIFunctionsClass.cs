using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using System;
using System.Diagnostics;
using WinUIEx.Messaging;

namespace DeckZ.Classes
{
    /// <summary>
    /// Class that handles all methods and variables relating to controlling the user interface of DeckZ
    /// </summary>
    public static class UIFunctionsClass
    {
        

        /// <summary>
        /// Method that sets the window background material (Mica, Acrylic, or Solid Color) of a window
        /// </summary>
        /// <param name="window">Window to apply background to</param>
        /// <param name="gridFallbackBrush">Fallback SolidColorBrush in the XAML of the window</param>

        public static void SetWindowBackground(Window window, SolidColorBrush gridFallbackBrush)
        {
            // Configure either Mica or Acrylic background, depending on which is available
            if (Microsoft.UI.Composition.SystemBackdrops.MicaController.IsSupported())
            {
                MicaBackdrop micaBackdrop = new MicaBackdrop();
                micaBackdrop.Kind = Microsoft.UI.Composition.SystemBackdrops.MicaKind.Base;
                window.SystemBackdrop = micaBackdrop;

            }
            else if (Microsoft.UI.Composition.SystemBackdrops.DesktopAcrylicController.IsSupported())
            {
                DesktopAcrylicBackdrop DesktopAcrylicBackdrop = new DesktopAcrylicBackdrop();
                window.SystemBackdrop = DesktopAcrylicBackdrop;
                gridFallbackBrush.Opacity = 0.2;
            }
            else
            {
                // Load fallback background colour
                gridFallbackBrush.Opacity = 1.0;
            }
        }

        /// <summary>
        /// Sets the icon of a window to use the DeckZ ico file
        /// </summary>
        /// <param name="window">Window to set the icon of</param>
        public static void SetWindowIcon(Window window)
        {
            AppWindow appWindow = window.AppWindow;
            appWindow.SetIcon(@"Resources\icon.ico");
        }

        /// <summary>
        /// Method that shows a window as a modal window, similar to ShowDialog() in WPF
        /// </summary>
        /// <param name="modalWindow">Window to show as the modal window</param>
        /// <param name="parentWindow">Parent window of the modal window</param>
        public static void CreateModalWindow(Window modalWindow, Window parentWindow)
        {
            // Disable parent window using Win32 API
            Shell32.EnableWindow(WinRT.Interop.WindowNative.GetWindowHandle(parentWindow), false);

            // Set modal window to always on top (above parent, even if parent has always on top)
            if (modalWindow is WinUIEx.WindowEx modalWindowEx)
            {
                modalWindowEx.IsAlwaysOnTop = true;
            }
            
            // Enable parent window when the modalWindow is closed
            modalWindow.Closed += (s, e) => Shell32.EnableWindow(WinRT.Interop.WindowNative.GetWindowHandle(parentWindow), true);
            modalWindow.Activate();
        }

        /// <summary>
        /// Method to prevent a window from maximising, even if the user double clicks on the titlebar
        /// </summary>
        /// <param name="window">Window to prevent from maximising</param>
        public static void PreventWindowMaximise(Window window)
        {
            // Use WinUIEx to intercept the WM_NCLBUTTONDBLCLK event
            var monitor = new WindowMessageMonitor(window);
            monitor.WindowMessageReceived += (s, e) =>
            {
                int WM_NCLBUTTONDBLCLK = 0x00A3;

                if (e.Message.MessageId == WM_NCLBUTTONDBLCLK)
                {
                    e.Handled = true;
                    e.Result = IntPtr.Zero;
                }
            };
        }

        /// <summary>
        /// Method to bring a window to front and activate it
        /// </summary>
        /// <param name="window">Window to bring to front</param>
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        public static bool IsForeground(Window window) =>
            GetForegroundWindow() == WinRT.Interop.WindowNative.GetWindowHandle(window);

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

        // FullScreenPresenter does not expose OverlappedPresenter.IsAlwaysOnTop.
        public static void SetTopmost(Window window, bool enabled)
        {
            const uint SWP_NOSIZE = 1, SWP_NOMOVE = 2, SWP_NOACTIVATE = 0x10;
            var insertAfter = new IntPtr(enabled ? -1 : -2); // HWND_TOPMOST / HWND_NOTOPMOST
            SetWindowPos(WinRT.Interop.WindowNative.GetWindowHandle(window), insertAfter,
                0, 0, 0, 0, SWP_NOSIZE | SWP_NOMOVE | SWP_NOACTIVATE);
        }

        private const int SW_MINIMIZE = 6;
        private const int SW_RESTORE = 9;

        public static bool IsWindowMinimized(Window window)
        {
            return IsIconic(WinRT.Interop.WindowNative.GetWindowHandle(window));
        }

        public static void MinimizeWindow(Window window)
        {
            ShowWindow(WinRT.Interop.WindowNative.GetWindowHandle(window), SW_MINIMIZE);
        }

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct LastInputInfo { internal uint Size, Time; }
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool GetLastInputInfo(ref LastInputInfo input);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool IsWindowEnabled(IntPtr handle);
        internal static bool CanActivate(Window window) => IsWindowEnabled(WinRT.Interop.WindowNative.GetWindowHandle(window));

        internal static uint LastInput()
        {
            var input = new LastInputInfo { Size = (uint)System.Runtime.InteropServices.Marshal.SizeOf<LastInputInfo>() };
            return GetLastInputInfo(ref input) ? input.Time : 0;
        }

        internal static void RaiseLauncher(Window window)
        {
            var handle = WinRT.Interop.WindowNative.GetWindowHandle(window);
            if (!IsWindowEnabled(handle)) return;
            if (IsIconic(handle)) ShowWindow(handle, SW_RESTORE);
            window.Activate();
            RaiseWithinBand(window);
            if (GetForegroundWindow() != handle) SetForegroundWindow(handle);
        }

        internal static void RaiseWithinBand(Window window)
        {
            var handle = WinRT.Interop.WindowNative.GetWindowHandle(window);
            // HWND_TOP only reorders within the existing band. Keep the user's pin state.
            const uint noSizeOrMove = 3, noActivate = 0x10, noOwnerOrder = 0x200;
            SetWindowPos(handle, IntPtr.Zero, 0, 0, 0, 0, noSizeOrMove | noActivate | noOwnerOrder);
        }

        public static void BringWindowToFront(Window window)
        {
            IntPtr hWnd = WinRT.Interop.WindowNative.GetWindowHandle(window);
            ShowWindow(hWnd, SW_RESTORE);
            SetForegroundWindow(hWnd);
        }
    }
}


