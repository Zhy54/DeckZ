using CommunityToolkit.WinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using DeckZ.Classes;
using DeckZ.Controls.GridViewItems;
using System;

namespace DeckZ
{
    /// <summary>
    /// UI management partial class for MainWindow
    /// </summary>
    public sealed partial class MainWindow
  {
        // Track if settings window is already open
        
        private bool restoringScale;
        private DeckZ.Controls.WindowEdgeActions edgeActions;

        private void InitializeEdgeActions()
        {
            edgeActions = new DeckZ.Controls.WindowEdgeActions();
            EdgeActionsHost.Content = edgeActions;
            TitleBarRow.SizeChanged += (_, _) => UpdateCaptionLayout();
            EdgeActionsHost.Loaded += async (_, _) => await RefreshEdgeAccountAsync();
            Activated += async (_, args) =>
            {
                if (EdgeActionsHost.IsLoaded && args.WindowActivationState != WindowActivationState.Deactivated)
                    await RefreshEdgeAccountAsync();
            };
            foreach (var button in new[] { SettingsButton, CloseButton })
            {
                button.Width = button.Height = DeckZ.Controls.WindowEdgeActions.ButtonSize;
                button.MinWidth = 0;
                button.Margin = new Thickness(DeckZ.Controls.WindowEdgeActions.ButtonGap, 0, 0, 0);
            }
        }

        internal void RefreshEdgeVisibility() => UpdateCaptionLayout();

        internal System.Threading.Tasks.Task RefreshEdgeAccountAsync()
        {
            RefreshEdgeVisibility();
            return edgeActions.RefreshAsync();
        }

        internal void UpdateWindowTitle()
        {
            var title = LocalizationManager.GetString("AppTitle");
            var suffix = ProfileStore.Options.WindowTitleSuffix?.Trim();
            if (!string.IsNullOrEmpty(suffix)) title += " - " + suffix;
            if (ProfileLocation.Current.IsTest) title += " " + ProfileLocation.TrialVersion;
            AppTitleBar.Title = title;
            Title = ProfileLocation.Current.IsTest ? title + " [TEST]" : title;
            ToolTipService.SetToolTip(AppTitleBar, Title);
        }

        /// <summary>
   /// Initialize UI text from localized resources
        /// </summary>
  private void InitializeLocalizedUI()
     {
       try
       {
      System.Diagnostics.Debug.WriteLine("[MainWindow.UI] Initializing localized UI...");
 
            UpdateWindowTitle();
            edgeActions.Localize();
            UpdatePinButton();
   
   // Set SearchBox placeholder
  string searchPlaceholder = LocalizationManager.GetString("SearchPlaceholder");
      System.Diagnostics.Debug.WriteLine($"[MainWindow.UI] SearchPlaceholder: {searchPlaceholder}");
       SearchBox.PlaceholderText = searchPlaceholder;
       ToolTipService.SetToolTip(FindButton, searchPlaceholder + " (Ctrl+F)");
       Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(FindButton, searchPlaceholder);
       var back = LocalizationManager.GetString("SearchBack");
       ToolTipService.SetToolTip(BackSearch, back);
       Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(BackSearch, back);
       ResultsTitle.Text = LocalizationManager.GetString("ResultsTitle");
       ResultName.Text = LocalizationManager.GetString("ResultName");
       ResultSource.Text = LocalizationManager.GetString("ResultSource");
       if (showingResults) RenderSearch();
       var hint = LocalizationManager.GetString("SearchHint");
       ToolTipService.SetToolTip(SearchBox, hint);
       Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(SearchBox, searchPlaceholder);
       Microsoft.UI.Xaml.Automation.AutomationProperties.SetHelpText(SearchBox, hint);
       
       static void LabelAddButton(Button button, string key)
       {
           var label = LocalizationManager.GetString(key);
           ToolTipService.SetToolTip(button, label);
           Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, label);
       }
       LabelAddButton(AddFileBtn, "AddFileButton");
       LabelAddButton(AddFolderBtn, "AddFolderButton");
       LabelAddButton(AddWebsiteBtn, "AddWebsiteButton");

      // Set tooltips
Microsoft.UI.Xaml.Controls.ToolTipService.SetToolTip(SettingsButton, LocalizationManager.GetString("TooltipSettings"));
   Microsoft.UI.Xaml.Controls.ToolTipService.SetToolTip(CloseButton, LocalizationManager.GetString("TooltipClose"));
   
    // Set empty notice text
      if (EmptyNotice != null && EmptyNotice.Children.Count >= 3)
         {
      if (EmptyNotice.Children[1] is TextBlock titleBlock)
      {
    titleBlock.Text = LocalizationManager.GetString("EmptyNoticeTitle");
 }
    if (EmptyNotice.Children[2] is TextBlock messageBlock)
          {
   messageBlock.Text = LocalizationManager.GetString("EmptyNoticeMessage");
  }
          }
      
        // Set drag-drop interface text
        if (DragDropInterface != null && DragDropInterface.Children.Count > 0)
    {
  if (DragDropInterface.Children[0] is StackPanel dragPanel && dragPanel.Children.Count >= 2)
            {
     if (dragPanel.Children[1] is TextBlock dragText)
 {
          dragText.Text = LocalizationManager.GetString("DragDropMessage");
                }
            }
 }
        
  // Set loading dialog text
        if (LoadingDialog != null && LoadingDialog.Children.Count > 0)
        {
            // Navigate through the Border -> StackPanel structure
         if (LoadingDialog.Children[0] is Border loadingBorder && 
         loadingBorder.Child is StackPanel outerPanel && 
           outerPanel.Children.Count >= 2 &&
    outerPanel.Children[1] is StackPanel textPanel && 
   textPanel.Children.Count >= 2)
    {
 if (textPanel.Children[0] is TextBlock loadingTitle)
     {
  loadingTitle.Text = LocalizationManager.GetString("LoadingTitle");
      }
                if (textPanel.Children[1] is TextBlock loadingSubtitle)
        {
  loadingSubtitle.Text = LocalizationManager.GetString("LoadingSubtitle");
          }
     }
    }

        UpdateIconScaleTooltips();
        RefreshSizePresets();

        System.Diagnostics.Debug.WriteLine("[MainWindow.UI] Localized UI initialized successfully");
 }
   catch (Exception ex)
  {
  System.Diagnostics.Debug.WriteLine($"[MainWindow.UI] Error initializing localized UI: {ex.Message}\n{ex.StackTrace}");
   }
   }

