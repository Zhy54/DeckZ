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
    void BuildHistory()
    {
        var panel=HistoryPanel;
        panel.Children.Clear();
        var opts=draft.Options;
        var auto=BackupSwitch;
        auto.IsOn=opts.Weekly;
        var days=Choice(new[]{LocalizationManager.GetString("Editor_Daily"),LocalizationManager.GetString("Editor_Weekly"),LocalizationManager.GetString("Editor_Fortnight"),LocalizationManager.GetString("Editor_Monthly")},Array.IndexOf(new[]{1,7,14,30},opts.Days),117);
        var count=Choice(new[]{LocalizationManager.GetString("Editor_Keep",3),LocalizationManager.GetString("Editor_Keep",5),LocalizationManager.GetString("Editor_Keep",10),LocalizationManager.GetString("Editor_Keep",20)},Array.IndexOf(new[]{3,5,10,20},opts.Keep),132);
        var options=new FlowLine();options.Children.Add(days);options.Children.Add(count);
        panel.Children.Add(options);
        void ScheduleVisibility()
        {
            options.Visibility=auto.IsOn ? Visibility.Visible : Visibility.Collapsed;
            ScheduleCard.Description=auto.IsOn ? LocalizationManager.GetString("Editor_Policy") : null;
        }
        ScheduleVisibility();
        var empty=Label(SectionText("EmptyHistory"));
        var note=Label("");
        note.Visibility=Visibility.Collapsed;
        note.RegisterPropertyChangedCallback(TextBlock.TextProperty,(_,_)=>
            note.Visibility=string.IsNullOrEmpty(note.Text) ? Visibility.Collapsed : Visibility.Visible);
        var history=new ListView{MaxHeight=194,MinHeight=48,SelectionMode=ListViewSelectionMode.Single};
        string[] files=Array.Empty<string>();
        void Refresh()
        {
            history.SelectedIndex=-1;
            files=ProfileStore.List();
            empty.Visibility=files.Length==0 ? Visibility.Visible : Visibility.Collapsed;
            history.Visibility=files.Length==0 ? Visibility.Collapsed : Visibility.Visible;
            history.ItemsSource=files.Select(f=>(File.Exists(f+".lock")?"🔒 ":"　 ")+File.GetLastWriteTime(f).ToString("yyyy-MM-dd HH:mm:ss")+"    "+
                LocalizationManager.GetString("Editor_"+Path.GetFileName(f).Split('-')[0])+"    "+Math.Ceiling(new FileInfo(f).Length/1024d)+" KB").ToArray();
        }
        void Try(Action action)
        {
            try{action();}
            catch(Exception ex){note.Text=ex.Message;}
        }
        void StageSchedule()
        {
            if(days.SelectedIndex<0||count.SelectedIndex<0)return;
            Try(()=>EditOptions(draft.Options with{Weekly=auto.IsOn,
                Days=new[]{1,7,14,30}[days.SelectedIndex],Keep=new[]{3,5,10,20}[count.SelectedIndex]}));
        }
        days.SelectionChanged+=(_,_)=>StageSchedule();count.SelectionChanged+=(_,_)=>StageSchedule();saveSchedule=()=>{ScheduleVisibility();StageSchedule();};
        var actions = new Grid { ColumnSpacing = 8 };
        Button AddAction(string key, Action run = null)
        {
            var label = LocalizationManager.GetString(key);
            var button = new Button
            {
                Content = new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center },
                Padding = new Thickness(6, 5, 6, 5),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch
            };
            if (run != null) button.Click += (_, _) => run();
            Grid.SetColumn(button, actions.ColumnDefinitions.Count);
            actions.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            actions.Children.Add(button);
            return button;
        }
        AddAction("Editor_Now",()=>Try(()=>{
            ManagementClient.Current.Call(new("backup"));Refresh();note.Text=LocalizationManager.GetString("Editor_Copied");
        }));
        var lockBackup = AddAction("Editor_Lock",()=>Try(()=>{
            if(history.SelectedIndex<0){note.Text=LocalizationManager.GetString("Editor_Choose");return;}
            int index=history.SelectedIndex;
            var file=files[index]+".lock";
            ManagementClient.Current.Call(new("protect", Text:file));
            Refresh();history.SelectedIndex=index;
        }));
        AddAction("Editor_Directory", () => Try(() => System.Diagnostics.Process.Start(
            new System.Diagnostics.ProcessStartInfo(ProfileStore.History) { UseShellExecute = true })));
        var restore = AddAction("Editor_Restore");
        panel.Children.Add(actions);
        panel.Children.Add(empty);
        panel.Children.Add(history);
        var confirm = new CheckBox { Template = SettingsCheck, Content = LocalizationManager.GetString("Editor_Confirm") };
        panel.Children.Add(confirm);
        panel.Children.Add(note);
        void Selection()
        {
            confirm.IsChecked=false;
            restore.IsEnabled=false;
            lockBackup.IsEnabled = history.SelectedIndex >= 0;
            confirm.Visibility = lockBackup.IsEnabled ? Visibility.Visible : Visibility.Collapsed;
        }
        history.SelectionChanged+=(_,_)=>Selection();
        confirm.Checked+=(_,_)=>restore.IsEnabled=history.SelectedIndex>=0;
        confirm.Unchecked+=(_,_)=>restore.IsEnabled=false;
        Selection();
        restore.Click+=(_,_)=>{
            if(history.SelectedIndex<0||confirm.IsChecked!=true){note.Text=LocalizationManager.GetString("Editor_ConfirmError");return;}
            if (!CanRestore()) return;
            Try(()=>{
                ManagementClient.Current.RestoreProfile(files[history.SelectedIndex]);
                Restored();
                note.Text=LocalizationManager.GetString("Editor_Restored");
                restore.IsEnabled=false;
                Refresh();
            });
        };
        refreshHistory=()=>Try(()=>{
            if(!files.SequenceEqual(ProfileStore.List()))Refresh();
        });
        Try(Refresh);

    }
}
