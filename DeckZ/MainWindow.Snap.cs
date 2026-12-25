using System;
using System.Linq;
using System.Runtime.InteropServices;
using DeckZ.Classes;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using WinUIEx.Messaging;
using Microsoft.UI.Xaml.Media.Animation;

namespace DeckZ;

public sealed partial class MainWindow
{
    WindowMessageMonitor sizingMonitor;

    static double CaptureRange => LocalOptions.Current.SnapCapture / 100d;
    static double ReleaseRange => LocalOptions.Current.SnapRelease / 100d;
    int snappedColumns, snappedRows;
    (double Width, double Height, double Scale)? dragFrame;
    readonly DispatcherTimer snapDismiss = new() { Interval = TimeSpan.FromMilliseconds(600) };
    readonly Storyboard snapFlash = new();
    readonly Windows.UI.ViewManagement.UISettings snapPreferences = new();

    void InitializeSnap()
    {
        snapDismiss.Tick += (_, _) => ResetSnap();
        void Animate(DependencyObject target, string property, double from, double to)
        {
            var animation = new DoubleAnimation
            {
                From = from, To = to, Duration = TimeSpan.FromMilliseconds(270),
                EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
            };
            Storyboard.SetTarget(animation, target);
            Storyboard.SetTargetProperty(animation, property);
            snapFlash.Children.Add(animation);
        }
        Animate(SnapScale, "ScaleX", 1.14, 1);
        Animate(SnapScale, "ScaleY", 1.14, 1);
        Animate(SnapPulse, "Opacity", 1, 0);
        sizingMonitor = new WindowMessageMonitor(this);
        sizingMonitor.WindowMessageReceived += (_, e) =>
        {
            const int WM_SIZING = 0x0214, WM_ENTERSIZEMOVE = 0x0231, WM_EXITSIZEMOVE = 0x0232, WM_CANCELMODE = 0x001F;
            if (e.Message.MessageId is WM_ENTERSIZEMOVE or WM_CANCELMODE)
            {
                dragFrame = null;
                ResetSnap();
            }
            if (e.Message.MessageId == WM_EXITSIZEMOVE)
            {
                dragFrame = null;
                snappedColumns = snappedRows = 0;
                if (SnapHint.Visibility == Visibility.Visible) snapDismiss.Start();
            }
            if (e.Message.MessageId != WM_SIZING || e.Message.LParam == IntPtr.Zero) return;
            var rect = Marshal.PtrToStructure<ResizeRect>(e.Message.LParam);
            if (!SnapEdges((int)e.Message.WParam, ref rect)) return;
            Marshal.StructureToPtr(rect, e.Message.LParam, false);
            e.Result = 1;
            e.Handled = true;
        };
        Closed += (_, _) => { snapDismiss.Stop(); sizingMonitor.Dispose(); };
    }

    void ResetSnap()
    {
        snappedColumns = snappedRows = 0;
        if (SnapHint.Visibility == Visibility.Collapsed) return;
        snapDismiss.Stop();
        snapFlash.Stop();
        SnapHint.Visibility = Visibility.Collapsed;
    }

