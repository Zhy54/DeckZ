using System;
using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;

namespace DeckZ;

// Keep every command fully visible when the available width changes.
internal sealed class FlowLine : Panel
{
    protected override Size MeasureOverride(Size size) => LayoutLine(size.Width, true);
    protected override Size ArrangeOverride(Size size)
    {
        LayoutLine(size.Width, false);
        return size;
    }
    Size LayoutLine(double limit, bool measure)
    {
        double x=0, y=0, height=0, max=0;
        foreach (var item in Children)
        {
            if (item.Visibility == Visibility.Collapsed) continue;
            if (measure) item.Measure(new Size(limit, double.PositiveInfinity));
            var size=item.DesiredSize;
            if (x>0 && x+size.Width>limit)
            {
                y+=height+8;
                x=height=0;
            }
            if (!measure) item.Arrange(new Rect(x,y,size.Width,size.Height));
            height=Math.Max(height,size.Height);
            max=Math.Max(max,x+size.Width);
            x+=size.Width+8;
        }
        return new Size(max,y+height);
    }
}

public sealed partial class SettingsWindow
{
    static readonly string[] sectionKeys={"General","Layout","TabViews","Editing","Backup","Advanced","WinX","About"};
    static readonly string[] sectionGlyphs={"\uE713","\uE771","\uE8A5","\uE70F","\uE896","\uE9E9","\uE756","\uE946"};
    FrameworkElement[] headings;
    readonly TextBlock[] labels = new TextBlock[sectionKeys.Length];
    Action saveSchedule, refreshHistory;
    string historyLanguage;
    bool winXSectionReady;
    private void ExpandAccountSettings(Expander sender, ExpanderExpandingEventArgs args)
    {
        if (sender.Content == null) BuildAccountSettings();
    }

    private void ExpandLaunchOptions(Expander sender, ExpanderExpandingEventArgs args)
    {
        if (sender.Content == null) BuildLaunchOptions();
    }
    static string SectionText(string key) => LocalizationManager.GetString("Section"+key);

    void InitializeSections()
    {
        Sections.Children.Insert(Sections.Children.IndexOf(AboutHeading), winXSection);
        headings=new FrameworkElement[]{SettingsHeading,LayoutHeading,TabViewsHeading,EditHeading,BackupHeading,AdvancedGroup,winXSection,AboutHeading};
        InitializeTabViews();
        for(int i=0;i<headings.Length;i++)
        {
            var row = new StackPanel { Orientation=Orientation.Horizontal, Spacing=12 };
            row.Children.Add(new FontIcon { Glyph=sectionGlyphs[i], FontSize=16 });
            labels[i]=new TextBlock { VerticalAlignment=VerticalAlignment.Center };
            row.Children.Add(labels[i]);
            Navigation.Items.Add(row);
        }
        Navigation.ItemClick += (_, e) => JumpToSection(Navigation.Items.IndexOf(e.ClickedItem));
        Container.SizeChanged += (_, e) => {
            bool compact=e.NewSize.Width<790;
            Navigation.Width=compact ? 52 : 174;
            foreach(var label in labels) label.Visibility=compact ? Visibility.Collapsed : Visibility.Visible;
        };
        CaptureBox.ValueChanged += (_,_)=>ChangeRanges();
        ReleaseBox.ValueChanged += (_,_)=>ChangeRanges();
        ResetSnap.Click += (_,_)=>SaveLocalOptions(LocalOptions.Current with { SnapCapture=15, SnapRelease=30 });
        Activated+=(_,e)=>{ if(e.WindowActivationState!=WindowActivationState.Deactivated)
        {
            if (winXSectionReady) RefreshWinXSection();
        } };
        SettingsScroll.ViewChanged+=(_,_)=>MarkSection();
        Sections.SizeChanged+=(_,_)=>MarkSection();
        SettingsScroll.SizeChanged+=(_,_)=>MarkSection();
        SettingsScroll.Loaded+=(_,_)=>MarkSection();
        BackupSwitch.Toggled+=(_,_)=>saveSchedule?.Invoke();
        SnapSwitch.Toggled+=(_,_)=>{
            if(loadingLocal || SnapSwitch.IsOn==LocalOptions.Current.SnapGrid)return;
            if(!(LocalOptions.Current with{SnapGrid=SnapSwitch.IsOn}).Store())
                SnapSwitch.IsOn=LocalOptions.Current.SnapGrid;
        };
    }

