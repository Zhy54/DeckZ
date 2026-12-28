using DeckZ.Classes;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using System;
using System.Collections.Generic;
using System.Linq;
using Windows.Foundation;
using static DeckZ.EditorUi;

namespace DeckZ;

internal sealed partial class BatchWindow
{
    // The two leading columns scroll away. Only the name cell stops at the viewport edge.
    const int IconColumn=1, NameColumn=2, Gap=8;
    static readonly int[] Defaults={142,140,180,290,170,260,140};
    static readonly int[] Minimum={108,140,116,140,104,96,94};
    readonly int[] requested=(int[])Defaults.Clone();
    readonly ScrollViewer across=new(){
        HorizontalScrollMode=ScrollMode.Enabled,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,
        VerticalScrollMode=ScrollMode.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled
    };
    sealed record Band(FrameworkElement[] Cells,StackPanel Name,TranslateTransform Shift,StackPanel Tail,RectangleGeometry Mask,Border Edge);
    readonly List<Band> bands=new();
    readonly SolidColorBrush edgeInk=new(Microsoft.UI.Colors.SteelBlue);
    int ColumnLimit(int col) => col==NameColumn
        ? Math.Clamp((int)(across.ActualWidth>0 ? across.ActualWidth*.45 : 480),Minimum[col],600)
        : col==0||col==6 ? 520 : 1600;

    void BuildBand(StackPanel panel,FrameworkElement mark,FrameworkElement[] cells,bool isHeader)
    {
        panel.Spacing=0;
        mark.Width=28;
        panel.Children.Add(mark);
        var name=Line(0);
        var shift=new TranslateTransform();
        name.RenderTransform=shift;
        var tail=Line(0);
        var mask=new RectangleGeometry();
        var edge=new Border{Width=2,HorizontalAlignment=HorizontalAlignment.Center,IsHitTestVisible=false};
        for(int i=0;i<cells.Length;i++)
        {
            var target=i<NameColumn?panel:i==NameColumn?name:tail;
            if(i==NameColumn)panel.Children.Add(name);
            if(i==NameColumn+1)panel.Children.Add(tail);
            target.Children.Add(cells[i]);
            var gap=new Grid{Width=Gap};
            if(isHeader && i!=IconColumn)gap.Children.Add(new ColumnGrip(this,i));
            if(i==NameColumn)gap.Children.Add(edge);
            target.Children.Add(gap);
            if(i>NameColumn)
            {
                var cell=cells[i];
                cell.GotFocus+=(_,_)=>Reveal(cell);
            }
        }
        bands.Add(new(cells,name,shift,tail,mask,edge));
    }

    void InitWidths()
    {
        if(ProfileStore.Options.ColumnWidths is {Length:7} saved)
            for(int i=0;i<saved.Length;i++)
                if(i!=IconColumn)requested[i]=Math.Clamp(saved[i],Minimum[i],1600);
        ApplyWidths();
        across.ViewChanged+=(_,_)=>PinNames();
        across.SizeChanged+=(_,_)=>ApplyWidths();
        bands[0].Name.SizeChanged+=(_,_)=>PinNames();
        root.Loaded+=(_,_)=>PinNames();
    }

