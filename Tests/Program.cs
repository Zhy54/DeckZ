using DeckZ.Classes;
using DeckZ.Controls.GridViewItems;
using Microsoft.UI.Xaml.Controls;
using System.Diagnostics;
using System.Text.Json;
using System.Reflection;
using U=DeckZ.Classes.UserSettingsClass;
using Tab=Microsoft.UI.Xaml.Controls.TabViewItem;

namespace DeckZ;
public sealed partial class MainWindow
{
    static int count;
    static void Check(bool ok, string label)
    {
        if (!ok) throw new Exception("Failed: "+label);
        count++;
    }
    static void PipeChecks()
    {
        var id=@"Local\DeckZ.Tests."+Guid.NewGuid().ToString("N");
        using var server=new ActivationChannel(id);
        Check(server.Primary,"new primary");
        var requests=new System.Collections.Concurrent.ConcurrentQueue<LaunchRequest>();
        var listener=server.ListenAsync(x=>{ requests.Enqueue(x); return true; });
        foreach(var kind in new[]{"--open","--show","--show-winx","--show-winx-if-enabled","--show-home","--show-winx-if-enabled","--show"})
        {
            var info = new ProcessStartInfo(Environment.ProcessPath){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
            if(Path.GetFileNameWithoutExtension(Environment.ProcessPath)=="dotnet") info.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);
            info.ArgumentList.Add(id);
            info.ArgumentList.Add(kind);
            using var p=Process.Start(info);
            if (!p.WaitForExit(9000)) throw new Exception("client timeout");
            Check(p.ExitCode==0,"secondary forwarded "+kind+" "+server.LastFailure+" "+p.ExitCode+" "+p.StandardOutput.ReadToEnd()+p.StandardError.ReadToEnd());
            Check(requests.TryDequeue(out var command)&&command==Activation.Parse(new[]{"DeckZ.exe",kind}), "IPC command "+kind);
        }
        Check(requests.IsEmpty,"no duplicate calls");
        var startup=new LaunchQueue();
        Check(!startup.Ready && startup.Receive(LaunchRequest.Home)==null && startup.Receive(LaunchRequest.WinXIfEnabled)==null,"early side requests enter existing queue");
        Check(startup.Loaded()==LaunchRequest.WinXIfEnabled && startup.Ready && startup.Receive(LaunchRequest.Home)==LaunchRequest.Home,"last early destination then live requests");
        Console.WriteLine("PASS headless primary + seven independent pipe clients, foreground grants disabled");
    }
    static void ActivationChecks()
    {
        Check(Activation.Parse(new[]{"app"})==LaunchRequest.Default,"default");
        Check(Activation.Parse(new[]{"app","--show-winx"})==LaunchRequest.WinX,"right");
        Check(Activation.Parse(new[]{"app","--show"})==LaunchRequest.Show,"left");
        Check(Activation.Parse(new[]{"app","--show-winx","x"})==LaunchRequest.Default,"exact");
        var state=new TrayActivation();
        int old=state.Begin(),cur=state.Begin();
        Check(state.Finish(old,11,11,true,false,false)==TrayFollowup.None,"obsolete check");
        Check(state.Finish(cur,11,11,true,false,false)==TrayFollowup.Reactivate,"covered after showing");
        Check(state.Finish(cur,11,11,true,false,false)==TrayFollowup.None,"no repeated raise");
        Check(state.Finish(state.Begin(),11,12,true,false,false)==TrayFollowup.None,"new input");
        Check(state.Finish(state.Begin(),11,11,true,true,false)==TrayFollowup.None,"minimized");
        Check(state.Finish(state.Begin(),11,11,false,false,false)==TrayFollowup.None,"hidden");
        Check(state.Finish(state.Begin(),11,11,true,false,true)==TrayFollowup.ReorderOnly,"already foreground");
        Check(state.Finish(state.Begin(),0,0,true,false,false)==TrayFollowup.None,"unavailable input");
        int cancel=state.Begin(); state.Cancel();
        Check(state.Finish(cancel,11,11,true,false,false)==TrayFollowup.None,"explicit cancel");
        var a=ProfileLocation.Resolve("missing","A"); var b=ProfileLocation.Resolve("missing","B");
        Check(a.IsTest&&!a.IsDefault&&a.Root.EndsWith("TrialProfile"),"isolated by compilation");
        Check(a.Signal!=b.Signal&&a.Root!=b.Root&&a.Signal==ProfileLocation.Resolve("irrelevant","a").Signal,"path scope");
        Console.WriteLine("PASS activation decisions, cancellation, trial separation without markers");
    }
    static void LayoutChecks()
    {
        var equal=TabRowLayout.Measure(Enumerable.Repeat(120d,8),480,true,256);
        var shortRow=TabRowLayout.Measure(Enumerable.Repeat(120d,7),480,true,256);
        Check(equal.Lengths.SequenceEqual(new[]{4,4})&&equal.Width==120,"4 + 4");
        Check(shortRow.Lengths.SequenceEqual(new[]{4,3})&&shortRow.Width==120,"4 + 3 preserves column width");
        Check(TabRowLayout.Measure(Enumerable.Repeat(120d,8),480,false,256).Scrolls,"horizontal scroll");
        Check(TabRowLayout.Measure(Array.Empty<double>(),480,true,256).Columns==0,"no tabs");
        var ids=new[]{"first","group","third"};
        var board=new FreeLayout();
        board.Arrange(ids,2);
        Check(board["third"]==new FreePoint(0,1),"seed");
        Check(board.Move("group",ids,2.3125,1.5),"arbitrary offset");
        var point=board["group"];
        Check(point==new FreePoint(2.3125,1.5),"no rounding");
        Check(board.Move("first",ids,point.X,point.Y)&&!board["first"].Intersects(point)&&board["group"]==point,"collision");
        Check(!board.Move("third",ids,double.NaN,0)&&!board.Move("third",ids,99999,1),"bad move");
        Check(board.Move("third",ids,-1,-3)&&board["third"]==new FreePoint(0,0),"origin clamp");
        var next=new FreeLayout();
        next.Load(board.Snapshot(ids));
        next.Arrange(ids.Reverse().ToArray(),1);
        Check(next["group"]==point,"resize/reorder");
        Check(!next.Snapshot(ids.Take(1)).ContainsKey("group"),"removed slot pruned");
        next.Load(new(){["first"]=new(-1,0),["group"]=new(2,0),["third"]=new(2,0)});
        next.Arrange(ids,1);
        Check(next.Snapshot(ids).Values.Distinct().Count()==3,"repair invalid placement");
        var random=new Random(301);
        var many=Enumerable.Range(1,45).Select(n=>n.ToString()).ToArray();
        var stress=new FreeLayout();
        stress.Arrange(many,7);
        for(int i=0;i<300;i++)
        {
            var id=many[random.Next(many.Length)];
            Check(stress.Move(id,many,random.NextDouble()*10,random.NextDouble()*10)
                && many.All(other=>other==id||!stress[id].Intersects(stress[other])),"300 collision cases: "+i);
        }
        Check(new TabViewOptions{Mode="n/a"}.Normalize().Mode=="grid","old mode");
        Check((new TabViewOptions{Mode="free",ListColumnWidth=2}.Normalize()) is { IsFree:true,ListColumnWidth:140 },"normalize");
        Check(ListColumns.Measure(600,280,"left",1).Count==2&&ListColumns.Measure(300,280,"fill",1.5).Count==1,"existing list");
        Console.WriteLine("PASS free placement, clipping bounds, invalid state, 300 moves, legacy list");
    }
    static MainWindow Restart()
    {
        var fresh=App.MainWindow=new MainWindow();
        fresh.LoadSavedTabs(U.LoadItems().GetAwaiter().GetResult());
        return fresh;
    }
    static void PersistenceChecks()
    {
        Directory.CreateDirectory(U.DataDir);
        var tabs=Path.Combine(U.SettingsDir,"tabs.json");
        File.WriteAllText(tabs,"""{"tabs":[{"id":"one","name":"主","itemIndices":["0","1/"]},{"id":"two","name":"two","itemIndices":["2"],"locked":true,"view":{"mode":"list","listColumnWidth":360}},{"id":"deckz-winx","name":"Win+X","hidden":true,"itemIndices":["3"],"removed":[{"Index":4}]}],"selectedTabId":"one"}""");
        void Write(string file,string label,string preset=null)
        {
            File.WriteAllText(Path.Combine(U.DataDir,file),JsonSerializer.Serialize(new{displayText=label,executingPath="ms-settings:",allowUnavailableTarget=true,presetId=preset}));
        }
        File.WriteAllText(Path.Combine(U.DataDir,"0.json"),"""{"displayText":"alpha","executingPath":"missing-fixture.exe"}""");
        Directory.CreateDirectory(Path.Combine(U.DataDir,"1"));
        Write("1/props.json","group");
        string fileTarget=Path.Combine(U.SettingsDir,"test.lnk");
        File.WriteAllText(fileTarget,"fixture");
        File.WriteAllText(Path.Combine(U.DataDir,"1/0.json"),JsonSerializer.Serialize(new { displayText="member",executingPath=fileTarget,link=fileTarget }));
        File.WriteAllText(Path.Combine(U.DataDir,"2.json"),JsonSerializer.Serialize(new { displayText="beta",executingPath=U.SettingsDir,link=U.SettingsDir }));
        Write("3.json","tools","Settings");
        Write("4.json","removed","Terminal");
        var w=Restart();
        Check(w.Pages.Length==2 && w.StripPages.Length==3 && w.DirectoryVisible && !w.WinXVisible,"old file");
        var one=w.CurrentPage; var two=w.Pages[1];
        Check(one.Header.ToString()=="DefaultTabName"&&Locked(two)&&SavedView(two).ListColumnWidth==360,"migration + lock + list");
        Check(((GridViewTile)Members(one)[0]).DisplayText=="alpha"&&U.ErrorPaths.Contains("missing-fixture.exe"),"missing target retained");
        Check(Members(one).Count==2&&((GridViewTileGroup)Members(one)[1]).Items.Single().DisplayText=="member","group loaded");
        Check(w.removedWinX.Count==1&&((GridViewTile)Members(w.winXPage).Single()).ImageSource.UriSource.AbsoluteUri.EndsWith("Settings.png"),"WinX artwork + removed");
        var child=((GridViewTileGroup)Members(one)[1]).Items.Single();
        var folder=(GridViewTile)Members(two).Single();
        Check(child.DeferredIcon && child.ImageSource == null && child.ExecutingPath == fileTarget,"no extraction for grouped link");
        Check(folder.DeferredIcon && folder.ImageSource == null && folder.ExecutingPath == U.SettingsDir,"no extraction for inactive folder");
        string childId=child.ItemId,folderId=folder.ItemId;
        var original=File.ReadAllText(tabs);
        w.ClosePage(two); w.DeleteTab_Click(two);
        Check(original==File.ReadAllText(tabs)&&ContentDialog.Count==0,"locked");
        w.Editing=true; w.ClosePage(one); w.Editing=false;
        Check(w.Pages.Length==2,"editing");
        var ids=BoardIds(Members(one)); var board=boards.GetValue(one,_=>new());
        board.Arrange(ids,3); board.Move(ids[1],ids,3.125,2.75);
        tabViews.Add(one,new TabViewOptions{Mode="free"});
        SetPageLaunchBehavior(one,false);
        ProfileStore.Change(ProfileStore.Options with { PerTabSettingsEnabled=true,MultiRow=true });
        Check(w.CurrentView.IsFree&&EffectiveView(two).IsList,"per-tab modes");
        ProfileStore.Change(ProfileStore.Options with { PerTabSettingsEnabled=false,GlobalTabView=new(){Mode="list"} });
        Check(w.CurrentView.IsList&&SavedView(one).IsFree,"global switch preserves tab settings");
        ProfileStore.Change(ProfileStore.Options with { PerTabSettingsEnabled=true });
        w.ClosePage(one);
        Check(w.CurrentPage==two && w.Pages.Length==1 && w.pageOrder.Count==3,"close active");
        w=Restart(); one=w.pageOrder[0]; two=w.pageOrder[1];
        Check(w.Pages.Length==1&&w.CurrentPage==two&&!w.WinXVisible&&w.removedWinX.Count==1,"closed after restart");
        var again=((GridViewTileGroup)Members(one)[1]).Items.Single();
        Check(again.DeferredIcon && again.ItemId==childId && again.Link==fileTarget,"closed grouped link survives without loading art");
        Check(((GridViewTile)Members(two).Single()).ItemId==folderId,"inactive folder identity preserved");
        w.RestorePage(one);
        Check(w.CurrentPage==one&&w.ItemsGridView.Items.Count==2&&BoardIds(Members(one)).SequenceEqual(ids),"restored identity");
        Check(SaveBoard(one)[ids[1]]==new FreePoint(3.125,2.75)&&SavedView(one).IsFree&&PageLaunchBehavior(one)==false,"layout and launch preference");
        w.ToggleDirectory(false);
        lockedTabs.Remove(two);
        w.ClosePage(two); w.ClosePage(one);
        Check(w.StripPages.Length==0&&!w.ShowingItems&&w.pageOrder.Count==3,"all hidden");
        w=Restart();
        Check(w.StripPages.Length==0&&w.CurrentPage==null&&w.pageOrder.Count==3,"restart no phantom");
        w.ToggleDirectory(true);
        Check(w.StripPages.SequenceEqual(new[]{w.directory})&&w.DirectorySelected,"directory only");
        w=Restart();
        Check(w.DirectorySelected&&w.Pages.Length==0,"restart directory only");
        w.RestorePage(w.pageOrder[0]); w.RestorePage(w.pageOrder[1]);
        one=w.pageOrder[0]; two=w.pageOrder[1];
        w.SetWinXVisible(true); w.ClosePage(two); w.MoveWinXPages(one,w.winXPage);
        Check(w.pageOrder.SequenceEqual(new[]{w.winXPage,two,one}),"hidden slot stays put");
        w.RestorePage(two);
        var unchanged=File.ReadAllBytes(tabs);
        ContentDialog.Answer=ContentDialogResult.None; w.DeleteTab_Click(two);
        Check(ContentDialog.Count==1&&unchanged.SequenceEqual(File.ReadAllBytes(tabs))&&w.CurrentPage==two,"cancelled deletion");
        ContentDialog.Answer=ContentDialogResult.Primary; w.DeleteTab_Click(two);
        Check(ContentDialog.Count==2&&!w.pageOrder.Contains(two)&&w.CurrentPage==one,"confirmed deletion");
        w.DeleteTab_Click(one); w.DeleteTab_Click(w.winXPage);
        Check(ContentDialog.Count==2&&w.pageOrder.Count==2&&w.notices==1,"last regular tab + special");
        w=Restart();
        Check(w.pageOrder.Count==2&&U.LoadItems().Result.Count==4&&w.removedWinX.Count==1,"stored deletion + no orphan files");
        Check(U.LoadItems().Result.OfType<GridViewTile>().All(t=>t.DisplayText!="beta"),"discarded contents");
        w.ToggleDirectory(false); w.ClosePage(w.winXPage); w.ClosePage(w.CurrentPage);
        w.MainTabView_AddTabButtonClick(null,null);
        Check(w.Pages.Length==1&&w.pageOrder.Count==3&&w.ShowingItems,"add after all hidden");
        w=Restart();
        var selected=w.CurrentPage;
        w.RequestShow(LaunchRequest.Show);
        Check(w.shown==0,"cold queue");
        w.RequestShow(w.launchQueue.Loaded().Value);
        Check(w.shown==1&&w.CurrentPage==selected,"cold --show");
        w.RequestShow(LaunchRequest.WinX);
        Check(w.WinXVisible&&w.CurrentPage==w.winXPage&&Members(w.winXPage).Count==1,"warm WinX unhide, no reset");
        w.RequestShow(LaunchRequest.Show); w.RequestShow(LaunchRequest.Show);
        Check(w.shown==4&&w.CurrentPage==selected,"ordinary show returns to the first visible regular page");
        var fresh=App.MainWindow=new MainWindow(); fresh.InitializeTabs();
        fresh.RequestShow(LaunchRequest.WinX); fresh.RequestShow(LaunchRequest.Show);
        fresh.RequestShow(fresh.launchQueue.Loaded().Value);
        Check(fresh.WinXVisible && fresh.CurrentPage==fresh.winXPage && Members(fresh.winXPage).Count==23,"cold WinX ensure presets");
        Check(Members(fresh.winXPage).Cast<GridViewTile>().Select(x=>x.ImageSource.UriSource).Distinct().Count()==23,"distinct artwork");
        var custom=Path.Combine(U.SettingsDir,"only-in-fixture.png");
        File.WriteAllBytes(custom,new byte[]{0});
        ((GridViewTile)fresh.ItemsGridView.Items[0]).CustomImagePath=custom;
        fresh.SaveAllTabs(true);
        fresh=Restart();
        Check(((GridViewTile)fresh.ItemsGridView.Items[0]).CustomImagePath==custom,"custom preset image takes priority");
        var disk=File.ReadAllBytes(tabs);
        try { ProfileStore.Commit(()=>throw new IOException("injected")); } catch(IOException){}
        Check(disk.SequenceEqual(File.ReadAllBytes(tabs)),"stage failure");
        var dirty=fresh.pageOrder[0]; var current=fresh.CurrentPage;
        using (File.Open(tabs,FileMode.Open,FileAccess.Read,FileShare.None)) fresh.ClosePage(dirty);
        Check(fresh.CurrentPage==current&&fresh.Pages.Contains(dirty)&&fresh.notices==1&&File.ReadAllBytes(tabs).SequenceEqual(disk),"close rollback");
        Console.WriteLine("PASS production page handlers, JSON and profile commit/restart, command routing, injected save failure");
    }

    public static int Main(string[] args)
    {
        if(args.Length==2)
        {
            using var child=new ActivationChannel(args[0]);
            if(child.Primary) { Console.WriteLine("unexpected primary"); return 2; }
            if(child.ForwardAsync(Activation.Parse(new[]{"fixture",args[1]}),false).GetAwaiter().GetResult()) return 0;
            Console.WriteLine(child.LastFailure); return 1;
        }
        if(!ProfileLocation.Current.IsTest || !ProfileLocation.Current.Root.StartsWith(AppContext.BaseDirectory) ||
            Directory.Exists(ProfileLocation.Current.Root)) throw new Exception("run in fresh test directory");
        ActivationChecks();
        LayoutChecks();
        CaptionAndGalleryChecks();
        PathAndBoardChecks();
        PersistenceChecks();
        BetaTwoChecks();
        PowerChecks();
        ShortcutChecks();
        SearchChecks();
        PipeChecks();
        SettingsFilesChecks();
        Console.WriteLine("TOTAL PASS "+count);
        return 0;
    }
}
