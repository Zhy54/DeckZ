using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using DeckZ.Classes;
using DeckZ.Controls.GridViewItems;
using static DeckZ.EditorUi;
using Tab=Microsoft.UI.Xaml.Controls.TabViewItem;
using Forms=System.Windows.Forms;

namespace DeckZ;

internal record Palette(string Name,int Mode,bool Accent,string[] Light,string[] Dark)
{
    internal static Palette Default=>new(LocalizationManager.GetString("Editor_Bay"),0,false,
        new[]{"F0F4F8","CEDAE4","FFFFFF","203043","DFEAF3","3A5268","B8DEFA","103453","0078B7"},
        new[]{"171D25","394757","202934","E6EFF6","252F3E","BDCEDF","384F6C","FFFFFF","72CBFF"});
    internal static string Library=>Directory.CreateDirectory(Path.Combine(ProfileStore.Root,"Themes")).FullName;
    internal static string Active=>Path.Combine(UserSettingsClass.SettingsDir,"active-theme.json");
    internal static SolidColorBrush Brush(string hex)
    {
        if(hex.Length!=6 || !uint.TryParse(hex,NumberStyles.HexNumber,CultureInfo.InvariantCulture,out var n))
            throw new FormatException(LocalizationManager.GetString("Editor_Hex"));
        return new(Windows.UI.Color.FromArgb(255,(byte)(n>>16),(byte)(n>>8),(byte)n));
    }
    internal static Palette Read(string path)
    {
        if(new FileInfo(path).Length>32768)throw new InvalidDataException(LocalizationManager.GetString("Editor_Large"));
        var p=JsonSerializer.Deserialize<Palette>(File.ReadAllText(path));
        if(p?.Light?.Length!=9||p.Dark?.Length!=9||p.Mode<0||p.Mode>2||string.IsNullOrWhiteSpace(p.Name))
            throw new InvalidDataException(LocalizationManager.GetString("Editor_Invalid"));
        foreach(var s in p.Light.Concat(p.Dark))Brush(s);
        return p;
    }
    internal void Write(string path)
    {
        File.WriteAllText(path+".new",JsonSerializer.Serialize(this,new JsonSerializerOptions{WriteIndented=true}));
        File.Move(path+".new",path,true);
    }
}

public sealed partial class MainWindow
{
    internal Palette ThemeColors=Palette.Default;
    void LoadPalette()
    {
        try { ApplyPalette(Palette.Read(Palette.Active)); }
        catch { ApplyPalette(Palette.Default); }
    }
    internal void ApplyPalette(Palette theme)
    {
        ThemeColors=theme;
        Container.RequestedTheme=(ElementTheme)theme.Mode;
        PaintTabs();
    }
    string[] ColorsNow=>Container.ActualTheme==ElementTheme.Dark?ThemeColors.Dark:ThemeColors.Light;
    void HeaderLoaded(object sender,RoutedEventArgs e)
    {
        var b=(Border)sender;
        for(DependencyObject node=b;node!=null;node=VisualTreeHelper.GetParent(node))
            if(node is Tab tab){b.Tag=tab;PaintHeader(b,tab);break;}
    }
    void PaintHeader(Border border,Tab tab)
    {
        bool active=tab==CurrentPage;
        var c=ColorsNow;
        border.Background=Palette.Brush(c[active?6:4]);
        ((TextBlock)border.Child).Foreground=Palette.Brush(c[active?7:5]);
        border.BorderThickness=new Thickness(0,0,0,3);
        border.BorderBrush=!active?new SolidColorBrush(Microsoft.UI.Colors.Transparent):
            ThemeColors.Accent&&_tabColors.TryGetValue(tab,out var marker)?new SolidColorBrush(marker):Palette.Brush(c[8]);
    }
    void PaintTabs()
    {
        if(HomeFrame==null||GridViewBackground==null||MainTabView==null||Container==null)return;
        QueueRows();
        var c=ColorsNow;
        Container.Background=Palette.Brush(c[0]);HomeFrame.BorderBrush=Palette.Brush(c[1]);
        GridViewBackground.Background=Palette.Brush(c[2]);MainTabView.Background=Palette.Brush(c[4]);
        var ink=Palette.Brush(c[3]);
        void Paint(DependencyObject node)
        {
            if(node is Border border && border.Tag is Tab t){PaintHeader(border,t);return;}
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(node);i++)Paint(VisualTreeHelper.GetChild(node,i));
        }
        foreach(var tab in Pages)
        {
            Paint(tab);
            if(tab.Tag is System.Collections.Generic.List<UserControl> items)
                foreach(var tile in items.OfType<GridViewTile>()) tile.PaintLabel(ink);
        }
        foreach(var tile in ItemsGridView.Items.OfType<GridViewTile>())tile.PaintLabel(ink);
    }
}

