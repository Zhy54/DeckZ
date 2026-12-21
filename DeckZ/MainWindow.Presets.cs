using DeckZ.Classes;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using System;
using System.IO;
using Windows.Graphics;

namespace DeckZ;

public sealed partial class MainWindow
{
    private WindowPresets presets;
    private Button saveSize;
    private readonly Button[] sizes = new Button[WindowPresets.Count];
    private readonly DispatcherTimer holdSize = new() { Interval = TimeSpan.FromMilliseconds(420) };
    private int pressedSize = -1, dropSize = -1;
    private bool draggingSize;
    private bool suppressSizeClick;
    private uint sizePointer;

    private static string PresetText(string key) => LocalizationManager.GetString("Preset" + key);

    private void CreateSizePresets()
    {
        presets = new WindowPresets(Path.Combine(UserSettingsClass.SettingsDir, "windowSizes.json"));
        var presetRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        saveSize = SizeButton();
        saveSize.Content = new FontIcon { Glyph = "\uE74E", FontSize = 15 };
        saveSize.Click += (_, _) =>
        {
            if (AppWindow.Presenter is not OverlappedPresenter { State: OverlappedPresenterState.Restored })
            {
                ShowPresetHint("Windowed");
                return;
            }
            var size = AppWindow.Size;
            CommitPreset(presets.Save(size.Width, size.Height));
        };
        AddWindowLock(presetRow);
        presetRow.Children.Add(saveSize);
        holdSize.Tick += (_, _) =>
        {
            holdSize.Stop();
            if (pressedSize < 0 || presets[pressedSize] is not { Locked: false }) return;
            draggingSize = true;
            suppressSizeClick = true;
            dropSize = pressedSize;
            HighlightDrop();
        };
        for (int i = 0; i < sizes.Length; i++)
        {
            int index = i;
            var button = sizes[i] = SizeButton();
            button.IsHoldingEnabled = false;
            button.Click += (_, _) =>
            {
                if (suppressSizeClick || presets[index] is not WindowPreset size) return;
                if (LocalOptions.Current.SizeLocked) { ShowPresetHint("UnlockFirst"); return; }
                if (AppWindow.Presenter is not OverlappedPresenter presenter)
                {
                    ShowPresetHint("Windowed");
                    return;
                }
                if (presenter.State != OverlappedPresenterState.Restored) presenter.Restore();
                AppWindow.Resize(new SizeInt32(size.Width, size.Height));
            };
            button.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler((_, e) =>
            {
                if (!e.GetCurrentPoint(button).Properties.IsLeftButtonPressed ||
                    presets[index] is not { Locked: false } || pressedSize >= 0) return;
                pressedSize = index;
                suppressSizeClick = false;
                sizePointer = e.Pointer.PointerId;
                holdSize.Start();
            }), true);
            button.AddHandler(UIElement.PointerMovedEvent, new PointerEventHandler((_, e) =>
            {
                if (pressedSize != index || e.Pointer.PointerId != sizePointer) return;
                int at = SizeAt(e);
                if (!draggingSize)
                {
                    if (at != index) holdSize.Stop();
                    return;
                }
                dropSize = at;
                var point = e.GetCurrentPoint(button).Position;
                ((StackPanel)button.Content).RenderTransform = new TranslateTransform
                {
                    X = Math.Clamp(point.X - 15, -index * 34, (sizes.Length - 1 - index) * 34),
                    Y = -12
                };
                HighlightDrop();
            }), true);
            button.AddHandler(UIElement.PointerReleasedEvent, new PointerEventHandler((_, e) =>
            {
                if (pressedSize != index || e.Pointer.PointerId != sizePointer) return;
                int at = SizeAt(e);
                bool swap = draggingSize && at >= 0 && at != index;
                CancelSizeDrag();
                if (swap) CommitPreset(presets.Swap(index, at));
            }), true);
            button.PointerCanceled += (_, _) => CancelSizeDrag();
            button.PointerCaptureLost += (_, e) =>
            {
                uint id = e.Pointer.PointerId;
                DispatcherQueue.TryEnqueue(() =>
                {
                    if (pressedSize == index && sizePointer == id) CancelSizeDrag();
                });
            };
            presetRow.Children.Add(button);
        }
        IconScaleContainer.Children.Insert(0, presetRow);
        IconScaleContainer.Children.Insert(1, new Border { Width = 1, Height = 20,
            Background = saveSize.Foreground, Opacity = 0.25, VerticalAlignment = VerticalAlignment.Center });
        RefreshSizePresets();
    }

    private async System.Threading.Tasks.Task EditPresetWidth(int index)
    {
        if (presets[index] is not { Locked: false } preset) return;
        double scale = Container.XamlRoot?.RasterizationScale ?? 1;
        var width = ListNumber(PresetText("WidthPx"), preset.Width, Math.Ceiling(MinWidth * scale), 32767);
        var dialog = new ContentDialog
        {
            XamlRoot = Content.XamlRoot,
            Title = PresetText("EditWidth"),
            PrimaryButtonText = ViewText("Apply"),
            CloseButtonText = ViewText("Cancel"),
            DefaultButton = ContentDialogButton.Primary,
            Content = width
        };
        if (await dialog.ShowAsync() == ContentDialogResult.Primary && double.IsFinite(width.Value))
            CommitPreset(presets.SetWidth(index, (int)Math.Round(width.Value)));
    }

    private static Button SizeButton() => new()
    {
        Width = 30, Height = 30, MinWidth = 0, MinHeight = 0, Padding = new Thickness(0),
        CornerRadius = new CornerRadius(5), VerticalAlignment = VerticalAlignment.Center
    };

    private int SizeAt(PointerRoutedEventArgs e)
    {
        for (int i = 0; i < sizes.Length; i++)
        {
            var p = e.GetCurrentPoint(sizes[i]).Position;
            if (p.X >= 0 && p.X < sizes[i].ActualWidth && p.Y >= 0 && p.Y < sizes[i].ActualHeight)
                return presets[i]?.Locked == true ? -1 : i;
        }
        return -1;
    }

    private void HighlightDrop()
    {
        for (int i = 0; i < sizes.Length; i++)
        {
            sizes[i].Opacity = i == pressedSize ? 0.6 : i == dropSize || presets[i] != null ? 1 : 0.42;
            sizes[i].BorderThickness = new Thickness(i == dropSize ? 3 : 1);
        }
    }

    private void CancelSizeDrag()
    {
        holdSize.Stop();
        if (pressedSize >= 0)
            ((StackPanel)sizes[pressedSize].Content).RenderTransform = null;
        pressedSize = dropSize = -1;
        draggingSize = false;
        if (suppressSizeClick) DispatcherQueue.TryEnqueue(() => suppressSizeClick = false);
        HighlightDrop();
    }

    private void ShowPresetHint(string key)
    {
        var flyout = new Flyout { Content = new TextBlock { Text = PresetText(key) } };
        flyout.ShowAt(saveSize);
    }

    private void CommitPreset(bool success)
    {
        if (success) RefreshSizePresets();
        else ShowPresetHint("Error");
    }

    private static void DescribeSize(Button button, string label)
    {
        ToolTipService.SetToolTip(button, label);
        AutomationProperties.SetName(button, label);
    }

    private void RefreshSizePresets()
    {
        if (presets == null) return;
        ApplyWindowLock();
        saveSize.IsEnabled = !presets.Unreadable && presets.Free >= 0;
        DescribeSize(saveSize, PresetText(presets.Unreadable ? "Error" : presets.Free < 0 ? "Full" : "Save"));
        for (int i = 0; i < sizes.Length; i++)
        {
            int index = i;
            var b = sizes[i];
            var size = presets[i];
            b.IsEnabled = size != null;
            b.Opacity = size == null ? 0.42 : 1;
            var content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2 };
            content.Children.Add(new TextBlock { Text = (i + 1).ToString(), FontSize = 13 });
            if (size?.Locked == true)
                content.Children.Add(new FontIcon { Glyph = "\uE72E", FontSize = 10 });
            b.Content = content;
            b.ContextFlyout = null;
            if (size == null)
            {
                DescribeSize(b, $"{i + 1} · {PresetText("Empty")}");
                continue;
            }
            DescribeSize(b, $"{i + 1} · {size.Width} × {size.Height}\n" +
                PresetText(size.Locked ? "Locked" : "Use"));
            var menu = new MenuFlyout();
            var toggle = new MenuFlyoutItem { Text = PresetText(size.Locked ? "UnlockSlot" : "LockSlot") };
            toggle.Click += (_, _) => CommitPreset(presets.ToggleLock(index));
            var width = new MenuFlyoutItem { Text = PresetText("EditWidth"), IsEnabled = !size.Locked };
            width.Click += async (_, _) => await EditPresetWidth(index);
            menu.Items.Add(width);
            menu.Items.Add(toggle);
            var remove = new MenuFlyoutItem { Text = PresetText("Delete"), IsEnabled = !size.Locked };
            remove.Click += (_, _) => CommitPreset(presets.Delete(index));
            menu.Items.Add(remove);
            b.ContextFlyout = menu;
        }
    }
}
