using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.ApplicationModel.DataTransfer;
using Windows.System;
using DeckZ.Classes;
using DeckZ.Controls.GridViewItems;
using Tab = Microsoft.UI.Xaml.Controls.TabViewItem;

namespace DeckZ;

public sealed partial class MainWindow
{
    Window singleEditor;
    internal bool Editing => BatchOpen || singleEditor != null || UserSettingsClass.RestartPending;
    internal readonly HashSet<GridViewTile> Recent = new();
    internal Tab CurrentPage => MainTabView.SelectedItem as Tab;
    internal Tab[] Pages => MainTabView.TabItems.Cast<Tab>().ToArray();
    internal static List<UserControl> Members(Tab tab) => (List<UserControl>)tab.Tag;
    readonly DispatcherTimer weekly = new() { Interval=TimeSpan.FromHours(2) };

    void InitializeEditorFeatures()
    {
        var key = new KeyboardAccelerator { Key=VirtualKey.E, Modifiers=VirtualKeyModifiers.Control|VirtualKeyModifiers.Shift };
        key.Invoked += (_,e)=>{ e.Handled=true; OpenBatch(); };
        Container.KeyboardAccelerators.Add(key);
        GridViewBackground.RightTapped += (_,e)=>{
            for(var node=e.OriginalSource as DependencyObject; node!=null && node!=GridViewBackground; node=VisualTreeHelper.GetParent(node))
                if(node is GridViewTile or GridViewTileGroup or GridViewItem or Microsoft.UI.Xaml.Controls.Primitives.ScrollBar) return;
            e.Handled=true;
            var menu=new MenuFlyout();
            void Entry(string title,Action action,bool enabled=true)
            {
                var item=new MenuFlyoutItem{Text=title,IsEnabled=enabled};
                item.Click+=(_,_)=>action();
                menu.Items.Add(item);
            }
            Entry(LocalizationManager.GetString("Editor_Mode")+"     Ctrl+Shift+E",()=>OpenBatch());
            if (CurrentView.IsFree) Entry(ViewText("Repack"), RepackBoard, CanMoveItems);
            if (undoMove!=null) Entry(LocalizationManager.GetString("Editor_UndoMove"),UndoTransfer,!Editing);
            menu.Items.Add(new MenuFlyoutSeparator());
            Entry(Microsoft.UI.Xaml.Automation.AutomationProperties.GetName(AddFileBtn),()=>AddFileBtn_Click(null,null),ShowingItems && !Editing);
            Entry(Microsoft.UI.Xaml.Automation.AutomationProperties.GetName(AddFolderBtn),()=>AddFolderBtn_Click(null,null),ShowingItems && !Editing);
            Entry(Microsoft.UI.Xaml.Automation.AutomationProperties.GetName(AddWebsiteBtn),()=>AddWebsiteBtn_Click(null,null),ShowingItems && !Editing);
            Entry(LocalizationManager.GetString("Editor_Settings"),()=>SettingsButton_Click(null,null));
            menu.ShowAt(GridViewBackground,e.GetPosition(GridViewBackground));
        };
        LayoutButton.Click += (_,_) => SetTabLayout(!MultiRow);
        InitializePaging();
        InitializeBoard();
        AddRowTab.Click += (_,_) => MainTabView_AddTabButtonClick(MainTabView,null);
        TabRows.PointerWheelChanged += ScrollTabsWithWheel;
        RowViewport.SizeChanged += (_,_) => QueueRows(resizeOnly: true);
        Container.SizeChanged += (_,_) => QueueRows(resizeOnly: true);
        ApplyTabLock();
        LoadPalette();
        UpdateTabLayout();
        Container.ActualThemeChanged+=(_,_)=>PaintTabs();
        void Check()
        {
            try { ProfileStore.Due(()=>SaveAllTabs(true)); }
            catch(Exception ex) { Notice(LocalizationManager.GetString("Editor_BackupError"),ex.Message); }
        }
        weekly.Tick+=(_,_)=>Check();
        weekly.Start();
        if(pageOrder.Any(t=>Members(t).Count!=0)) Check();
    }

