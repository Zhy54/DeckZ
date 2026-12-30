using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Windows.Storage;
using Windows.UI;
using Windows.UI.Popups;

// To learn more about WinUI, the WinUI project structure,
// and more about our project templates, see: http://aka.ms/winui-project-info.

// Because the GridViewTile may be a child of a GridViewTileGroup, which has a ContentDialog, the GridViewTile cannot implement any ContentDialogs
namespace DeckZ.Controls.GridViewItems
{
    public sealed partial class GridViewTile : UserControl
    {
        public GridViewTile()
        {
            UniqueId = Guid.NewGuid().ToString();
            Loading += (_, _) => EnsureVisual();
            Loaded += async (_, _) => await EnsureIconAsync();
            Unloaded += (_, _) => ParkIcon();
        }

        private Brush labelBrush;
        internal void EnsureVisual()
        {
            if (TilePanel != null) return;
            this.InitializeComponent();
            TileText.Text = DisplayText ?? "";
            if (labelBrush != null) TileText.Foreground = labelBrush;
            LinkedFolderImage.Visibility = IsLinkedFolder ? Visibility.Visible : Visibility.Collapsed;
            UpdateTooltip();
            TileImage.Source = ImageSource;
            RefreshAppearance();

            // For some reason, StackPanel needs a background for right tap to work
            TilePanel.Background = new SolidColorBrush(Color.FromArgb(0, 0, 0, 0));

            PointerCaptureLost += (_, e) =>
            {
                if (_middlePointer != e.Pointer.PointerId) return;
                _middlePointer = null;
                UnhighlightControl();
            };

        }

        // Declare properties that this control will have

        /// <summary>
        /// A unique GUID to identify each item in the ItemsGridView
        /// </summary>
        public string UniqueId
        {
            get => (string)GetValue(UniqueIdProperty);
            set => SetValue(UniqueIdProperty, value);
        }

        private static readonly DependencyProperty UniqueIdProperty = DependencyProperty.Register(
            nameof(UniqueId),
            typeof(string),
            typeof(GridViewTile),
            new PropertyMetadata(default(string)));


        /// <summary>
        /// Size of the control
        /// </summary>
        public double Size
        {
            get => (double)GetValue(SizeProperty);
            set => SetValue(SizeProperty, value);
        }

        private static readonly DependencyProperty SizeProperty = DependencyProperty.Register(
            nameof(Size),
            typeof(double),
            typeof(GridViewTile),
            new PropertyMetadata(default(double), new PropertyChangedCallback(OnSizeChanged)));

        private static void OnSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
            => ((GridViewTile)d).RefreshAppearance();

        private TabViewOptions listAppearance;
        private double listWidth;

        internal void SetListAppearance(TabViewOptions view, double width)
        {
            if (listAppearance == view && listWidth == width) return;
            if (listAppearance == null && view == null) return;
            if (TilePanel != null && listAppearance != null && view == null)
                TileAppearance.RestoreGrid(TilePanel, TileIconPanel, TileText);
            listAppearance = view;
            listWidth = width;
            RefreshAppearance();
        }

        internal void RefreshAppearance()
        {
            if (TilePanel == null) return;
            if (listAppearance != null)
            {
                TileText.Text = ItemCaption.Inline(DisplayText);
                TileAppearance.ApplyList(ControlBorder, TilePanel, TileIconPanel, TileText, listAppearance, listWidth);
                TileImage.Margin = new Thickness(0);
                LinkedFolderImage.Margin = new Thickness(0);
                return;
            }

            if (Size <= 0) return;
            double scale = Math.Sqrt(Size);
            TileAppearance.Apply(ControlBorder, TileText, scale, DisplayText);
            TileImage.Margin = new Thickness(0, scale * 5, 0, 0);
            TileImage.Stretch = Stretch.Uniform;
            LinkedFolderImage.Margin = new Thickness(scale * 10, scale * 5, scale * 22.5, 0);
            LinkedFolderImage.Stretch = Stretch.Uniform;
            if (TileImage.Source is BitmapImage image && image.DecodePixelWidth != (int)ControlBorder.Width)
                image.DecodePixelWidth = (int)ControlBorder.Width;
        }

