using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.System;
using DeckZ.Classes;
using DeckZ.Controls.GridViewItems;
using Tab = Microsoft.UI.Xaml.Controls.TabViewItem;
using static DeckZ.EditorUi;

namespace DeckZ;

internal record DraftSeed(string Name,string Link,string Args,string Note,string Path,BitmapImage Image);
internal static class EditorUi
{
    internal static StackPanel Line(double space=8) => new(){Orientation=Orientation.Horizontal,Spacing=space};
    internal static Button Btn(string name,Action action)
    {
        var b=new Button{Content=name};
        b.Click+=(_,_)=>action();
        return b;
    }
    internal static TextBlock Label(string text)=>new(){Text=text,VerticalAlignment=VerticalAlignment.Center, TextWrapping=TextWrapping.Wrap};
    internal static ComboBox Choice(string[] items,int selected,double width)
        =>new(){ItemsSource=items,SelectedIndex=selected,Width=width};
}

internal sealed partial class BatchWindow : WinUIEx.WindowEx
{
    record Draft(Tab Page,GridViewTileGroup Group,DraftSeed Data, bool? HideAfterLaunch);
    class Row
    {
        internal GridViewTile Tile;
        internal Draft Saved,Value;
        internal StackPanel Panel=Line(6);
        internal TextBox[] Fields=new TextBox[4];
        internal TextBlock Mark=Label("");
        internal ComboBox TabBox,GroupBox;
        internal GridViewTileGroup[] Groups;
        internal Image Icon=new(){Width=28,Height=28};
        internal bool Dirty=>Saved!=Value;
        internal int Revision;
    }
    record Edit(Row Row,Draft Before,Draft After,int Field);
    readonly MainWindow owner;
    readonly Tab[] tabs;
    readonly List<Row> rows=new();
    readonly Stack<Edit[]> undo=new(),redo=new();
    readonly HashSet<Tab> selected=new();
    readonly TextBlock status=Label(""),detail=Label(""),warning=Label("");
    readonly ComboBox itemLaunchBehavior = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
    bool readingLaunchBehavior;
    readonly Image preview=new(){Width=148,Height=148,Stretch=Stretch.Uniform};
    readonly TextBox search=new(){PlaceholderText=LocalizationManager.GetString("Editor_Search"),Width=205};
    readonly TextBox[] filters=new TextBox[4];
    readonly CheckBox changed=new(){Content=LocalizationManager.GetString("Editor_DirtyOnly")},recent=new(){Content=LocalizationManager.GetString("Editor_Recent")};
    readonly StackPanel body=new(){Spacing=5};
    readonly Grid root=new(){Padding=new Thickness(16),RowSpacing=10};
    readonly ComboBox icons=Choice(new[]{LocalizationManager.GetString("Editor_Icons"),LocalizationManager.GetString("Editor_DefaultIcon"),LocalizationManager.GetString("Editor_CustomIcon")},0,Defaults[IconColumn]);
    readonly TextBox groupSearch=new(){PlaceholderText=LocalizationManager.GetString("Editor_Group"),Width=140};
    Button tabButton;
    bool syncing,backed,closing,exit,prompt,merge;
    Row current;
    internal bool Dirty=>rows.Any(r=>r.Dirty);