    void IndicateSnap(int columns, int rows, bool left, bool top)
    {
        bool acquired = (columns != 0 && columns != snappedColumns) ||
                        (rows != 0 && rows != snappedRows);
        snappedColumns = columns;
        snappedRows = rows;
        bool x = columns != 0, y = rows != 0;
        Thickness Edges(double n) => new(x && left ? n : 0, y && top ? n : 0,
                                         x && !left ? n : 0, y && !top ? n : 0);
        SnapEdgesLight.BorderThickness = Edges(4);
        SnapPulse.BorderThickness = Edges(14);
        SnapState.Text = LocalizationManager.GetString(x && y ? "SnapBoth" : x ? "SnapWidth" : "SnapHeight");
        snapDismiss.Stop();
        SnapHint.Visibility = Visibility.Visible;
        if (acquired && snapPreferences.AnimationsEnabled)
        {
            snapFlash.Stop();
            snapFlash.Begin();
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    struct ResizeRect { public int Left, Top, Right, Bottom; }

    // Work in physical pixels for WM_SIZING. Round only the final target.
    static (int Cells, int Target, bool Near) SnapAxis(int proposed, double chrome, double pitch, double minimum, int held = 0, double minimumCapturePixels = 0)
    {
        double units = (proposed - chrome) / pitch;
        int firstAllowed = Math.Max(1, (int)Math.Ceiling((minimum - chrome - 1) / pitch));
        int cells = Math.Max(firstAllowed, (int)Math.Round(units));
        int target = (int)Math.Ceiling(chrome + cells * pitch - .0001);
        // Once latched, give the pointer more travel before releasing this axis.
        // A jump to a different cell must still meet the narrower entry threshold.
        double tolerance = cells == held ? ReleaseRange : CaptureRange;
        return (cells, target, Math.Abs(proposed - (chrome + cells * pitch)) <= Math.Max(minimumCapturePixels, tolerance * pitch) + 1e-7 && target >= minimum);
    }

    bool SnapEdges(int edge, ref ResizeRect rect)
    {
        if (!ShowingItems || CurrentView.IsFree || !LocalOptions.Current.SnapGrid || LocalOptions.Current.SizeLocked ||
            AppWindow.Presenter is not OverlappedPresenter { State: OverlappedPresenterState.Restored } ||
            GridViewBackground.XamlRoot == null || GridViewBackground.ActualWidth <= 0) { ResetSnap(); return false; }
        bool listMode = CurrentView.IsList;
        var panel = ItemsGridView.ItemsPanelRoot as Panel;
        if (!listMode && panel == null) { ResetSnap(); return false; }

        bool left = edge is 1 or 4 or 7, right = edge is 2 or 5 or 8;
        bool top = edge is 3 or 4 or 5, bottom = edge is 6 or 7 or 8;
        double scale = GridViewBackground.XamlRoot.RasterizationScale;
        var item = panel?.Children.OfType<GridViewItem>().FirstOrDefault(i => i.ActualHeight > 0);
        var margin = ItemsGridView.Margin;
        double pitch = UserSettingsClass.GridPosition == "FixedColumns" || item == null
            ? Math.Ceiling(UserSettingsClass.ScaledTileWidth + 4)
            : item.ActualWidth + item.Margin.Left + item.Margin.Right;
        if (pitch <= 0) { ResetSnap(); return false; }
        double inset = UserSettingsClass.GridPosition == "FixedColumns" ? 8 : margin.Left + margin.Right;
        // Compare two measurements from the same layout pass. During a live drag
        // the native window size can already be one frame ahead of the XAML grid.
        if (dragFrame == null || dragFrame.Value.Scale != scale)
        {
            var size = AppWindow.Size;
            dragFrame = (size.Width - Container.ActualWidth * scale, size.Height - Container.ActualHeight * scale, scale);
        }
        double border = dragFrame.Value.Width + (Container.ActualWidth - GridViewBackground.ActualWidth + inset) * scale;
        double header = dragFrame.Value.Height + (Container.ActualHeight - GridViewBackground.ActualHeight + margin.Top + margin.Bottom) * scale;
        var x = SnapAxis(rect.Right - rect.Left, border, pitch * scale, MinWidth * scale, snappedColumns);
        double row = listMode ? ListRowPitch : item == null ? 0 : item.ActualHeight + item.Margin.Top + item.Margin.Bottom;
        var y = SnapAxis(rect.Bottom - rect.Top, header, Math.Max(1, row * scale), MinHeight * scale, snappedRows,
            listMode ? Math.Min(row / 3, 8 * CaptureRange / .15) * scale : 0);
        bool snapX = !listMode && (left || right) && x.Near;
        bool snapY = row > 0 && (top || bottom) && y.Near;
        if (snapX)
        {
            if (left) rect.Left = rect.Right - x.Target;
            else rect.Right = rect.Left + x.Target;
        }
        if (snapY)
        {
            if (top) rect.Top = rect.Bottom - y.Target;
            else rect.Bottom = rect.Top + y.Target;
        }
        if (!snapX && !snapY) { ResetSnap(); return false; }
        IndicateSnap(snapX ? x.Cells : 0, snapY ? y.Cells : 0, left, top);
        int cols = snapX ? x.Cells : Math.Max(1,(int)Math.Floor((rect.Right-rect.Left-border)/(pitch*scale)));
        int rows = snapY ? y.Cells : row <= 0 ? 0 : Math.Max(1,(int)Math.Floor((rect.Bottom-rect.Top-header)/(row*scale)));
        if (CurrentView.IsList && panel is ItemsWrapGrid listColumns)
            cols = listColumns.MaximumRowsOrColumns;
        SnapText.Text = LocalizationManager.GetString("SectionGrid", cols, rows)
                + $"   ·   {rect.Right - rect.Left} × {rect.Bottom - rect.Top} px";
        return true;
    }
}