        /// <summary>
        /// ImageSource object to be rendered in the control
        /// </summary>
        internal void PaintLabel(Microsoft.UI.Xaml.Media.Brush ink)
        {
            labelBrush = ink;
            if (TileText != null) TileText.Foreground = ink;
        }
        public BitmapImage ImageSource
        {
            get => (BitmapImage)GetValue(ImageSourceProperty);
            set => SetValue(ImageSourceProperty, value);
        }

        private static readonly DependencyProperty ImageSourceProperty = DependencyProperty.Register(
            nameof(ImageSource),
            typeof(BitmapImage),
            typeof(GridViewTile),
            new PropertyMetadata(default(BitmapImage), new PropertyChangedCallback(OnImageSourceChanged)));

        private static void OnImageSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            GridViewTile gridViewTile = d as GridViewTile;
            BitmapImage newImageSource = e.NewValue as BitmapImage;

            gridViewTile.generated = null;
            if (gridViewTile.TileImage == null) return;
            if (newImageSource == null) gridViewTile.TileImage.Source = null;
            else
            {
                // Manually set DecodePixelWidth for anti-aliased rendering
                newImageSource.DecodePixelWidth = (int)gridViewTile.ControlBorder.Width;
                gridViewTile.TileImage.Source = newImageSource;
            }
        }

        // Properties that allow the GridViewTile to display custom images selected by the user
        /// <summary>
        /// Path to the custom image
        /// </summary>
        public string CustomImagePath
        {
            get => (string)GetValue(CustomImagePathProperty);
            set => SetValue(CustomImagePathProperty, value);
        }

        private static readonly DependencyProperty CustomImagePathProperty = DependencyProperty.Register(
            nameof(CustomImagePath),
            typeof(string),
            typeof(GridViewTile),
            new PropertyMetadata(""));

        /// <summary>
        /// Text that is displayed below the image
        /// </summary>
        public string DisplayText
        {
            get => (string)GetValue(DisplayTextProperty);
            set => SetValue(DisplayTextProperty, value);
        }

        private static readonly DependencyProperty DisplayTextProperty = DependencyProperty.Register(
            nameof(DisplayText),
            typeof(string),
            typeof(GridViewTile),
            new PropertyMetadata(default(string), new PropertyChangedCallback(OnDisplayTextChanged)));

        private static void OnDisplayTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            GridViewTile gridViewTile = d as GridViewTile;
            string newDisplayText = e.NewValue as string;