 /// <summary>
        /// Method that updates the UI based on the UserSettingsClass
        /// </summary>
        private void UpdateUIFromSettings()
        {
            RefreshGridItems();

            bool full = UserSettingsClass.UseFullscreen == true;
            ExtendsContentIntoTitleBar = !full;
            AppTitleBar.Visibility = PinButton.Visibility = full ? Visibility.Collapsed : Visibility.Visible;
            CloseButton.Visibility = full ? Visibility.Visible : Visibility.Collapsed;
            SearchHeader.Margin = full ? new Thickness(12, 0, 12, 0) : new Thickness(8, 0, 0, 0);
            if (!full) SetTitleBar(AppTitleBar);
            AppWindow.SetPresenter(full ? Microsoft.UI.Windowing.AppWindowPresenterKind.FullScreen
                                        : Microsoft.UI.Windowing.AppWindowPresenterKind.Default);

            // Apply after switching presenter, including when leaving fullscreen.
            UpdateCaptionLayout();
            ApplyPinState();
            ApplyWindowLock();

    // Align the GridView (Update from GridPosition)
            ApplyGridAlignment();
        }

        private void Root_Changed(XamlRoot sender, XamlRootChangedEventArgs args)
        {
            UpdateCaptionLayout();
            if (CurrentView.IsList) ApplyListLayout();
        }

        private void UpdateCaptionLayout()
        {
            if (Container.XamlRoot == null || edgeActions == null || TitleBarRow.ActualWidth <= 0) return;
            var bar = AppWindow.TitleBar;
            double scale = Container.XamlRoot.RasterizationScale;
            bool full = CloseButton.Visibility == Visibility.Visible;
            double inset = full ? 0 : Math.Ceiling(bar.RightInset / scale);
            CaptionInset.Width = new GridLength(inset);
            if (!full && bar.Height > 0) PinButton.Height = Math.Min(AppTitleBar.Height, bar.Height / scale);

            // Budget from the whole row, never from a previous measurement of the search box.
            var margin = SearchHeader.Margin;
            double available = TitleBarRow.ActualWidth - inset - margin.Left - margin.Right
                - (full ? 0 : PinButton.Width);
            double titleLimit = edgeActions.Resize(available, full);
            AppTitleBar.MaxWidth = titleLimit;
        }

