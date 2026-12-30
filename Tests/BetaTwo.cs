using DeckZ.Classes;
using Microsoft.UI.Xaml.Controls;
using System.IO.Compression;
using U=DeckZ.Classes.UserSettingsClass;

namespace DeckZ;
public sealed partial class MainWindow
{
    static void BetaTwoChecks()
    {
        var root=ProfileLocation.Current.Root;
        var tabs=Path.Combine(U.SettingsDir,"tabs.json");
        int Status()=>WinXAvailability.Check(root);
        var home=Activation.Parse(new[]{"fixture","--show-home"});
        var right=Activation.Parse(new[]{"fixture","--show-winx-if-enabled"});
        Check(home==LaunchRequest.Home&&right==LaunchRequest.WinXIfEnabled,"v2 parse");
        Check(Activation.Parse(new[]{"fixture","--show-home","--show"})==LaunchRequest.Default,"v2 exact only");
        Check(ProfileLocation.Current.Signal.Contains(".Beta1024.6."),"Shelf v1 compatible namespace");
        var w=App.MainWindow=new MainWindow();
        w.InitializeTabs();
        var first=w.CurrentPage;
        w.MainTabView_AddTabButtonClick(null,null);
        var second=w.CurrentPage;
        Check(!w.WinXVisible && Status()==3 && w.HomeId==null,"no special page");
        w.RequestShow(right);
        w.RequestShow(w.launchQueue.Loaded().Value);
        Check(w.shown==0 && w.CurrentPage==second && w.winXPage==null,"cold disabled no-op");
        w.SetWinXVisible(true);
        w.MoveWinXPages(w.winXPage,first);
        Check((LocalOptions.Current with { WinXShortcut=false }).Store()&&Status()==0,"enabled without shortcut");
        Check(w.HomeChoices.SequenceEqual(new[]{first,second}),"exclude special pages from choices");
        Check(w.HasBadge(w.winXPage)&&w.HasBadge(w.directory)&&!w.HasBadge(second),"default badges");
        w.RequestShow(right);
        Check(w.shown==1&&w.CurrentPage==w.winXPage,"warm right conditional");
        w.RequestShow(home);
        Check(w.shown==2&&w.CurrentPage==first,"automatic home skips leading WinX");
        w.ChooseHome(w.winXPage); w.ChooseHome(w.directory);
        Check(w.HomeId==null,"special pages cannot be home");
        string preferred=PageId(second);
        w.ChooseHome(second);
        second.Header="改名后的主页";
        w.MoveWinXPages(second,first);
        w.RequestShow(right); w.RequestShow(home);
        Check(w.shown==4 && w.CurrentPage==second && w.HomeId==preferred,"right then chosen home");
        w.MoveWinXPages(first,second);
        w.ChangeBadge(w.directory,new(){Hidden=true});
        Check(!w.HasBadge(w.directory)&&w.HasBadge(w.winXPage),"directory badge independent");
        w.ChangeBadge(w.winXPage,new(){Hidden=true});
        w.ChangeBadge(w.directory,new(){Hidden=false});
        Check(w.HasBadge(w.directory)&&!w.HasBadge(w.winXPage)&&w.WinXVisible&&Status()==0,"hidden art never hides page");
        w.ChangeBadge(w.directory,new(){Hidden=true});
        var color=Windows.UI.Color.FromArgb(255,1,52,87);
        w._tabColors[second]=color;
        foreach(var pair in TabBadge.Symbols)
            Check(!string.IsNullOrEmpty(TabBadge.Glyph(pair.Id))&&new TabBadge{Art=pair.Id}.Normalize(false)!=null,"valid symbol "+pair.Id);
        w.ChangeBadge(first,new(){Art="Star", Tint=6});
        w.ChangeBadge(second,new(){Art="Emoji.Book", Tint=4});
        w=Restart(); first=w.HomeChoices[0]; second=w.HomeChoices[1];
        Check(w.BadgeFor(first) is { Art:"Star",Tint:6 } && w.BadgeFor(second) is { Art:"Emoji.Book",Tint:0 } &&
            w.HasBadge(first) && w.HasBadge(second),"tint and emoji restart");
        w._tabColors[second]=color;
        var input=Path.Combine(AppContext.BaseDirectory,"picture.png");
        File.WriteAllBytes(input,Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII="));
        string image=Path.GetFileName(ProfileStore.KeepIcon(input));
        w.ChangeBadge(second,new(){Art=image});
        Check(TabBadge.IsLocalArt(image)&&w.HasBadge(second)&&w.HasBadge(first),"file + built-in");
        Check(!File.ReadAllText(tabs).Contains("picture.png"),"no source path in page metadata");
        Check(TabBadge.FilePath(U.SettingsDir,input)==null && TabBadge.FilePath(U.SettingsDir,"../"+image)==null &&
            TabBadge.FilePath(U.SettingsDir,new string('a',64)+".png")==null && !TabBadge.IsLocalArt(new string('0',64)+".exe"),"invalid, external or missing image");
        Check(TabBadge.Space(false,false)==0&&TabBadge.Space(true,false)==15&&TabBadge.Space(false,true)==21&&
            TabBadge.Space(true,true)==36,"badge space released independently");
        var export=Path.Combine(AppContext.BaseDirectory,"fixture.slauncherbackup");
        File.WriteAllText(Path.Combine(U.SettingsDir,"userSettings.json"),"{}");
        U.ExportSettings(export);
        using(var zip=ZipFile.OpenRead(export))
            Check(zip.GetEntry("Icons/"+image)?.Length==new FileInfo(input).Length && zip.GetEntry("tabs.json")!=null,"backup includes artwork and metadata");
        File.Copy(tabs,Path.Combine(AppContext.BaseDirectory,"enabled.json"));
        w=Restart(); first=w.HomeChoices[0]; second=w.HomeChoices[1];
        Check(w.HomeId==preferred&&second.Header.ToString()=="改名后的主页"&&w.book.Home==second,"home after restart and rename");
        Check(!w.HasBadge(w.winXPage)&&!w.HasBadge(w.directory)&&w.DirectoryVisible,"special badge persistence");
        Check(w.HasBadge(second)&&w._tabColors[second]==color&&w.BadgeFor(second).Art==image&&w.BadgeFor(first).Art=="Star","color and graphic persistence");
        w.RequestShow(home); w.RequestShow(right); w.RequestShow(LaunchRequest.Show);
        Check(w.shown==0,"v2 waits for startup");
        w.RequestShow(w.launchQueue.Loaded().Value);
        Check(w.shown==1&&w.CurrentPage==w.winXPage,"cold right wins, plain show preserves destination");
        w.ChangeBadge(second,new(){Art=image,Hidden=true});
        w=Restart(); first=w.HomeChoices[0]; second=w.HomeChoices[1];
        Check(!w.HasBadge(second)&&w.BadgeFor(second).Art==image&&w._tabColors[second]==color,"hide keeps artwork + color");
        w.RequestShow(right); w.RequestShow(home);
        w.RequestShow(w.launchQueue.Loaded().Value);
        Check(w.shown==1&&w.CurrentPage==second,"cold home wins");
        w.ChangeBadge(second,w.BadgeFor(second) with { Hidden=false });
        Check(w.HasBadge(second),"restore without picking again");
        var original=File.ReadAllBytes(tabs);
        using(File.Open(tabs,FileMode.Open,FileAccess.Read,FileShare.None))
        {
            w.ChooseHome(first);
            w.ChangeBadge(second,null);
            Check(Status()==1,"unreadable must fail safely");
        }
        Check(w.notices==2&&w.HomeId==preferred&&w.HasBadge(second)&&File.ReadAllBytes(tabs).SequenceEqual(original),"rollback failed badge and home changes");
        w.ChangeBadge(second,null);
        Check(!w.HasBadge(second)&&w._tabColors[second]==color,"clear independent of color");
        w.ClosePage(second);
        w.RequestShow(right); w.RequestShow(home);
        Check(w.CurrentPage==first&&w.HomeId==preferred&&w.IsPageHidden(second),"hidden home fallback");
        w=Restart(); first=w.HomeChoices[0]; second=w.HomeChoices[1];
        w.RequestShow(home); w.RequestShow(w.launchQueue.Loaded().Value);
        Check(w.CurrentPage==first&&w.IsPageHidden(second)&&w.HomeId==preferred,"hidden assignment after restart");
        w.ClosePage(first); w.RequestShow(home);
        Check(w.DirectorySelected&&!w.ShowingItems&&w.WinXVisible,"no ordinary pages, visible directory");
        w.ToggleDirectory(false); w.RequestShow(home);
        Check(w.book.Recovery&&!w.ShowingItems&&!w.DirectoryVisible&&w.StripPages.Length==1,"only WinX, recovery view");
        w.RequestShow(right);
        Check(w.CurrentPage==w.winXPage&&w.ShowingItems&&!w.book.Recovery,"right after recovery");
        w.ClosePage(w.winXPage);
        File.Copy(tabs,Path.Combine(AppContext.BaseDirectory,"disabled.json"));
        int calls=w.shown;
        w.RequestShow(right);
        Check(Status()==3&&w.shown==calls&&!w.WinXVisible,"closed between preflight and delivery");
        w.RequestShow(home);
        Check(w.StripPages.Length==0&&w.shown==calls+1&&w.book.Recovery&&!w.ShowingItems,"all hidden, home opens recovery");
        w=Restart();
        w.RequestShow(home); w.RequestShow(w.launchQueue.Loaded().Value);
        Check(w.StripPages.Length==0&&w.book.Recovery&&w.HomeId==preferred,"cold all hidden");
        first=w.HomeChoices[0]; second=w.HomeChoices[1];
        w.RestorePage(second); w.RestorePage(first); w.RequestShow(home);
        Check(w.CurrentPage==second&&w.ShowingItems&&!w.book.Recovery,"restore preferred");
        Check((LocalOptions.Current with { WinXShortcut=true }).Store()&&Status()==3,"shortcut cannot enable page");
        w.RequestShow(LaunchRequest.WinX);
        Check(w.WinXVisible&&Status()==0&&w.CurrentPage==w.winXPage,"v1 compatibility");
        U.RestartPending=true;
        calls=w.shown;
        w.RequestShow(right);
        Check(w.shown==calls,"conditional refuses while restart pending");
        U.RestartPending=false;
        w.ChooseHome(null);
        Check(w.HomeId==null,"reset to automatic");
        w.ChooseHome(second);
        ContentDialog.Answer=ContentDialogResult.Primary;
        w.DeleteTab_Click(second);
        Check(w.HomeId==null&&w.HomeChoices.Length==1,"delete clears home");
        w=Restart();
        Check(w.HomeId==null&&w.HomeChoices.Length==1&&w.book.HomeTarget(w.winXPage)==w.HomeChoices.Single(),"deleted home after restart");
        U.ImportSettings(export);
        Check(U.RestartPending,"import requests restart");
        U.RestartPending=false;
        w=Restart();
        Check(w.HomeId==preferred&&w.HomeChoices.Length==2&&w.book.Home==w.HomeChoices[1],"import restores home");
        Check(w.HasBadge(w.book.Home)&&w.BadgeFor(w.book.Home).Art==image&&w._tabColors[w.book.Home]==color,"import restores chosen picture and color");
        Check(!w.HasBadge(w.winXPage)&&!w.HasBadge(w.directory)&&w.WinXVisible&&Status()==0,"import distinguishes badge hidden and page disabled");
        File.WriteAllText(tabs,"""{"tabs":[{"name":"旧一"},{"name":"旧二","id":""},{"name":"Win+X","id":"deckz-winx","hidden":true}],"homeTabId":"deckz-winx"}""");
        w=Restart();
        Check(w.HomeId==null&&w.HomeChoices.Length==2&&w.book.HomeTarget(w.winXPage)==w.HomeChoices[0],"legacy missing ids and invalid special home");
        Check(w.HomeChoices.Select(PageId).Distinct().Count()==2&&w.HasBadge(w.directory)&&Status()==3,"legacy defaults and repaired ids");
        Console.WriteLine("PASS home and badge persistence, conditional activation, export/import, rollback, recovery, v1/v2 transitions");
    }
}