            if (newDisplayText != null && gridViewTile.TileText != null)
            {
                // Update textblock
                gridViewTile.TileText.Text = ItemCaption.Display(newDisplayText, gridViewTile.listAppearance == null && TileAppearance.Icons.Lines == 2);
            }
        }

        private string _description = "";
        public string Description
        {
            get => _description;
            set
            {
                _description = value?.Trim() ?? "";
                UpdateTooltip();
            }
        }

        private void UpdateTooltip()
        {
            string target = string.IsNullOrWhiteSpace(Link) ? ExecutingPath : Link;
            if (TilePanel != null) ToolTipService.SetToolTip(TilePanel, _description.Length > 0 ? _description : target);
        }

        /// <summary>
        /// The actual link (path/URL) - separate from display name
        /// </summary>
        public string Link
        {
            get => (string)GetValue(LinkProperty);
            set => SetValue(LinkProperty, value);
        }

        private static readonly DependencyProperty LinkProperty = DependencyProperty.Register(
            nameof(Link),
            typeof(string),
            typeof(GridViewTile),
            new PropertyMetadata(default(string), new PropertyChangedCallback(OnLinkChanged)));

        private static void OnLinkChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
            => ((GridViewTile)d).UpdateTooltip();

        /// <summary>
        /// The item that will be executed when the tile is clicked
        /// </summary>
        internal string PresetId { get; set; }
        internal string SystemAction { get; set; }

        public string ExecutingPath
        {
            get => (string)GetValue(ExecutingPathProperty);
            set => SetValue(ExecutingPathProperty, value);
        }

        private static readonly DependencyProperty ExecutingPathProperty = DependencyProperty.Register(
            nameof(ExecutingPath),
            typeof(string),
            typeof(GridViewTile),
            new PropertyMetadata(default(string), new PropertyChangedCallback(OnExecutingPathChanged)));

        private static void OnExecutingPathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
            => ((GridViewTile)d).UpdateTooltip();

        /// <summary>
        /// Launch arguments, if necessary
        /// </summary>
        public string ExecutingArguments
        {
            get => (string)GetValue(ExecutingArgumentsProperty);
            set => SetValue(ExecutingArgumentsProperty, value);
        }

        private static readonly DependencyProperty ExecutingArgumentsProperty = DependencyProperty.Register(
            nameof(ExecutingArguments),
            typeof(string),
            typeof(GridViewTile),
            new PropertyMetadata(default(string)));


        /// <summary>
        /// Parent GridViewTileGroup that this belongs to, if applicable
        /// </summary>
        public GridViewTileGroup GroupParent
        {
            get => (GridViewTileGroup)GetValue(GroupParentProperty);
            set => SetValue(GroupParentProperty, value);
        }

        private static readonly DependencyProperty GroupParentProperty = DependencyProperty.Register(
            nameof(GroupParent),
            typeof(GridViewTileGroup),
            typeof(GridViewTile),
            new PropertyMetadata(null));

        /// <summary>
        /// Whether this item belongs to a "Linked Folder"
        /// </summary>
        public bool IsLinkedFolder
        {
            get => (bool)GetValue(IsLinkedFolderProperty);
            set => SetValue(IsLinkedFolderProperty, value);
        }

        private static readonly DependencyProperty IsLinkedFolderProperty = DependencyProperty.Register(
            nameof(IsLinkedFolder),
            typeof(bool),
            typeof(GridViewTile),
            new PropertyMetadata(false, new PropertyChangedCallback(OnIsLinkedFolderChanged)));

        private static void OnIsLinkedFolderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            GridViewTile gridViewTile = d as GridViewTile;
            if (gridViewTile.LinkedFolderImage != null)
                gridViewTile.LinkedFolderImage.Visibility = (bool)e.NewValue ? Visibility.Visible : Visibility.Collapsed;
        }

        // Methods

        /// <summary>
        /// Highlights the control by drawing a border around it
        /// </summary>
        public void HighlightControl()
        {
            EnsureVisual();
            ControlBorder.BorderBrush = Application.Current.Resources["AccentFillColorDefaultBrush"] as SolidColorBrush;
        }

        /// <summary>
        /// Unhighlights the control by removing the border around it
        /// </summary>
        public void UnhighlightControl()
        {
            if (ControlBorder != null) ControlBorder.BorderBrush = null;
        }

        /// <summary>
        /// Show the flyout to indicate that a new group can be created and highlight the control
        /// </summary>
        private MenuFlyout createIndicator;
        public void ShowCreateGroupIndicator()
        {
            if (createIndicator == null)
            {
                createIndicator = new MenuFlyout();
                createIndicator.Items.Add(new MenuFlyoutItem());
            }
            ((MenuFlyoutItem)createIndicator.Items[0]).Text = LocalizationManager.GetString("Group_CreateIndicator");
            createIndicator.ShowAt(this);
            HighlightControl();
        }

        public void HideCreateGroupIndicator()
        {
            createIndicator?.Hide();
            UnhighlightControl();
        }

        /// <summary>
        /// Method that prepares this control to be a child of a GridViewTileGroup
        /// </summary>
        public void AssociateGroup(GridViewTileGroup gridViewTileGroup)
        {
            this.GroupParent = gridViewTileGroup;
        }

        /// <summary>
        /// Method that unassociates this control with the GridViewTileGroup
        /// </summary>
        public void UnassociateGroup()
        {
            this.GroupParent = null;
        }

        // Helper functions
        /// <summary>
        /// Determines if a given path belongs to that of a file or folder
        /// </summary>
        /// <param name="path">Path of file/folder</param>
        /// <returns>Returns true if path is a folder, false otherwise</returns>
        /// <exception cref="ArgumentNullException">Thrown when no path argument is input.</exception>
        private bool IsPathDirectory(string path)
        {
            if (path == null) throw new ArgumentNullException("path");
            path = path.Trim();

            if (Directory.Exists(path))
                return true;

            if (File.Exists(path))
                return false;

            // neither file nor directory exists. guess intention

            // if has trailing slash then it's a directory
            if (new[] { "\\", "/" }.Any(x => path.EndsWith(x)))
                return true; // ends with slash

            // if has extension then its a file; directory otherwise
            return string.IsNullOrWhiteSpace(Path.GetExtension(path));
        }

        /// <summary>
        /// Method to start the process associated with this GridViewTile
        /// </summary>
        internal string ItemId { get; set; } = Guid.NewGuid().ToString("N");
        internal bool? HideAfterLaunch { get; set; }
        internal bool AllowUnavailableTarget { get; set; }

        public async Task StartAssociatedProcess(bool runAsAdmin = false, bool? minimize = null)
        {
            bool hide = App.MainWindow.HideAfterLaunch(this, minimize);
            bool launched = false;
            try
            {
                ProcessStartInfo processStartInfo = new ProcessStartInfo { FileName = ExecutingPath, UseShellExecute = true, Arguments = ExecutingArguments };
                if (runAsAdmin || SystemAction == "elevated")
                {
                    processStartInfo.Verb = "runas";
                }
                if (SystemAction == "SearchPanel")
                {
                    var result = await SystemSearchPanel.OpenAsync(hide);
                    if (result == SearchDispatch.Rejected) throw new InvalidOperationException();
                    if (hide && result == SearchDispatch.Confirmed) App.MainWindow.MinimizeAfterItemLaunch(true);
                    return;
                }
                if (!WinXCommands.TryInvoke(SystemAction))
                    Process.Start(processStartInfo);
                launched = true;
            }
            catch
            {
                // Use a MessageDialog to show the error message
                MessageDialog messageDialog = new MessageDialog(
                    LocalizationManager.GetString("Item_RunErrorMessage"),
                    LocalizationManager.GetString("Item_RunErrorTitle"));
                WinRT.Interop.InitializeWithWindow.Initialize(messageDialog, WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow));

                await messageDialog.ShowAsync();
            }

            if (launched)
            {
                await Task.Delay(500);
                App.MainWindow.MinimizeAfterItemLaunch(hide);
            }
        }

        // Event handlers
        private uint? _middlePointer;
        private bool _suppressMouseTap;
        private bool _alternateMinimize;

        private void GridViewTileControl_PointerPressed(object sender, PointerRoutedEventArgs e)
        {
            var point = e.GetCurrentPoint(this);
            // WinUI raises Tapped even after a handled middle-button release.
            // Remember the button until Tapped or the next mouse press, including cancelled clicks.
            if (e.Pointer.PointerDeviceType == Microsoft.UI.Input.PointerDeviceType.Mouse)
                _suppressMouseTap = point.Properties.PointerUpdateKind == Microsoft.UI.Input.PointerUpdateKind.MiddleButtonPressed;
            if (point.Properties.PointerUpdateKind == Microsoft.UI.Input.PointerUpdateKind.MiddleButtonPressed)
            {
                if (CapturePointer(e.Pointer))
                {
                    _middlePointer = e.Pointer.PointerId;
                }
                e.Handled = true;
                return;
            }
        }

        private async void GridViewTileControl_PointerReleased(object sender, PointerRoutedEventArgs e)
        {
            UnhighlightControl();
            if (_middlePointer != e.Pointer.PointerId) return;
            _middlePointer = null;
            e.Handled = true;
            var point = e.GetCurrentPoint(this);
            ReleasePointerCapture(e.Pointer);
            var pos = point.Position;
            if (point.Properties.PointerUpdateKind == Microsoft.UI.Input.PointerUpdateKind.MiddleButtonReleased
                && pos.X >= 0 && pos.X < ActualWidth && pos.Y >= 0 && pos.Y < ActualHeight)
                await StartAssociatedProcess(minimize: !App.MainWindow.HideAfterLaunch(this));
        }

        private async void GridViewTileControl_Tapped(object sender, TappedRoutedEventArgs e)
        {
            if (_suppressMouseTap && e.PointerDeviceType == Microsoft.UI.Input.PointerDeviceType.Mouse)
            {
                _suppressMouseTap = false;
                e.Handled = true;
                return;
            }
            await StartAssociatedProcess();
        }

        private void GridViewTileControl_RightTapped(object sender, RightTappedRoutedEventArgs e)
        {
            var menu = new MenuFlyout();
            MenuFlyoutItem Add(RoutedEventHandler click, IconElement icon = null)
            {
                var option = new MenuFlyoutItem { Icon = icon };
                option.Click += click;
                menu.Items.Add(option);
                return option;
            }
            var MenuOpenOptionIcon = new FontIcon();
            var MenuOpenOption = Add(MenuOpenOption_Click, MenuOpenOptionIcon);
            var MenuAlternateOpenOption = Add(MenuAlternateOpenOption_Click);
            var MenuLaunchBehavior = new MenuFlyoutSubItem();
            menu.Items.Add(MenuLaunchBehavior);
            for (int index = 0; index < 3; index++)
            {
                var option = new RadioMenuFlyoutItem { Tag = index };
                option.Click += SetLaunchBehavior_Click;
                MenuLaunchBehavior.Items.Add(option);
            }
            var MenuAdminOption = Add(MenuAdminOption_Click, new FontIcon { Glyph = "\uE7EF" });
            var MenuOpenLocOption = Add(MenuOpenLocOption_Click, new FontIcon { Glyph = "\uE838" });
            var MenuEditOption = Add(MenuEditOption_Click, new SymbolIcon(Symbol.Edit));
            var MenuRemoveGroupOption = Add(MenuRemoveGroupOption_Click, new SymbolIcon(Symbol.Remove));
            var MenuUnlinkOption = Add(MenuUnlinkOption_Click, new SymbolIcon(Symbol.UnSyncFolder));
            menu.Items.Add(new MenuFlyoutSeparator());
            var red = new SolidColorBrush(Microsoft.UI.Colors.Red);
            var MenuRemoveOption = Add(MenuRemoveOption_Click, new FontIcon { Foreground = red, Glyph = "\uE74D" });
            MenuRemoveOption.Foreground = red;
            MenuRemoveGroupOption.Visibility = GroupParent == null ? Visibility.Collapsed : Visibility.Visible;
            MenuUnlinkOption.Visibility = IsLinkedFolder ? Visibility.Visible : Visibility.Collapsed;
            MenuRemoveOption.Visibility = IsLinkedFolder ? Visibility.Collapsed : Visibility.Visible;
            MenuRemoveGroupOption.IsEnabled = MenuRemoveOption.IsEnabled = App.MainWindow.CanMoveItems;
            // Implement right click menu
     // Rename options based on the ExecutingPath
            if (ExecutingPath.StartsWith("http://") || ExecutingPath.StartsWith("https://"))
            {
          // This item belongs to a website
      MenuOpenOptionIcon.Glyph = "\uE774";
      MenuOpenOption.Text = LocalizationManager.GetString("ContextMenu_OpenWebsite");
       MenuOpenLocOption.Visibility = Visibility.Collapsed;
      MenuAdminOption.Visibility = Visibility.Collapsed;
       MenuRemoveGroupOption.Text = LocalizationManager.GetString("ContextMenu_RemoveWebsiteFromGroup");
   MenuRemoveOption.Text = LocalizationManager.GetString("ContextMenu_RemoveWebsiteFromDeckZ");
       }
            else if (IsPathDirectory(ExecutingPath))
{
    MenuOpenOptionIcon.Glyph = "\uE8DA";
    MenuOpenOption.Text = LocalizationManager.GetString("ContextMenu_OpenFolder");
    MenuOpenLocOption.Text = LocalizationManager.GetString("ContextMenu_OpenFolderLocation");
 MenuRemoveGroupOption.Text = LocalizationManager.GetString("ContextMenu_RemoveFolderFromGroup");
    MenuRemoveOption.Text = LocalizationManager.GetString("ContextMenu_RemoveFolderFromDeckZ");
                MenuAdminOption.Visibility = Visibility.Collapsed;
            }
   else
  {
      MenuOpenOptionIcon.Glyph = "\uE8E5";
            MenuOpenOption.Text = LocalizationManager.GetString("ContextMenu_OpenFile");
        MenuOpenLocOption.Text = LocalizationManager.GetString("ContextMenu_OpenFileLocation");
         MenuRemoveGroupOption.Text = LocalizationManager.GetString("ContextMenu_RemoveFileFromGroup");
       MenuRemoveOption.Text = LocalizationManager.GetString("ContextMenu_RemoveFileFromDeckZ");
         MenuAdminOption.Visibility = Visibility.Visible;
     }

            _alternateMinimize = !App.MainWindow.HideAfterLaunch(this);
            MenuLaunchBehavior.Text = LocalizationManager.GetString("EdgeLaunchBehavior");
            for (int i = 0; i < MenuLaunchBehavior.Items.Count; i++)
            {
                var option = (RadioMenuFlyoutItem)MenuLaunchBehavior.Items[i];
                option.Text = LocalizationManager.GetString(i == 0 ? "EdgeInheritPage" : i == 1 ? "EdgeAlwaysHide" : "EdgeKeepVisible");
                option.IsChecked = i == (HideAfterLaunch == null ? 0 : HideAfterLaunch.Value ? 1 : 2);
                option.IsEnabled = !UserSettingsClass.RestartPending;
            }
            MenuAlternateOpenOption.Text = LocalizationManager.GetString(!_alternateMinimize
                ? "ContextMenu_OpenKeep" : UserSettingsClass.KeepInTaskbar
                    ? "ContextMenu_OpenMinimize" : "ContextMenu_OpenHide");

            // Update common menu items
            MenuAdminOption.Text = LocalizationManager.GetString("ContextMenu_RunAsAdmin");
MenuEditOption.Text = LocalizationManager.GetString("ContextMenu_EditItem");
            MenuUnlinkOption.Text = LocalizationManager.GetString("LinkedFolder_UnlinkParent");

            menu.ShowAt(TilePanel, e.GetPosition(TilePanel));
        }

        private void SetLaunchBehavior_Click(object sender, RoutedEventArgs e)
        {
            if (UserSettingsClass.RestartPending) return;
            HideAfterLaunch = ((int)((RadioMenuFlyoutItem)sender).Tag) switch
            {
                1 => true,
                2 => false,
                _ => null
            };
            App.MainWindow.SaveAllTabs();
        }

        // Event handlers for right click menu options
        private async void MenuOpenOption_Click(object sender, RoutedEventArgs e)
        {
            // Start the process
            await StartAssociatedProcess();
        }

        private async void MenuAlternateOpenOption_Click(object sender, RoutedEventArgs e)
        {
            await StartAssociatedProcess(minimize: _alternateMinimize);
        }

        private async void MenuAdminOption_Click(object sender, RoutedEventArgs e)
        {
            // Start the process as admin
            await StartAssociatedProcess(true);
  }

        private async void MenuOpenLocOption_Click(object sender, RoutedEventArgs e)
        {
            // Try to open file location
            try
            {
                Process.Start(new ProcessStartInfo { FileName = "explorer.exe", UseShellExecute = true, Arguments = "/select, " + ExecutingPath });
            }
            catch
            {
                // Show error message if unable to open file location
                // Use a MessageDialog to show the error message
                MessageDialog messageDialog = new MessageDialog(
                    LocalizationManager.GetString("Item_OpenLocationErrorMessage"),
                    LocalizationManager.GetString("Item_OpenLocationErrorTitle"));
                WinRT.Interop.InitializeWithWindow.Initialize(messageDialog, WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow));

                await messageDialog.ShowAsync();
            }
        }

        private void MenuRemoveOption_Click(object sender, RoutedEventArgs e)
        {
            if (App.MainWindow.TryRemoveWinXItem(this, GroupParent)) return;
            if (!App.MainWindow.CanMoveItems) return;
            // Remove this item
            GridView parentGridView = this.Parent as GridView;
            if (parentGridView != null)
            {
                parentGridView.Items.Remove(this);
            }

            App.MainWindow.SaveAllTabs();
        }

        private void MenuRemoveGroupOption_Click(object sender, RoutedEventArgs e)
        {
            if (!App.MainWindow.CanMoveItems) return;
            // Remove this item from the group
            GridView tileGroupGridView = this.Parent as GridView;
            if (tileGroupGridView != null)
            {
                tileGroupGridView.Items.Remove(this);
            }

            // Add this item to the GridView in MainWindow
            GridView mainWindowGridView = App.MainWindow.ItemsGridView;
            UnassociateGroup();
            mainWindowGridView.Items.Add(this);

            App.MainWindow.SaveAllTabs();
        }
        private void MenuUnlinkOption_Click(object sender, RoutedEventArgs e)
        {
            // Linked folder feature has been removed from UI
    // This method is kept for backward compatibility but does nothing
         // Existing linked folder items will still display but cannot be unlinked
            return;
     }

        // This section handles events for the EditItemWindow and its associated functions
        private string TempCustomImagePath = "";
        private EditItemWindow editItemWindow;
        private async void MenuEditOption_Click(object sender, RoutedEventArgs e)
        {
         if (App.MainWindow.Editing || ProfileStore.Options.Batch)
         { App.MainWindow.OpenBatch(this); return; }
            await EnsureIconAsync(true);
            if (!IsLoaded || App.MainWindow.Editing) return;
            // Show the EditItemWindow
editItemWindow = new EditItemWindow();
  editItemWindow.EditDialogImage.Source = this.ImageSource;
            editItemWindow.EditDescriptionTextBox.Text = Description;
            editItemWindow.EditDisplayTextTextBox.Text = this.DisplayText;
        editItemWindow.EditLinkTextBox.Text = string.IsNullOrWhiteSpace(Link) ? ExecutingPath : Link;
      TempCustomImagePath = this.CustomImagePath;

   // Set localized label text and tooltips
editItemWindow.DisplayTextLabel.Text = LocalizationManager.GetString("EditItem_DisplayText");
      Microsoft.UI.Xaml.Controls.ToolTipService.SetToolTip(
  editItemWindow.DisplayTextLabel, 
    LocalizationManager.GetString("EditItem_DisplayTextTooltip"));
    
editItemWindow.LinkLabel.Text = LocalizationManager.GetString("EditItem_Link");
        Microsoft.UI.Xaml.Controls.ToolTipService.SetToolTip(
    editItemWindow.LinkLabel,
     LocalizationManager.GetString("EditItem_LinkTooltip"));

   // Show the launch args section only if this is a file
if (!this.ExecutingPath.StartsWith("https://") && !this.ExecutingPath.StartsWith("http://") && IsPathDirectory(this.ExecutingPath) == false)
    {
 editItemWindow.EditLaunchArgsTextBox.Visibility = Visibility.Visible;
         editItemWindow.LaunchArgsTextBlock.Visibility = Visibility.Visible;
      editItemWindow.LaunchArgsTextBlock.Text = LocalizationManager.GetString("EditItem_LaunchArgs");
           editItemWindow.EditLaunchArgsTextBox.Text = this.ExecutingArguments;
      }

   // Hook up event handlers
     editItemWindow.EditIconBtn.Click += EditItemWindow_EditIconBtn_Click;
   editItemWindow.ResetIconBtn.Click += EditItemWindow_ResetIconBtn_Click;
  editItemWindow.SaveBtn.Click += SaveBtn_Click;
       editItemWindow.Closed += EditItemWindow_Closed;

            // Show the window
    var single = editItemWindow;
    single.BatchButton.Click += (_, _) => {
        var seed = new DraftSeed(single.EditDisplayTextTextBox.Text, single.EditLinkTextBox.Text,
            single.EditLaunchArgsTextBox.Text, single.EditDescriptionTextBox.Text, TempCustomImagePath,
            single.EditDialogImage.Source as BitmapImage);
        single.Close();
        App.MainWindow.OpenBatch(this, seed);
    };
    App.MainWindow.TrackSingle(single);
    single.Activate();
  }

        private void EditItemWindow_Closed(object sender, WindowEventArgs args)
        {
     editItemWindow = null;
     }