        private void PinButton_Click(object sender, RoutedEventArgs e)
        {
            UserSettingsClass.AlwaysOnTop = PinButton.IsChecked == true;
            ApplyPinState();
            try { UserSettingsClass.WriteSettingsFile(); preferences?.QueuePageRefresh(); }
            catch (Exception error)
            {
                UserSettingsClass.AlwaysOnTop = !UserSettingsClass.AlwaysOnTop;
                ApplyPinState();
                Notice(LocalizationManager.GetString("SettingsTitle"), error.Message);
            }
        }

        private void ApplyPinState()
        {
            UIFunctionsClass.SetTopmost(this, UserSettingsClass.AlwaysOnTop);
            UpdatePinButton();
        }

        private void UpdatePinButton()
        {
            bool pinned = UserSettingsClass.AlwaysOnTop;
            PinButton.IsChecked = pinned;
            PinHead.Fill = pinned
                ? new Microsoft.UI.Xaml.Media.SolidColorBrush(Windows.UI.Color.FromArgb(255, 145, 145, 145))
                : null;
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(PinButton,
                LocalizationManager.GetString("SettingsAlwaysOnTopHeader"));
            ToolTipService.SetToolTip(PinButton, LocalizationManager.GetString(
                pinned ? "TooltipUnpinWindow" : "TooltipPinWindow"));
        }

        private void RefreshItem(object item)
        {
            if (item is UserControl control && control.Content is Border frame)
                frame.MaxWidth = CurrentView.IsList || CurrentView.IsFree || CurrentIcons.Alignment != "FixedColumns"
                    ? double.PositiveInfinity : tileLimit;
            if (item is GridViewTile tile)
            {
                tile.SetListAppearance(CurrentView.IsList ? CurrentView : null, listColumnWidth);
                if (tile.Size == UserSettingsClass.GridScale) tile.RefreshAppearance();
                else tile.Size = UserSettingsClass.GridScale;
            }
            else if (item is GridViewTileGroup group)
            {
                if (group.Size == UserSettingsClass.GridScale) group.RefreshAppearance();
                else group.Size = UserSettingsClass.GridScale;
                group.SetListAppearance(CurrentView.IsList ? CurrentView : null, listColumnWidth);
                if (!CurrentView.IsList)
                    foreach (var child in group.Items) RefreshItem(child);
            }
        }

        internal void RefreshGridItems()
        {
            foreach (var item in ItemsGridView.Items) RefreshItem(item);
        }

        // Keep the final row reachable above the 50 DIP toolbar and its bottom inset.
        private const double ToolbarClearance = 72;
        private ItemsWrapGrid _fixedColumnsPanel;
        private int previousColumns;
        private double previousTile;
        private double tileLimit = double.PositiveInfinity;

        private void SetTileLimit(double value)
        {
            if (tileLimit == value) return;
            tileLimit = value;
            foreach (var item in ItemsGridView.Items) LimitTile(item);
        }

        private void LimitTile(object item)
        {
            if (item is UserControl { Content: Border border })
                border.MaxWidth = tileLimit;
        }

        internal void ApplyGridAlignment()
        {
            if (CurrentView.IsFree)
            {
                LeaveListLayout();
                EnableBoard();
                return;
            }
            LeaveBoard();
            if (CurrentView.IsList)
            {
                ApplyListLayout();
                return;
            }

            LeaveListLayout();
            if (CurrentIcons.Alignment == "FixedColumns")
            {
                ItemsGridView.HorizontalAlignment = HorizontalAlignment.Stretch;
                ItemsGridView.Width = double.NaN;
                ItemsGridView.Padding = new Thickness(0);
                ItemsGridView.ItemsPanel = (ItemsPanelTemplate)GridViewBackground.Resources["FixedColumnsPanel"];
                ScrollViewerExtensions.SetVerticalScrollBarMargin(ItemsGridView, new Thickness(0));
                if (_fixedColumnsPanel != null)
                    SizeFixedColumns(_fixedColumnsPanel);
                return;
            }

            if (ItemsGridView.ReadLocalValue(ItemsControl.ItemsPanelProperty) != DependencyProperty.UnsetValue)
            {
                _fixedColumnsPanel = null;
                previousColumns = 0;
                SetTileLimit(double.PositiveInfinity);
                ItemsGridView.ClearValue(ItemsControl.ItemsPanelProperty);
                ItemsGridView.ClearValue(Control.PaddingProperty);
            }
            ItemsGridView.Margin = new Thickness(20, 10, 20 - CurrentIcons.GapX, ToolbarClearance);

            if (CurrentIcons.Alignment == "Center")
                AlignGridViewCenter();
            else
                AlignGridViewLeft();
        }