    void LocalizeSections()
    {
        for(int i=0;i<headings.Length;i++)
        {
            labels[i].Text=SectionText(sectionKeys[i]);
            var row=(FrameworkElement)Navigation.Items[i];
            ToolTipService.SetToolTip(row,labels[i].Text);
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(row,labels[i].Text);
        }
        AdvancedHeading.Text=SectionText("Advanced");
        AdvancedHint.Text=SectionText("AdvancedHint");
        CaptureCard.Header=SectionText("Capture");
        ReleaseCard.Header=SectionText("Release");
        CaptureCard.Description=SectionText("CaptureHint");
        ReleaseCard.Description=SectionText("ReleaseHint");
        ResetSnap.Content=SectionText("ResetSnap");
        LoadRanges();
        LayoutHeading.Text=SectionText("Layout");
        LocalizeTabViews();
        EditHeading.Text=SectionText("Editing");
        BatchCard.Header=LocalizationManager.GetString("Editor_Batch");
        AppearanceCard.Header=LocalizationManager.GetString("Editor_Appearance");
        BatchAction.Content=SectionText("Open");
        AppearanceAction.Content=SectionText("Theme");
        AccountDisplayCard.Header = AccountText("Account");
        LaunchOptionsCard.Header = AccountText("LaunchOptions");
        if (AccountDisplayCard.IsExpanded) BuildAccountSettings();
        else AccountDisplayCard.Content = null;
        if (LaunchOptionsCard.IsExpanded) BuildLaunchOptions();
        else LaunchOptionsCard.Content = null;
        ScheduleCard.Header=SectionText("Schedule");
        SnapCard.Header=SectionText("Snap");
        SnapCard.Description=SectionText("SnapHint");
        SnapSwitch.IsOn=LocalOptions.Current.SnapGrid;
        foreach(var toggle in new[]{DefaultBatch,BackupSwitch,SnapSwitch})
        {
            toggle.OnContent=LocalizationManager.GetString("ToggleSwitchOn");
            toggle.OffContent=LocalizationManager.GetString("ToggleSwitchOff");
        }
        var lang=LocalizationManager.GetCurrentLanguage();
        if(historyLanguage!=lang)
        {
            saveSchedule=null;
            refreshHistory = null;
            HistoryPanel.Children.Clear();
            historyLanguage=lang;
        }
        if (winXSectionReady) RefreshWinXSection();
        else if (winXSection.Children.Count == 0)
            winXSection.Children.Add(new TextBlock { Text = SectionText("WinX"), FontSize = 20,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold });
        MarkSection();
    }

    double Top(int i)=>headings[i].TransformToVisual(Sections).TransformPoint(new Point()).Y;
    void LoadRanges()
    {
        var o=LocalOptions.Current;
        CaptureBox.Value=o.SnapCapture;
        ReleaseBox.Minimum=o.SnapCapture+5;
        ReleaseBox.Value=o.SnapRelease;
    }

    void ChangeRanges()
    {
        if(loadingLocal)return;
        var o=LocalOptions.Current;
        int capture=double.IsFinite(CaptureBox.Value) ? Math.Clamp((int)Math.Round(CaptureBox.Value),5,30) : o.SnapCapture;
        int release=double.IsFinite(ReleaseBox.Value) ? Math.Clamp((int)Math.Round(ReleaseBox.Value),capture+5,45) : Math.Max(o.SnapRelease,capture+5);
        SaveLocalOptions(o with { SnapCapture=capture, SnapRelease=release });
    }

    internal void ShowPageViewSettings()
    {
        void Show() => JumpToSection(Array.IndexOf(headings, ProfileStore.Options.PerTabSettingsEnabled ? TabViewsHeading : AdvancedGroup));
        if (Sections.IsLoaded)
        {
            DispatcherQueue.TryEnqueue(Show);
            return;
        }
        RoutedEventHandler loaded = null;
        loaded = (_, _) =>
        {
            Sections.Loaded -= loaded;
            DispatcherQueue.TryEnqueue(Show);
        };
        Sections.Loaded += loaded;
    }

    void JumpToSection(int index)
    {
        if(index<0)return;
        if (headings[index] == BackupHeading)
        {
            if (refreshHistory == null) BuildHistory();
            else refreshHistory();
        }
        if (headings[index] == winXSection && !winXSectionReady)
        {
            winXSectionReady = true;
            RefreshWinXSection();
        }
        if (headings[index] == AdvancedGroup) AdvancedGroup.IsExpanded=true;
        Sections.UpdateLayout();
        SettingsScroll.ChangeView(null,Math.Clamp(Top(index),0,SettingsScroll.ScrollableHeight),null,true);
        Navigation.SelectedIndex=index;
    }

    void MarkSection()
    {
        if(!Sections.IsLoaded)return;
        int active=0;
        double offset=SettingsScroll.VerticalOffset;
        double marker=offset+Math.Max(48,SettingsScroll.ViewportHeight*.14);
        for(int i=1;i<headings.Length;i++)
            if(Top(i)<=marker)active=i;
        if(offset>0 && offset>=SettingsScroll.ScrollableHeight-1) active=headings.Length-1;
        Navigation.SelectedIndex=active;
        double bottom = offset + SettingsScroll.ViewportHeight;
        if (refreshHistory == null && Top(Array.IndexOf(headings, BackupHeading)) <= bottom)
            BuildHistory();
        if (!winXSectionReady && Top(Array.IndexOf(headings, winXSection)) <= bottom)
        {
            winXSectionReady = true;
            RefreshWinXSection();
        }
    }
}