    internal async void Notice(string title,string text)
    {
        try { await new ContentDialog {XamlRoot=Container.XamlRoot,Title=title,Content=text,CloseButtonText=LocalizationManager.GetString("Editor_OK")}.ShowAsync(); }
        catch(Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
    }

    internal void TrackSingle(Window w)
    {
        singleEditor=w;
        Guard();
        w.Closed+=(_,_)=>{ singleEditor=null; Guard(); };
    }

    void Guard()
    {
        bool allow=ShowingItems && !Editing;
        AddFileBtn.IsEnabled=AddFolderBtn.IsEnabled=AddWebsiteBtn.IsEnabled=allow;
        ApplyTabLock();
        UpdateTabLayout();
        foreach(var tab in Pages) tab.IsClosable = false;
    }

    internal void OpenBatch(GridViewTile tile=null,DraftSeed seed=null)
    {
        if(UserSettingsClass.RestartPending){ Notice(LocalizationManager.GetString("Editor_Restart"),LocalizationManager.GetString("Editor_Restored"));return; }
        if(!ShowingItems) return;
        if(singleEditor!=null){singleEditor.Activate();return;}
        if(LoadingDialog.Visibility==Visibility.Visible)return;
        ShowManager("batch", item:tile, seed:seed);
    }

    bool quitting, confirmingExit;
    async void QuitLauncher()
    {
        if (quitting || confirmingExit) return;
        bool preserve = !UserSettingsClass.RestartPending && (SettingsFiles.Pending || SettingsFiles.ExternalTabs);
        if (preserve)
        {
            confirmingExit = true;
            try
            {
                ShowLauncher();
                var dialog = new ContentDialog
                {
                    XamlRoot = Container.XamlRoot,
                    Title = LocalizationManager.GetString("TrayMenuExit"),
                    Content = LocalizationManager.GetString(SettingsFiles.Pending ? "SettingsRollbackError" : "SettingsDiskConflict", "tabs.json")
                        + "\n\n" + LocalizationManager.GetString("SettingsQuitExternal"),
                    PrimaryButtonText = LocalizationManager.GetString("Editor_Discard"),
                    CloseButtonText = LocalizationManager.GetString("ButtonCancel"),
                    DefaultButton = ContentDialogButton.Close
                };
                if (await dialog.ShowAsync() != ContentDialogResult.Primary) return;
            }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); return; }
            finally { confirmingExit = false; }
        }
        if (BatchOpen || preferences?.SettingsOpen == true)
        {
            preferences.PreserveTabsOnExit = preserve;
            preferences.GrantForeground();
            preferences.Post(new("quit"));
            return;
        }
        ExitAfterBatch(preserve);
    }

    internal void ExitAfterBatch(bool saved = false)
    {
        if (quitting) return;
        if (LoadingDialog.Visibility == Visibility.Visible)
        {
            ShowLauncher();
            Notice(LocalizationManager.GetString("Editor_Wait"),LocalizationManager.GetString("Editor_Loading"));
            return;
        }
        try { if (!saved) SaveAllTabs(true); }
        catch(Exception ex)
        {
            ShowLauncher();
            Notice(LocalizationManager.GetString("Editor_QuitError"),ex.Message);
            return;
        }
        // Explicit quit must not follow the title-bar hide/minimize path.
        quitting=true;
        ReleaseShortcuts();
        weekly.Stop();
        preferences?.Stop();
        singleEditor?.Close();
        preferences = null;
        Close();
        Application.Current.Exit();
    }

    internal void RestoreProfile(string file)
    {
        if(Editing) throw new InvalidOperationException(LocalizationManager.GetString("Editor_Busy"));
        SaveAllTabs(true);
        ProfileStore.Backup("BeforeRestore",file);
        UserSettingsClass.ImportSettings(file);
        if (UserSettingsClass.RestartPending) ReleaseShortcuts();
        Guard();
    }

    (UserControl item,Tab from,Tab to,int index)? transfer;
    (UserControl item,UserControl destination,Tab from,Tab to,int index)? undoMove;
    void AddColorCommands(Tab tab,MenuFlyoutSubItem colors)
    {
        var clear=new MenuFlyoutItem{Text=LocalizationManager.GetString("Editor_None")};
        clear.Click+=(_,_)=>{_tabColors.Remove(tab);tab.IconSource=null;PaintTabs();SaveAllTabs();};
        colors.Items.Add(clear);
        var custom=new MenuFlyoutItem{Text=LocalizationManager.GetString("Editor_Custom")};
        custom.Click+=async (_,_)=>{
            var picker=new ColorPicker{IsAlphaEnabled=false,Color=_tabColors.GetValueOrDefault(tab,Microsoft.UI.Colors.DodgerBlue)};
            var d=new ContentDialog{Title=LocalizationManager.GetString("Editor_Color"),Content=picker,XamlRoot=Container.XamlRoot,PrimaryButtonText=LocalizationManager.GetString("Editor_Apply"),CloseButtonText=LocalizationManager.GetString("Editor_Cancel")};
            if(await d.ShowAsync()==ContentDialogResult.Primary) ChangeTabColor_Click(tab,picker.Color);
        };
        colors.Items.Add(custom);
        colors.Items.Add(new MenuFlyoutSeparator());
    }

    void WireTab(Tab tab)
    {
        tab.MaxWidth = MaxTabWidth;
        tab.HeaderTemplate=(DataTemplate)Container.Resources["PreviewHeader"];
        WireDropTarget(tab,tab);
    }

    void WireDropTarget(FrameworkElement target, Tab tab)
    {
        target.AllowDrop=true;
        UserControl Source(DragEventArgs e) => CanMoveItems && !Locked(tab) && tab!=CurrentPage && e.Data!=null &&
            e.Data.Properties.TryGetValue("DraggedControl",out var o) && o is UserControl c && ItemsGridView.Items.Contains(c) ? c : null;
        target.DragOver+=(_,e)=>{
            if(Source(e)==null)return;
            e.Handled=true;
            e.AcceptedOperation=DataPackageOperation.Move;
            e.DragUIOverride.Caption=LocalizationManager.GetString("Editor_Move",tab.Header);
            target.Opacity=.65;
        };
        target.DragLeave+=(_,_)=>target.Opacity=1;
        target.Drop+=(_,e)=>{
            target.Opacity=1;
            if(Source(e) is not UserControl item)return;
            e.Handled=true;
            e.AcceptedOperation=DataPackageOperation.Move;
            transfer=(item,CurrentPage,tab,ItemsGridView.Items.IndexOf(item));
        };
    }
    void FinishTransfer()
    {
        if(transfer is not {} move)return;
        transfer=null;
        if(!CanMoveItems || Locked(move.to) || CurrentPage!=move.from || !Pages.Contains(move.to))return;
        UserControl destination = move.item;
        if (IsWinXPage(move.from) && ContainsWinXPreset(move.item))
        {
            SaveCurrentTabItems();
            RecordWinXRemoval(move.item, Members(move.from), move.index);
            destination = CopyWinXItem(move.item);
        }
        ItemsGridView.Items.Remove(move.item);
        if (!Members(move.to).Contains(destination)) Members(move.to).Add(destination);
        undoMove = (move.item, destination, move.from, move.to, move.index);
        PaintTabs();
    }
    void UndoTransfer()
    {
        SaveCurrentTabItems();
        if(undoMove is not {} m || Locked(m.from) || Locked(m.to) || !Pages.Contains(m.from) || !Pages.Contains(m.to) || !Members(m.to).Remove(m.destination))return;
        if (m.item != m.destination) removedWinX.RemoveAll(entry => entry.Item == m.item);
        Members(m.from).Insert(Math.Clamp(m.index,0,Members(m.from).Count),m.item);
        undoMove=null;
        LoadCurrentTabItems();
        SaveAllTabs();
    }
    internal void RefreshBatch()
    {
        LoadCurrentTabItems();
        PaintTabs();
    }
}