        private void FixedColumnsPanel_Loaded(object sender, RoutedEventArgs e)
        {
            if (CurrentView.IsList || CurrentView.IsFree) return;
            _fixedColumnsPanel = (ItemsWrapGrid)sender;
            SizeFixedColumns(_fixedColumnsPanel);
        }

        private void GridViewBackground_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (CurrentView.IsFree) { ItemsGridView.ItemsPanelRoot?.InvalidateMeasure(); return; }
            if (CurrentView.IsList)
                ApplyListLayout();
            else if (CurrentIcons.Alignment == "FixedColumns" && _fixedColumnsPanel != null)
                SizeFixedColumns(_fixedColumnsPanel);
            else if (CurrentIcons.Alignment == "Center") AlignGridViewCenter();
        }

        private void SizeFixedColumns(ItemsWrapGrid panel)
        {
            double width = GridViewBackground.ActualWidth;
            if (width <= 0) return;

            var icons = CurrentIcons;
            double tileWidth = icons.TileWidth(UserSettingsClass.GridScale);
            var layout = BalancedColumns.Measure(width, tileWidth,
                GridViewBackground.XamlRoot?.RasterizationScale ?? 1,
                previousTile == tileWidth + icons.GapX ? previousColumns : 0, icons.GapX);
            previousColumns = layout.Columns;
            previousTile = tileWidth + icons.GapX;
            double left = layout.Left;
            SetTileLimit(layout.Pitch - icons.GapX);
            panel.ItemWidth = layout.Pitch;
            panel.MaximumRowsOrColumns = layout.Columns;
            // The trailing margin belongs to the spacing between tiles. Do not
            // wrap a whole column just because the final empty margin overhangs.
            ItemsGridView.Margin = new Thickness(left, 10, -icons.GapX, ToolbarClearance);
        }

        /// <summary>