public sealed partial class SettingsWindow
{
    void Batch_Click(object sender,RoutedEventArgs e)=>ManagementClient.Current.OpenBatch();
    async void Appearance_Click(object sender,RoutedEventArgs e)
    {
        var owner=ManagementClient.Current;
        var before=owner.ThemeColors;
        var draft=before with{Light=before.Light.ToArray(),Dark=before.Dark.ToArray()};
        var panel=new StackPanel{Spacing=8,Margin=new Thickness(0,0,18,0)};
        var note=Label(LocalizationManager.GetString("Editor_Hint"));
        var name=new TextBox{Text=draft.Name,PlaceholderText=LocalizationManager.GetString("Editor_ThemeName"),MaxLength=40};
        var mode=Choice(new[]{LocalizationManager.GetString("Editor_System"),LocalizationManager.GetString("Editor_Light"),LocalizationManager.GetString("Editor_Dark")},draft.Mode,144);
        var side=Choice(new[]{LocalizationManager.GetString("Editor_EditLight"),LocalizationManager.GetString("Editor_EditDark")},owner.State.Dark?1:0,140);
        var accent=new CheckBox{Content=LocalizationManager.GetString("Editor_Accent"),IsChecked=draft.Accent};
        panel.Children.Add(name);
        var controls=new FlowLine();controls.Children.Add(mode);controls.Children.Add(side);panel.Children.Add(controls);
        panel.Children.Add(accent);
        var keys=new[]{LocalizationManager.GetString("Editor_Frame"),LocalizationManager.GetString("Editor_Edge"),LocalizationManager.GetString("Editor_Home"),LocalizationManager.GetString("Editor_Labels"),LocalizationManager.GetString("Editor_Strip"),LocalizationManager.GetString("Editor_Text"),LocalizationManager.GetString("Editor_Active"),LocalizationManager.GetString("Editor_ActiveText"),LocalizationManager.GetString("Editor_Line")};
        var boxes=new TextBox[9];
        var chips=new Border[9];
        bool loading=false;
        string[] Values()=>side.SelectedIndex==1?draft.Dark:draft.Light;
        bool Preview()
        {
            if(loading)return false;
            try{
                var values=boxes.Select(b=>b.Text.Trim().TrimStart('#').ToUpperInvariant()).ToArray();
                for(int i=0;i<9;i++)chips[i].Background=Palette.Brush(values[i]);
                values.CopyTo(Values(),0);
                draft=draft with{Name=name.Text.Trim(),Mode=mode.SelectedIndex,Accent=accent.IsChecked==true};
                owner.ApplyPalette(draft);
                note.Text=LocalizationManager.GetString("Editor_Live");
                return true;
            }catch(Exception ex){note.Text=ex.Message;return false;}
        }
        void Load()
        {
            loading=true;
            name.Text=draft.Name;mode.SelectedIndex=draft.Mode;accent.IsChecked=draft.Accent;
            for(int i=0;i<9;i++)boxes[i].Text=Values()[i];
            loading=false;Preview();
        }
        for(int i=0;i<9;i++)
        {
            int idx=i;
            var line=new Grid{ColumnSpacing=7,Tag="PaletteRow"};
            foreach(var w in new[]{new GridLength(1,GridUnitType.Star),GridLength.Auto,GridLength.Auto,GridLength.Auto})
                line.ColumnDefinitions.Add(new ColumnDefinition{Width=w});
            line.Children.Add(Label(keys[i]));
            chips[i]=new Border{Width=26,Height=26,CornerRadius=new CornerRadius(4)};
            line.Children.Add(chips[i]);
            boxes[i]=new TextBox{Width=98,MaxLength=7};line.Children.Add(boxes[i]);
            boxes[i].TextChanged+=(_,_)=>Preview();
            var reset=Btn(LocalizationManager.GetString("Editor_RevertColor"),()=>boxes[idx].Text=(side.SelectedIndex==1?Palette.Default.Dark:Palette.Default.Light)[idx]);
            reset.MinWidth=60;line.Children.Add(reset);
            for(int j=1;j<4;j++)Grid.SetColumn((FrameworkElement)line.Children[j],j);
            panel.Children.Add(line);
        }
        Load();
        mode.SelectionChanged+=(_,_)=>Preview();side.SelectionChanged+=(_,_)=>Load();accent.Click+=(_,_)=>Preview();
        var actions=new FlowLine();
        actions.Children.Add(Btn(LocalizationManager.GetString("Editor_Default"),()=>{draft=Palette.Default;Load();}));
        actions.Children.Add(Btn(LocalizationManager.GetString("Editor_Import"),()=>{
            try{
                using var d=new Forms.OpenFileDialog{InitialDirectory=Palette.Library,Filter=LocalizationManager.GetString("Editor_Theme")+"|*.json"};
                if(d.ShowDialog()==Forms.DialogResult.OK){draft=Palette.Read(d.FileName);Load();}
            }catch(Exception ex){note.Text=ex.Message;}
        }));
        actions.Children.Add(Btn(LocalizationManager.GetString("Editor_Export"),()=>{
            try{
                if(!Preview())return;
                using var d=new Forms.SaveFileDialog{InitialDirectory=Palette.Library,FileName="DeckZ.deckztheme.json",Filter=LocalizationManager.GetString("Editor_Theme")+"|*.json"};
                if(d.ShowDialog()==Forms.DialogResult.OK)draft.Write(d.FileName);
            }catch(Exception ex){note.Text=ex.Message;}
        }));
        actions.Children.Add(Btn(LocalizationManager.GetString("Editor_Folder"),()=>System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Palette.Library){UseShellExecute=true})));
        foreach(var action in actions.Children.OfType<Button>()) action.Padding=new Thickness(6,5,6,5);
        panel.Children.Add(actions);panel.Children.Add(note);
        var dialog=new ContentDialog{Title=LocalizationManager.GetString("Editor_Appearance"),Content=new ScrollViewer{Content=panel,HorizontalContentAlignment=HorizontalAlignment.Stretch,MaxHeight=Math.Max(140,Container.ActualHeight-220)},XamlRoot=Content.XamlRoot,PrimaryButtonText=LocalizationManager.GetString("Editor_Set"),CloseButtonText=LocalizationManager.GetString("Editor_Cancel")};
        dialog.Resources["ContentDialogMinWidth"]=Math.Min(490d,Container.ActualWidth-52);
        dialog.PrimaryButtonClick+=(_,args)=>{
            try{
                if(!Preview()||draft.Name.Length==0||UserSettingsClass.RestartPending){args.Cancel=true;note.Text=LocalizationManager.GetString("Editor_Check");return;}
                owner.Call(new("palette", Value:true, Palette:draft));
            }catch(Exception ex){note.Text=ex.Message;args.Cancel=true;}
        };
        if(await dialog.ShowAsync()!=ContentDialogResult.Primary)owner.Send(new("palette", "cancel", Palette:before));
    }
}