    void ApplyWidths()
    {
        for(int i=0;i<requested.Length;i++)
        {
            int width=i==IconColumn?Defaults[i]:Math.Clamp(requested[i],Minimum[i],ColumnLimit(i));
            foreach(var band in bands)if(band.Cells[i].Width!=width)band.Cells[i].Width=width;
        }
        DispatcherQueue.TryEnqueue(PinNames);
    }
    void SaveWidths()
    {
        try{ManagementClient.Current.ChangeOptions(ProfileStore.Options with{ColumnWidths=(int[])requested.Clone()});}
        catch(Exception ex){warning.Text=LocalizationManager.GetString("Editor_WidthError")+ex.Message;}
    }
    void ResetWidths()
    {
        Defaults.CopyTo(requested,0);
        ApplyWidths();
        SaveWidths();
    }
    void ResizeColumn(int col,double width)
    {
        if(col==IconColumn)return;
        requested[col]=Math.Clamp((int)Math.Round(width),Minimum[col],ColumnLimit(col));
        ApplyWidths();
    }
    void FitColumn(int col)
    {
        if(col==IconColumn)return;
        IEnumerable<string> values=col switch
        {
            0=>tabs.Select(t=>t.Header.ToString()),
            6=>VisibleRows().Select(r=>r.Value.Group?.DisplayText??LocalizationManager.GetString("Editor_Ungrouped")),
            _=>VisibleRows().Select(r=>r.Fields[col-2].Text)
        };
        var probe=new TextBlock{TextWrapping=TextWrapping.NoWrap,FontSize=bands[0].Cells[col] is Control c?c.FontSize:14};
        double width=Minimum[col];
        foreach(var value in values)
        {
            probe.Text=value;
            probe.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
            width=Math.Max(width,Math.Ceiling(probe.DesiredSize.Width)+56);
        }
        ResizeColumn(col,Math.Min(width,Math.Max(Defaults[col],across.ActualWidth*.8)));
        SaveWidths();
    }
    void PinNames()
    {
        if(bands.Count==0)return;
        double shift=Math.Max(0,across.HorizontalOffset-bands[0].Name.ActualOffset.X);
        foreach(var b in bands)
        {
            b.Shift.X=shift;
            if(shift>0)
            {
                b.Mask.Rect=new Rect(shift,0,10000,2000);
                if(b.Tail.Clip==null)b.Tail.Clip=b.Mask;
                b.Edge.Background=edgeInk;
            }
            else
            {
                b.Tail.Clip=null;
                b.Edge.Background=null;
            }
        }
    }
    void Reveal(FrameworkElement cell)
    {
        if(across.ActualWidth<=0 || cell is not Control { FocusState: FocusState.Keyboard })return;
        double x=cell.TransformToVisual(across).TransformPoint(new Point()).X;
        double left = across.HorizontalOffset > bands[0].Name.ActualOffset.X ? bands[0].Name.ActualWidth : 0;
        double right = across.ViewportWidth;
        double offset = cell.ActualWidth >= right - left || x < left
            ? x - left : Math.Max(0, x + cell.ActualWidth - right);
        if (Math.Abs(offset) > .5)
            across.ChangeView(Math.Clamp(across.HorizontalOffset + offset, 0, across.ScrollableWidth), null, null, true);
    }
    sealed partial class ColumnGrip : UserControl
    {
        internal ColumnGrip(BatchWindow owner,int column)
        {
            Width=Gap;
            IsTabStop=false;
            ProtectedCursor=InputSystemCursor.Create(InputSystemCursorShape.SizeWestEast);
            var divider=new Border{Width=2,CornerRadius=new CornerRadius(1),Margin=new Thickness(0,5,0,3),
                Background=owner.edgeInk,Opacity=.45,HorizontalAlignment=HorizontalAlignment.Center};
            var hit=new Grid{Background=new SolidColorBrush(Microsoft.UI.Colors.Transparent)};
            hit.Children.Add(divider);
            Content=hit;
            HorizontalContentAlignment=HorizontalAlignment.Stretch;
            VerticalContentAlignment=VerticalAlignment.Stretch;
            ToolTipService.SetToolTip(this,LocalizationManager.GetString("Editor_WidthTip"));
            double start=0,width=0;
            uint? drag=null;
            PointerEntered+=(_,_)=>divider.Opacity=1;
            PointerExited+=(_,_)=>{if(drag==null)divider.Opacity=.45;};
            PointerPressed+=(_,e)=>{
                var p=e.GetCurrentPoint(owner.root);
                if(!p.Properties.IsLeftButtonPressed||!CapturePointer(e.Pointer))return;
                drag=e.Pointer.PointerId;start=p.Position.X;
                width=owner.bands[0].Cells[column].Width;
                e.Handled=true;
            };
            PointerMoved+=(_,e)=>{
                if(e.Pointer.PointerId!=drag)return;
                owner.ResizeColumn(column,width+e.GetCurrentPoint(owner.root).Position.X-start);
                e.Handled=true;
            };
            void End()
            {
                if(drag==null)return;
                drag=null;divider.Opacity=.45;
                owner.SaveWidths();
            }
            PointerReleased+=(_,e)=>{if(e.Pointer.PointerId==drag){End();ReleasePointerCapture(e.Pointer);e.Handled=true;}};
            PointerCaptureLost+=(_,_)=>End();
            DoubleTapped+=(_,e)=>{owner.FitColumn(column);e.Handled=true;};
            RightTapped+=(_,e)=>{owner.ResizeColumn(column,Defaults[column]);owner.SaveWidths();e.Handled=true;};
        }
    }
}