/// Method that aligns the ItemsGridView to the left
        /// </summary>
        private void AlignGridViewLeft()
        {
    ItemsGridView.HorizontalAlignment = HorizontalAlignment.Stretch;

     // Fix the width of the ItemsGridView to take up the entire space available
    ItemsGridView.Width = double.NaN;

 // Adjust scrollbar margins as well
        ScrollViewerExtensions.SetVerticalScrollBarMargin(ItemsGridView, new Thickness(0, 0, 0, 0));
        }

    private void AlignGridViewCenter()
  {
 ItemsGridView.HorizontalAlignment = HorizontalAlignment.Center;

            // Fix the width of the ItemsGridView to perfectly match the row of GridViewTiles/GridViewTileGroups
            // Since the ItemsGridView has HorizontalAlignment = Center, this will thus center the ItemsGridView
  // Use the same horizontal step as snapping and fixed columns.
            double cell = CurrentIcons.Pitch(UserSettingsClass.GridScale);
            double available = Math.Max(0, GridViewBackground.ActualWidth - 40 + CurrentIcons.GapX);
            ItemsGridView.Width = available < cell ? double.NaN : Math.Floor(available / cell) * cell;

       // Adjust scrollbar margins as well
            ScrollViewerExtensions.SetVerticalScrollBarMargin(ItemsGridView, new Thickness(0, 0, -20, 0));
        }

        /// <summary>
      /// Create Icon Scale Slider dynamically to avoid XAML compiler bug
 /// </summary>
        private void UpdateIconScaleTooltips()
        {
            if (IconScaleSlider != null)
                ToolTipService.SetToolTip(IconScaleSlider, LocalizationManager.GetString("IconScale_AdjustTooltip"));
            if (ScaleValueText != null)
            {
                var tip = LocalizationManager.GetString("ScaleInput");
                ToolTipService.SetToolTip(ScaleValueText, tip);
                Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(ScaleValueText, tip);
            }
        }

        private void CreateIconScaleSlider()
        {
            IconScaleSlider = new Slider
            {
                Width = 88, MinWidth = 0, VerticalAlignment = VerticalAlignment.Center,
                Minimum = 0.25, Maximum = 6, Value = UserSettingsClass.GridScale,
                StepFrequency = 0.05, SmallChange = 0.05, TickFrequency = 0.05
            };
            ScaleValueText = new TextBox
            {
                Width = 88, Height = 32, MinWidth = 0, FontSize = 13,
                Padding = new Thickness(6,4,4,4), VerticalAlignment = VerticalAlignment.Center,
                Text = $"{IconScaleSlider.Value:F2}×"
            };
            ScaleValueText.GotFocus += (_,_) => {
                ScaleValueText.Text = $"{IconScaleSlider.Value:F2}";
                ScaleValueText.SelectAll();
            };
            ScaleValueText.LostFocus += (_,_) => CommitScale();
            ScaleValueText.KeyDown += (_,e) => {
                if (e.Key is not (Windows.System.VirtualKey.Enter or Windows.System.VirtualKey.Escape)) return;
                e.Handled = true;
                if (e.Key == Windows.System.VirtualKey.Escape) ScaleValueText.Text = $"{IconScaleSlider.Value:F2}×";
                else CommitScale();
                IconScaleSlider.Focus(FocusState.Programmatic);
            };
            IconScaleSlider.ValueChanged += IconScaleSlider_ValueChanged;
            UpdateIconScaleTooltips();
            IconScaleContainer.Children.Add(IconScaleSlider);
            IconScaleContainer.Children.Add(ScaleValueText);
            CreateSizePresets();
        }

        private void CommitScale()
        {
            var text = ScaleValueText.Text.Trim().TrimEnd('x','X','×').Replace(',', '.');
            bool percent = text.EndsWith('%');
            if (double.TryParse(percent ? text[..^1] : text, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var value))
            {
                if (percent) value /= 100;
                if (value >= 0.25 && value <= 6) IconScaleSlider.Value = Math.Round(value,2);
            }
            ScaleValueText.Text = $"{IconScaleSlider.Value:F2}×";
        }

        private void IconScaleSlider_ValueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
        {
            double scale = Math.Round(IconScaleSlider.Value, 2);
            ScaleValueText.Text = $"{scale:F2}×";
            if (restoringScale || scale == UserSettingsClass.GridScale) return;

        // Update UserSettingsClass
        double previous = UserSettingsClass.GridScale;
        UserSettingsClass.GridScale = scale;
        try { UserSettingsClass.WriteSettingsFile(); }
        catch (Exception error)
        {
            UserSettingsClass.GridScale = previous;
            restoringScale = true;
            try { IconScaleSlider.Value = previous; }
            finally { restoringScale = false; }
            Notice(LocalizationManager.GetString("SettingsTitle"), error.Message);
            return;
        }
    
            RefreshGridItems();

          // Re-align the GridView
            ApplyGridAlignment();
        }

        /// <summary>
        /// Handle Ctrl + Mouse Wheel for icon scaling
        /// </summary>
        private void Container_PointerWheelChanged(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
     {
         try
            {
   var pointer = e.GetCurrentPoint(Container);
      var properties = pointer.Properties;
   
         // Check if Ctrl key is pressed
          var ctrlPressed = Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(Windows.System.VirtualKey.Control)
  .HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);

   if (ctrlPressed && IconScaleSlider != null)
    {
        // Prevent default scrolling behavior
        e.Handled = true;
       
       // Get mouse wheel delta (positive = scroll up, negative = scroll down)
      int wheelDelta = properties.MouseWheelDelta;
     
         // Calculate new scale value
               // Each wheel "click" changes by 0.1
      double scaleChange = (wheelDelta > 0) ? 0.1 : -0.1;
     double newScale = Math.Round(IconScaleSlider.Value + scaleChange, 2);
   
 // Clamp to min/max values
     newScale = Math.Max(0.25, Math.Min(6.00, newScale));
   
  // Update slider (which will trigger ValueChanged event)
        IconScaleSlider.Value = newScale;
            }
        }
         catch (Exception ex)
    {
   System.Diagnostics.Debug.WriteLine($"Error handling mouse wheel: {ex}");
   }
        }

    /// <summary>
        /// Handle Ctrl + Mouse Wheel on ItemsGridView (for backward compatibility)
     /// </summary>
        private void ItemsGridView_PointerWheelChanged(object sender, Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e)
     {
            // Delegate to Container handler
 Container_PointerWheelChanged(sender, e);
        }

    private void SettingsButton_Click(object sender, RoutedEventArgs e) => OpenSettings();

    internal void OpenSettings(bool pageView = false) => ShowManager(pageView ? "views" : "settings");

        // Close button in fullscreen mode
        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            if (UserSettingsClass.KeepInTaskbar)
            {
                MinimizeOrHide();
                return;
            }

            QuitLauncher();
    }

        // When window resized
        private void WindowEx_SizeChanged(object sender, WindowSizeChangedEventArgs args)
        {
     // Align the GridView (Update from GridPosition)
            ApplyGridAlignment();
        }
    }
}