private void SaveBtn_Click(object sender, RoutedEventArgs e)
      {
        // Update props of this GridViewTile
            Description = editItemWindow.EditDescriptionTextBox.Text;
            this.DisplayText = editItemWindow.EditDisplayTextTextBox.Text;
       var nextLink = editItemWindow.EditLinkTextBox.Text.Trim();
       if (!string.IsNullOrWhiteSpace(nextLink) && nextLink != Link) ExecutingPath=nextLink;
       this.Link = nextLink; // NEW: Save Link field
  this.ImageSource = editItemWindow.EditDialogImage.Source as BitmapImage;
      this.CustomImagePath = TempCustomImagePath;

            // Update launch args only if file
// Show the launch args section only if this is a file
         if (!this.ExecutingPath.StartsWith("https://") && !this.ExecutingPath.StartsWith("http://") && IsPathDirectory(this.ExecutingPath) == false)
            {
        this.ExecutingArguments = editItemWindow.EditLaunchArgsTextBox.Text;
            }

    // If this GridViewTile belongs to a GridViewTileGroup, update its preview
    if (this.GroupParent != null)
        {
         this.GroupParent.UpdatePreview();
        }

     App.MainWindow.SaveAllTabs();

     // Close the editItemWindow
            editItemWindow.Close();
        }

        private void EditItemWindow_EditIconBtn_Click(object sender, RoutedEventArgs e)
        {
            // Let the user select an image file
            System.Windows.Forms.OpenFileDialog openFileDialog = new System.Windows.Forms.OpenFileDialog();
            openFileDialog.DereferenceLinks = false;
            openFileDialog.Multiselect = false;
            openFileDialog.Filter = LocalizationManager.GetString("EditIcon_FileFilter");

            // When the user select the image
            if (openFileDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                // Get the file's image
                string filePath;
            try { filePath=ProfileStore.KeepIcon(openFileDialog.FileName); }
            catch(Exception ex){App.MainWindow.Notice(LocalizationManager.GetString("Editor_ReadIcon"),ex.Message);return;}

                // Set the image source of the EditDialogImage
                BitmapImage bitmapImage = new BitmapImage();
                bitmapImage.UriSource = new Uri(filePath, UriKind.Absolute);
                editItemWindow.EditDialogImage.Source = bitmapImage;
                TempCustomImagePath = filePath;
            }

        }

        private async void EditItemWindow_ResetIconBtn_Click(object sender, RoutedEventArgs e)
        {
            if (PresetId != null)
                editItemWindow.EditDialogImage.Source = WinXCommands.Artwork(PresetId);
            else if (this.ExecutingPath.StartsWith("http"))
            {
                // Website
                // Get the icon of the website
                BitmapImage websiteIcon = IconHelpers.GetWebsiteIcon(this.ExecutingPath);
                editItemWindow.EditDialogImage.Source = websiteIcon;
            }
            else if (IsPathDirectory(this.ExecutingPath))
            {
                // Folder
                BitmapImage folderIcon = await IconHelpers.GetFolderIcon(this.ExecutingPath);
                editItemWindow.EditDialogImage.Source = folderIcon;
            }
            else if (IsPathDirectory(this.ExecutingPath) == false)
            {
                // File
                editItemWindow.EditDialogImage.Source = await IconHelpers.GetFileIcon(this.ExecutingPath);
            }

            TempCustomImagePath = "";
        }
    }
}


