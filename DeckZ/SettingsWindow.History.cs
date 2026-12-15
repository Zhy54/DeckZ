using System;
using System.IO;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using DeckZ.Classes;
using static DeckZ.EditorUi;

namespace DeckZ;

public sealed partial class SettingsWindow
{
    async void History_Click(object sender,RoutedEventArgs e)
    {
        var panel=new StackPanel{Spacing=10};
        var opts=ProfileStore.Options;
        var auto=new CheckBox{IsChecked=opts.Weekly,Content=LocalizationManager.GetString("Editor_Auto")};
        var days=Choice(new[]{LocalizationManager.GetString("Editor_Daily"),LocalizationManager.GetString("Editor_Weekly"),LocalizationManager.GetString("Editor_Fortnight"),LocalizationManager.GetString("Editor_Monthly")},Array.IndexOf(new[]{1,7,14,30},opts.Days),117);
        var count=Choice(new[]{LocalizationManager.GetString("Editor_Keep",3),LocalizationManager.GetString("Editor_Keep",5),LocalizationManager.GetString("Editor_Keep",10),LocalizationManager.GetString("Editor_Keep",20)},Array.IndexOf(new[]{3,5,10,20},opts.Keep),132);
        var options=Line();options.Children.Add(auto);options.Children.Add(days);options.Children.Add(count);
        panel.Children.Add(options);
        panel.Children.Add(Label(LocalizationManager.GetString("Editor_Policy")));
        var note=Label("");
        var history=new ListView{Height=194,SelectionMode=ListViewSelectionMode.Single};
        string[] files=Array.Empty<string>();
        void Refresh()
        {
            files=ProfileStore.List();
            history.ItemsSource=files.Select(f=>(File.Exists(f+".lock")?"🔒 ":"　 ")+File.GetLastWriteTime(f).ToString("yyyy-MM-dd HH:mm:ss")+"    "+
                LocalizationManager.GetString("Editor_"+Path.GetFileName(f).Split('-')[0])+"    "+Math.Ceiling(new FileInfo(f).Length/1024d)+" KB").ToArray();
        }
        void Try(Action action)
        {
            try{action();}
            catch(Exception ex){note.Text=ex.Message;}
        }
        void Persist()
        {
            if(days.SelectedIndex<0||count.SelectedIndex<0)return;
            Try(()=>ProfileStore.Change(ProfileStore.Options with{Weekly=auto.IsChecked==true,
                Days=new[]{1,7,14,30}[days.SelectedIndex],Keep=new[]{3,5,10,20}[count.SelectedIndex]}));
        }
        days.SelectionChanged+=(_,_)=>Persist();count.SelectionChanged+=(_,_)=>Persist();auto.Click+=(_,_)=>Persist();
        var actions=Line(3);
        actions.Children.Add(Btn(LocalizationManager.GetString("Editor_Now"),()=>Try(()=>{
            App.MainWindow.SaveAllTabs(true);ProfileStore.Backup("Manual");Refresh();note.Text=LocalizationManager.GetString("Editor_Copied");
        })));
        actions.Children.Add(Btn(LocalizationManager.GetString("Editor_Lock"),()=>Try(()=>{
            if(history.SelectedIndex<0){note.Text=LocalizationManager.GetString("Editor_Choose");return;}
            int index=history.SelectedIndex;
            var file=files[index]+".lock";
            if(File.Exists(file))File.Delete(file);else File.WriteAllText(file,"");
            Refresh();history.SelectedIndex=index;
        })));
        actions.Children.Add(Btn(LocalizationManager.GetString("Editor_Directory"),()=>Try(()=>System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(ProfileStore.History){UseShellExecute=true}))));
        foreach(var action in actions.Children.OfType<Button>()) action.Padding=new Thickness(6,5,6,5);
        panel.Children.Add(actions);panel.Children.Add(history);
        var confirm=new CheckBox{Content=LocalizationManager.GetString("Editor_Confirm")};
        history.SelectionChanged+=(_,_)=>confirm.IsChecked=false;
        panel.Children.Add(confirm);panel.Children.Add(note);
        var dialog=new ContentDialog{Title=LocalizationManager.GetString("Editor_History"),Content=panel,PrimaryButtonText=LocalizationManager.GetString("Editor_Restore"),CloseButtonText=LocalizationManager.GetString("Editor_Close"),XamlRoot=Content.XamlRoot};
        dialog.PrimaryButtonClick+=(_,args)=>{
            args.Cancel=true;
            if(history.SelectedIndex<0||confirm.IsChecked!=true){note.Text=LocalizationManager.GetString("Editor_ConfirmError");return;}
            Try(()=>{
                App.MainWindow.RestoreProfile(files[history.SelectedIndex]);
                note.Text=LocalizationManager.GetString("Editor_Restored");
                dialog.IsPrimaryButtonEnabled=false;
                Refresh();
            });
        };
        Try(Refresh);
        await dialog.ShowAsync();
    }
}