    internal BatchWindow(MainWindow main)
    {
        owner=main; tabs=owner.Pages;
        selected.Add(owner.CurrentPage);
        Title="DeckZ   /   " + LocalizationManager.GetString("Editor_Batch") + (ProfileLocation.Current.IsTest ? " [TEST]" : "");
        Width=1450; Height=780; MinWidth=890; MinHeight=480;
        Content=root;
        root.Loaded += (_, _) => FitToOwnerDisplay();
        foreach(var h in new[]{GridLength.Auto,new GridLength(1,GridUnitType.Star),GridLength.Auto,GridLength.Auto})
            root.RowDefinitions.Add(new RowDefinition{Height=h});
        var tools=new FlowLine{Tag="BatchTools"};
        root.SizeChanged+=(_,_)=>search.Width=root.ActualWidth<960?142:205;
        root.Children.Add(tools);
        tools.Children.Add(search);
        tools.Children.Add(changed);
        tools.Children.Add(recent);
        tools.Children.Add(Btn(LocalizationManager.GetString("Editor_Clear"),ClearFilters));
        tools.Children.Add(Btn(LocalizationManager.GetString("Editor_Widths"),ResetWidths));
        tools.Children.Add(Btn(LocalizationManager.GetString("Editor_Undo"),()=>History(false)));
        tools.Children.Add(Btn(LocalizationManager.GetString("Editor_Redo"),()=>History(true)));
        tools.Children.Add(Btn(LocalizationManager.GetString("Editor_Paste"),PasteColumn));
        var viewSettings = Btn(LocalizationManager.GetString("SectionTabViews"), () => owner.OpenSettings(pageView: true));
        void RefreshViewSettings() => viewSettings.Visibility =
            ProfileStore.Options.PerTabSettingsEnabled ? Visibility.Visible : Visibility.Collapsed;
        RefreshViewSettings();
        Activated += (_, _) => RefreshViewSettings();
        tools.Children.Add(viewSettings);
        var middle=new Grid{ColumnSpacing=16};
        middle.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        middle.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(228)});
        root.Children.Add(middle); Grid.SetRow(middle,1);
        var table=new Grid{RowSpacing=8};
        table.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        table.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
        across.Content=table;
        middle.Children.Add(across);
        var header=Line(6);
        table.Children.Add(header);
        tabButton=Btn(LocalizationManager.GetString("Editor_Page"),TabMenu); tabButton.Width=142;
        tabButton.VerticalAlignment=icons.VerticalAlignment=VerticalAlignment.Bottom;
        groupSearch.Header=LocalizationManager.GetString("Editor_GroupName");
        var names=new[]{LocalizationManager.GetString("Editor_Name"),LocalizationManager.GetString("Editor_Link"),LocalizationManager.GetString("Editor_Args"),LocalizationManager.GetString("Editor_Note")};
        for(int i=0;i<4;i++)
        {
            var f=filters[i]=new TextBox{Header=names[i],PlaceholderText=LocalizationManager.GetString("Editor_Filter"),Width=Defaults[i+2]};
            f.TextChanged+=(_,_)=>Filter();
        }
        BuildBand(header,new Border(),new FrameworkElement[]{tabButton,icons,filters[0],filters[1],filters[2],filters[3],groupSearch},true);
        var down=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Visible,
            HorizontalScrollMode=ScrollMode.Disabled,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,
            HorizontalContentAlignment=HorizontalAlignment.Stretch};
        table.Children.Add(down);Grid.SetRow(down,1);
        var side=new StackPanel{Spacing=15,Padding=new Thickness(4,8,4,4)};
        var sidebar=new ScrollViewer{Content=side,HorizontalScrollMode=ScrollMode.Disabled,
            HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        middle.Children.Add(sidebar); Grid.SetColumn(sidebar,1);
        detail.HorizontalAlignment=HorizontalAlignment.Stretch;
        side.Children.Add(Label(LocalizationManager.GetString("Editor_Preview")));
        side.Children.Add(preview);
        side.Children.Add(detail);
        itemLaunchBehavior.Header = LocalizationManager.GetString("EdgeLaunchBehavior");
        itemLaunchBehavior.ItemsSource = new[] { "InheritPage", "AlwaysHide", "KeepVisible" }
            .Select(key => LocalizationManager.GetString("Edge" + key)).ToArray();
        itemLaunchBehavior.SelectionChanged += (_, _) =>
        {
            if (readingLaunchBehavior || current == null || itemLaunchBehavior.SelectedIndex < 0) return;
            bool? hide = itemLaunchBehavior.SelectedIndex switch { 1 => true, 2 => false, _ => null };
            Change(current, current.Value with { HideAfterLaunch = hide });
        };
        side.Children.Add(itemLaunchBehavior);
        var shortcuts=new Grid{ColumnSpacing=10,RowSpacing=4};
        shortcuts.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        shortcuts.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        foreach(var (key,action) in new[]{("Enter",LocalizationManager.GetString("Editor_Down")),("Shift+Enter",LocalizationManager.GetString("Editor_Up")),
            ("Tab",LocalizationManager.GetString("Editor_Next")),("Ctrl+S",LocalizationManager.GetString("Editor_SaveAll")),("Ctrl+Enter",LocalizationManager.GetString("Editor_Save"))})
        {
            int row=shortcuts.RowDefinitions.Count;
            shortcuts.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
            var shortcut=new TextBlock{Text=key,FontSize=13,TextWrapping=TextWrapping.NoWrap};
            var description=new TextBlock{Text=action,FontSize=13,TextWrapping=TextWrapping.Wrap};
            Grid.SetRow(shortcut,row);
            Grid.SetRow(description,row);
            Grid.SetColumn(description,1);
            shortcuts.Children.Add(shortcut);
            shortcuts.Children.Add(description);
        }
        side.Children.Add(shortcuts);
        var footer=new FlowLine();
        Grid.SetRow(warning,2);root.Children.Add(warning);
        Grid.SetRow(footer,3);root.Children.Add(footer);
        footer.Children.Add(status);
        var toggle=new Button{Content=LocalizationManager.GetString("Editor_Hide")};
        toggle.Click+=(_,_)=>{
            bool hide=sidebar.Visibility==Visibility.Visible;
            sidebar.Visibility=hide?Visibility.Collapsed:Visibility.Visible;
            middle.ColumnDefinitions[1].Width=new GridLength(hide?0:228);
            middle.ColumnSpacing=hide?0:16;
            toggle.Content=hide?LocalizationManager.GetString("Editor_Show"):LocalizationManager.GetString("Editor_Hide");
        };
        footer.Children.Add(toggle);
        footer.Children.Add(Btn(LocalizationManager.GetString("Editor_Revert"),()=>{if(current!=null)Change(current,current.Saved);}));
        footer.Children.Add(Btn(LocalizationManager.GetString("Editor_Save"),()=>Save(false)));
        var all=Btn(LocalizationManager.GetString("Editor_SaveAll"),()=>Save(true));
        all.Style=Application.Current.Resources["AccentButtonStyle"] as Style;
        footer.Children.Add(all);
        footer.Children.Add(Btn(LocalizationManager.GetString("Editor_Close"),()=>Close()));
        foreach(var tab in tabs)
            foreach(var item in MainWindow.Members(tab))
                if(item is GridViewTile tile) Add(tile,tab,null);
                else if(item is GridViewTileGroup group) foreach(var child in group.Items)Add(child,tab,group);
        InitWidths();
        search.TextChanged+=(_,_)=>Filter();
        groupSearch.TextChanged+=(_,_)=>Filter();
        icons.SelectionChanged+=(_,_)=>Filter();
        changed.Click+=(_,_)=>Filter();recent.Click+=(_,_)=>Filter();
        Filter();
        void Key(VirtualKey key,Action action)
        {
            var k=new KeyboardAccelerator{Key=key,Modifiers=VirtualKeyModifiers.Control};
            k.Invoked+=(_,e)=>{e.Handled=true;action();};root.KeyboardAccelerators.Add(k);
        }
        Key(VirtualKey.S,()=>Save(true));Key(VirtualKey.Enter,()=>Save(false));
        Key(VirtualKey.F,()=>search.Focus(FocusState.Keyboard));
        Key(VirtualKey.Z,()=>History(false));Key(VirtualKey.Y,()=>History(true));
        AppWindow.Closing+=(_,e)=>{if(Dirty&&!closing){e.Cancel=true;Ask();}};
    }
    static string[] Texts(DraftSeed d)=>new[]{d.Name,d.Link,d.Args,d.Note};
    static DraftSeed Set(DraftSeed d,int col,string text)=>col switch{
        0=>d with{Name=text},1=>d with{Link=text},2=>d with{Args=text},_=>d with{Note=text}};
    void FitToOwnerDisplay()
    {
        var area = Microsoft.UI.Windowing.DisplayArea.GetFromWindowId(owner.AppWindow.Id,
            Microsoft.UI.Windowing.DisplayAreaFallback.Nearest);
        if (area == null) return;
        var work = area.WorkArea;
        var size = AppWindow.Size;
        int width = Math.Min(size.Width, work.Width);
        int height = Math.Min(size.Height, work.Height);
        double scale = root.XamlRoot?.RasterizationScale ?? 1;
        MinWidth = Math.Min(MinWidth, Math.Floor(work.Width / scale));
        MinHeight = Math.Min(MinHeight, Math.Floor(work.Height / scale));
        AppWindow.MoveAndResize(new Windows.Graphics.RectInt32(
            work.X + (work.Width - width) / 2, work.Y + (work.Height - height) / 2, width, height));
    }

    void Add(GridViewTile tile,Tab tab,GridViewTileGroup group)
    {
        var data=new DraftSeed(tile.DisplayText??"",string.IsNullOrWhiteSpace(tile.Link)?tile.ExecutingPath:tile.Link,
            tile.ExecutingArguments??"",tile.Description??"",tile.CustomImagePath??"",tile.ImageSource);
        var row=new Row{Tile=tile,Saved=new(tab,group,data,tile.HideAfterLaunch)};
        row.Value=row.Saved; rows.Add(row);
        var panel=row.Panel; body.Children.Add(panel);
        row.TabBox=Choice(tabs.Select(t=>t.Header.ToString()).ToArray(),Array.IndexOf(tabs,tab),142);
        var iconLine=new Grid{ColumnSpacing=4,Width=Defaults[IconColumn]};
        foreach(int w in new[]{28,52,52})iconLine.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(w)});
        iconLine.Children.Add(row.Icon);
        void IconAction(string key,Action action)
        {
            var button=Btn(LocalizationManager.GetString(key),action);
            button.Padding=new Thickness(2,4,2,4);
            button.HorizontalAlignment=HorizontalAlignment.Stretch;
            button.VerticalAlignment=VerticalAlignment.Stretch;
            Grid.SetColumn(button,iconLine.Children.Count);
            iconLine.Children.Add(button);
        }
        IconAction("Editor_Pick",()=>Pick(row));
        IconAction("Editor_Reset",()=>Reset(row));
        for(int i=0;i<4;i++)
        {
            int col=i;
            var b=row.Fields[i]=new TextBox{Width=Defaults[i+2],IsEnabled=i!=2 || (!Directory.Exists(tile.ExecutingPath) &&
                !tile.ExecutingPath.StartsWith("http",StringComparison.OrdinalIgnoreCase))};
            b.GotFocus+=(_,_)=>{Select(row);lastColumn=col;merge=false;};
            b.TextChanged+=(_,_)=>{
                if(syncing)return;
                Change(row,row.Value with{Data=Set(row.Value.Data,col,b.Text)},col);
            };
            b.KeyDown+=(_,e)=>{
                if(e.Key==VirtualKey.Escape){b.Text=Texts(row.Saved.Data)[col];e.Handled=true;return;}
                if(e.Key!=VirtualKey.Enter)return;
                if((Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control)&Windows.UI.Core.CoreVirtualKeyStates.Down)!=0)
                {e.Handled=true;Save(false);return;}
                bool shift=(Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Shift)&Windows.UI.Core.CoreVirtualKeyStates.Down)!=0;
                var visible=VisibleRows().Where(x=>x.Fields[col].IsEnabled).ToList();
                int at=visible.IndexOf(row)+(shift?-1:1);
                if(at>=0&&at<visible.Count)visible[at].Fields[col].Focus(FocusState.Keyboard);
                e.Handled=true;
            };
        }
        row.GroupBox=new ComboBox{Width=140};
        row.TabBox.IsEnabled = row.GroupBox.IsEnabled = !MainWindow.Locked(tab);
        if (!MainWindow.Locked(tab) && tabs.Any(MainWindow.Locked))
        {
            row.TabBox.ItemsSource = null;
            foreach (var target in tabs)
                row.TabBox.Items.Add(new ComboBoxItem { Content = target.Header.ToString(), IsEnabled = !MainWindow.Locked(target) });
            row.TabBox.SelectedIndex = Array.IndexOf(tabs,tab);
        }
        BuildBand(panel,row.Mark,new FrameworkElement[]{row.TabBox,iconLine,row.Fields[0],row.Fields[1],row.Fields[2],row.Fields[3],row.GroupBox},false);
        row.TabBox.SelectionChanged+=(_,_)=>{
            if(!syncing&&row.TabBox.SelectedIndex>=0)Change(row,row.Value with{Page=tabs[row.TabBox.SelectedIndex],Group=null});
        };
        row.GroupBox.SelectionChanged+=(_,_)=>{
            if(!syncing&&row.GroupBox.SelectedIndex>=0)Change(row,row.Value with{Group=row.Groups[row.GroupBox.SelectedIndex]});
        };
        panel.GotFocus+=(_,_)=>Select(row);
        panel.Tapped+=(_,_)=>Select(row);
        Sync(row);
    }
    void Sync(Row r)
    {
        syncing=true;
        try{
            r.TabBox.SelectedIndex=Array.IndexOf(tabs,r.Value.Page);
            r.Groups=MainWindow.Members(r.Value.Page).OfType<GridViewTileGroup>().Prepend(null).ToArray();
            r.GroupBox.ItemsSource=r.Groups.Select(g=>g?.DisplayText??LocalizationManager.GetString("Editor_Ungrouped")).ToArray();
            r.GroupBox.SelectedIndex=Array.IndexOf(r.Groups,r.Value.Group);
            var fields=Texts(r.Value.Data);
            for(int i=0;i<4;i++)if(r.Fields[i].Text!=fields[i])r.Fields[i].Text=fields[i];
            r.Icon.Source=r.Value.Data.Image;
        }finally{syncing=false;}
    }
    void Select(Row row)
    {
        if(current!=row)
        {
            if(current!=null)current.Panel.Background=null;
            current=row;merge=false;
            if(row!=null)row.Panel.Background=new SolidColorBrush(Windows.UI.Color.FromArgb(42,50,146,245));
        }
        readingLaunchBehavior = true;
        itemLaunchBehavior.IsEnabled = row != null;
        itemLaunchBehavior.SelectedIndex = row?.Value.HideAfterLaunch switch { true => 1, false => 2, _ => 0 };
        readingLaunchBehavior = false;
        preview.Source=row?.Value.Data.Image;
        detail.Text=row==null?LocalizationManager.GetString("Editor_Select"):row.Value.Data.Name+"\n"+(string.IsNullOrEmpty(row.Value.Data.Path)?LocalizationManager.GetString("Editor_DefaultIcon"):LocalizationManager.GetString("Editor_CustomIcon"));
        Count();
    }
    void Count()
    {
        foreach(var r in rows)r.Mark.Text=(current==r?"›":"")+(r.Dirty?"●":"");
        status.Text=LocalizationManager.GetString("Editor_Status",VisibleRows().Count(),rows.Count,rows.Count(x=>x.Dirty));
    }
    IEnumerable<Row> VisibleRows()=>rows.Where(r=>r.Panel.Visibility==Visibility.Visible);
    void Filter()
    {
        if(syncing)return;
        tabButton.Content=selected.Count==tabs.Length?LocalizationManager.GetString("Editor_AllTabs"):LocalizationManager.GetString("Editor_TabCount",selected.Count,tabs.Length);
        foreach(var r in rows)
        {
            var d=r.Value; var strings=Texts(d.Data);
            bool Has(string a,string b)=>(a??"").Contains(b,StringComparison.OrdinalIgnoreCase);
            bool show=selected.Contains(d.Page)&&(changed.IsChecked!=true||r.Dirty)&&(recent.IsChecked!=true||owner.Recent.Contains(r.Tile))
                &&(icons.SelectedIndex==0||(icons.SelectedIndex==1)==string.IsNullOrEmpty(d.Data.Path))
                && Has(d.Group?.DisplayText,groupSearch.Text)
                &&strings.Append(d.Page.Header.ToString()).Append(d.Group?.DisplayText).Any(s=>Has(s,search.Text))
                &&Enumerable.Range(0,4).All(i=>Has(strings[i],filters[i].Text));
            r.Panel.Visibility=show?Visibility.Visible:Visibility.Collapsed;
        }
        Select(current?.Panel.Visibility==Visibility.Visible?current:VisibleRows().FirstOrDefault());
        if(rows.Count==0)warning.Text=LocalizationManager.GetString("Editor_Empty");
    }
    void ClearFilters()
    {
        syncing=true;selected.UnionWith(tabs);
        foreach(var f in filters)f.Text="";
        groupSearch.Text=search.Text="";changed.IsChecked=recent.IsChecked=false;icons.SelectedIndex=0;
        syncing=false;Filter();
    }
    void TabMenu()
    {
        var panel=new StackPanel{Spacing=6,Width=250};
        var query=new TextBox{PlaceholderText=LocalizationManager.GetString("Editor_SearchTabs")};panel.Children.Add(query);
        var actions=Line();panel.Children.Add(actions);
        var choices=tabs.Select(t=>new CheckBox{Content=t.Header.ToString(),IsChecked=selected.Contains(t)}).ToArray();
        query.TextChanged+=(_,_)=>{foreach(var c in choices)c.Visibility=c.Content.ToString().Contains(query.Text,StringComparison.OrdinalIgnoreCase)?Visibility.Visible:Visibility.Collapsed;};
        actions.Children.Add(Btn(LocalizationManager.GetString("Editor_All"),()=>{foreach(var c in choices.Where(c=>c.Visibility==Visibility.Visible))c.IsChecked=true;}));
        actions.Children.Add(Btn(LocalizationManager.GetString("Editor_Invert"),()=>{foreach(var c in choices.Where(c=>c.Visibility==Visibility.Visible))c.IsChecked=!c.IsChecked;}));
        actions.Children.Add(Btn(LocalizationManager.GetString("Editor_Reset"),()=>{query.Text="";foreach(var c in choices)c.IsChecked=true;}));
        var list=new StackPanel();foreach(var c in choices)list.Children.Add(c);
        panel.Children.Add(new ScrollViewer{MaxHeight=300,Content=list});
        var fly=new Flyout{Content=panel};
        panel.Children.Add(Btn(LocalizationManager.GetString("Editor_ApplyFilter"),()=>{
            selected.Clear();
            for(int i=0;i<choices.Length;i++)if(choices[i].IsChecked==true)selected.Add(tabs[i]);
            fly.Hide();Filter();
        }));
        fly.ShowAt(tabButton);
    }
    internal void Locate(GridViewTile tile,DraftSeed seed)
    {
        var row=rows.FirstOrDefault(r=>r.Tile==tile);
        if(row==null)return;
        if(seed!=null)Change(row,row.Value with{Data=seed with{Args=row.Fields[2].IsEnabled?seed.Args:row.Value.Data.Args}});
        if(row.Panel.Visibility!=Visibility.Visible)ClearFilters();
        FocusRow(row);
    }
    void FocusRow(Row row)
    {
        Select(row);
        DispatcherQueue.TryEnqueue(()=>{row.Fields[0].Focus(FocusState.Programmatic);row.Panel.StartBringIntoView();});
    }
    void Change(Row r,Draft after,int col=-1)
    {
        if(r.Value==after)return;
        var edit=new Edit(r,r.Value,after,col);
        if(col>=0&&merge&&undo.TryPeek(out var prev)&&prev.Length==1&&prev[0].Row==r&&prev[0].Field==col)
            edit=edit with{Before=undo.Pop()[0].Before};
        undo.Push(new[]{edit});redo.Clear();merge=col>=0;
        r.Value=after;
        if(col<0)Sync(r);
        Select(r);
    }
    void History(bool forward)
    {
        if(!(forward?redo:undo).TryPop(out var edits))return;
        (forward?undo:redo).Push(edits);
        merge=false;
        foreach(var e in edits){e.Row.Value=forward?e.After:e.Before;Sync(e.Row);}
        if(edits[0].Row.Panel.Visibility!=Visibility.Visible)ClearFilters();
        Select(edits[0].Row);current.Panel.StartBringIntoView();
    }
    int lastColumn;
    async void PasteColumn()
    {
        if(current==null)return;
        try{
            var start=current;int col=lastColumn;
            var text=await Windows.ApplicationModel.DataTransfer.Clipboard.GetContent().GetTextAsync();
            var lines=text.Replace("\r","").TrimEnd('\n').Split('\n');
            var targets=VisibleRows().SkipWhile(r=>r!=start).Take(lines.Length).ToList();
            if(text.Contains('\t')||targets.Count!=lines.Length||targets.Any(r=>!r.Fields[col].IsEnabled))
                throw new Exception(LocalizationManager.GetString("Editor_PasteError"));
            var edits=targets.Select((r,i)=>new Edit(r,r.Value,r.Value with{Data=Set(r.Value.Data,col,lines[i])},-1)).ToArray();
            undo.Push(edits);redo.Clear();merge=false;
            foreach(var e in edits){e.Row.Value=e.After;Sync(e.Row);}
            Select(start);warning.Text=LocalizationManager.GetString("Editor_Pasted",edits.Length);
        }catch(Exception ex){warning.Text=ex.Message;}
    }
    void Pick(Row row)
    {
        using var d=new System.Windows.Forms.OpenFileDialog{Filter=LocalizationManager.GetString("Editor_Images")+"|*.png;*.ico;*.jpg;*.jpeg;*.bmp"};
        if(d.ShowDialog()!=System.Windows.Forms.DialogResult.OK)return;
        try{
            row.Revision++;
            string file=ProfileStore.KeepIcon(d.FileName);
            Change(row,row.Value with{Data=row.Value.Data with{Path=file,Image=new BitmapImage(new Uri(file))}});
        }catch(Exception ex){warning.Text=ex.Message;}
    }
    async void Reset(Row row)
    {
        try{
            int version=++row.Revision;
            var path=string.IsNullOrWhiteSpace(row.Value.Data.Link)?row.Tile.ExecutingPath:row.Value.Data.Link;
            var img=row.Tile.PresetId != null ? WinXCommands.Artwork(row.Tile.PresetId) : path.StartsWith("http")?IconHelpers.GetWebsiteIcon(path):Directory.Exists(path)?
                await IconHelpers.GetFolderIcon(path):await IconHelpers.GetFileIcon(path);
            if(version==row.Revision&&img!=null)Change(row,row.Value with{Data=row.Value.Data with{Path="",Image=img}});
        }catch(Exception ex){warning.Text=ex.Message;}
    }
    static void Assign(GridViewTile t,DraftSeed d)
    {
        t.DisplayText=d.Name;t.Link=d.Link;t.Description=d.Note;t.ExecutingArguments=d.Args;
        t.CustomImagePath=d.Path;t.ImageSource=d.Image;
    }
    bool Save(bool all)
    {
        var pending=rows.Where(r=>r.Dirty&&(all||r==current)).ToArray();
        if(pending.Length==0)return true;
        try{
            if(!backed){owner.SaveAllTabs(true);ProfileStore.Backup("BeforeEdit");backed=true;}
            var pages=tabs.ToDictionary(t=>t,t=>MainWindow.Members(t).ToList());
            var groups=pages.Values.SelectMany(x=>x).OfType<GridViewTileGroup>().Distinct().ToDictionary(g=>g,g=>g.Items.ToList());
            int removalCount = owner.WinXRemovalCount;
            var copies = new Dictionary<Row, GridViewTile>();
            var paths=pending.ToDictionary(r=>r,r=>r.Tile.ExecutingPath);
            var originals=pending.ToDictionary(r=>r,r=>r.Saved.Data with{Link=r.Tile.Link});
            try{
                foreach(var r in pending)
                {
                    var v=r.Value;var old=r.Saved;
                    if(v.Data.Link!=old.Data.Link && !string.IsNullOrWhiteSpace(v.Data.Link))
                        r.Tile.ExecutingPath=v.Data.Link.Trim();
                    Assign(r.Tile,v.Data with{Link=v.Data.Link==old.Data.Link?originals[r].Link:v.Data.Link});
                    r.Tile.HideAfterLaunch = v.HideAfterLaunch;
                    if(old.Page==v.Page&&old.Group==v.Group)continue;
                    var destination = r.Tile;
                    if (MainWindow.IsWinXPage(old.Page) && old.Page != v.Page && r.Tile.PresetId != null)
                    {
                        owner.NoteBatchWinXTransfer(old.Page, r.Tile, old.Group);
                        destination = MainWindow.CopyWinXPreset(r.Tile);
                        copies.Add(r, destination);
                    }
                    if(old.Group!=null){old.Group.Items.Remove(r.Tile);r.Tile.UnassociateGroup();}
                    else MainWindow.Members(old.Page).Remove(r.Tile);
                    if(v.Group!=null){v.Group.Items.Add(destination);destination.AssociateGroup(v.Group);}
                    else MainWindow.Members(v.Page).Add(destination);
                }
                foreach(var group in groups.Keys)group.UpdatePreview();
                owner.RefreshBatch();
                owner.SaveAllTabs(true);
            }catch{
                owner.RollBackWinXTransfers(removalCount);
                foreach(var entry in pages)entry.Key.Tag=entry.Value;
                foreach(var r in pending){r.Tile.ExecutingPath=paths[r];Assign(r.Tile,originals[r]); r.Tile.HideAfterLaunch = r.Saved.HideAfterLaunch;r.Tile.UnassociateGroup();}
                foreach(var (g,items) in groups){
                    g.Items.Clear();
                    foreach(var t in items){g.Items.Add(t);t.AssociateGroup(g);}
                    g.UpdatePreview();
                }
                owner.RefreshBatch();throw;
            }
            foreach (var (row, copy) in copies) row.Tile = copy;
            foreach(var r in pending)r.Saved=r.Value;
            merge=false;Filter();warning.Text=LocalizationManager.GetString("Editor_Saved",pending.Length);
            return true;
        }catch(Exception ex){warning.Text=LocalizationManager.GetString("Editor_SaveError")+ex.Message;return false;}
    }
    internal void RequestExit(){exit=true;Activate();Ask();}
    async void Ask()
    {
        if(prompt)return;
        prompt=true;
        try{
            var pending=rows.Where(r=>r.Dirty).ToList();
            int fields=pending.Sum(r=>Texts(r.Saved.Data).Zip(Texts(r.Value.Data)).Count(p=>p.First!=p.Second)
                +(r.Saved.Page!=r.Value.Page?1:0)+(r.Saved.Group!=r.Value.Group?1:0)+(r.Saved.HideAfterLaunch!=r.Value.HideAfterLaunch?1:0)
                +(r.Saved.Data.Image!=r.Value.Data.Image||r.Saved.Data.Path!=r.Value.Data.Path?1:0));
            var d=new ContentDialog{Title=LocalizationManager.GetString("Editor_Unsaved",pending.Count),Content=LocalizationManager.GetString("Editor_Summary",fields,pending.Count(r=>r.Panel.Visibility==Visibility.Collapsed)),
                XamlRoot=root.XamlRoot,PrimaryButtonText=LocalizationManager.GetString("Editor_SaveExit"),SecondaryButtonText=LocalizationManager.GetString("Editor_Discard"),CloseButtonText=LocalizationManager.GetString("Editor_Return")};
            var answer=await d.ShowAsync();
            if(answer==ContentDialogResult.None || (answer==ContentDialogResult.Primary&&!Save(true))){exit=false;return;}
            closing=true;
            if(exit)
            {
                owner.ExitAfterBatch();
                closing=false;
                exit=false;
            }
            else Close();
        }finally{prompt=false;}
    }
}
