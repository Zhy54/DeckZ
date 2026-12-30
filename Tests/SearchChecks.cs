using DeckZ.Classes;

namespace DeckZ;

public sealed partial class MainWindow
{
    static void SearchChecks()
    {
        static int Hit(string q, string name = "Vivaldi") => new LauncherSearch(q).Score(name,
            "Web Browser", "https://example.test", @"C:\Programs\Browser.exe", "--private", "Work", "浏览器");
        Check(Hit(" VIVALDI ") == 0 && Hit("vIv") == 1, "case insensitive name");
        Check(Hit("VIVALDI", "Vi\r\nvaldi") == 2 && Hit("vi val di") == 2, "space and caption breaks");
        Check(Hit("browser.exe") == 3 && Hit("example.test") == 3 && Hit("private") == 3 && Hit("web") == 3, "metadata");
        Check(Hit("WORK") == 5 && Hit("浏览器") == 5 && Hit("浏览器 viv") == 4, "source and multiword");
        Check(Hit("nope") < 0 && Hit("  ") < 0 && Hit(null) < 0, "empty");
        Check(Hit("/^VIV.*DI$/") == 0 && Hit("^viv.*di$") == 0 && Hit("V[Ii]valdi") == 0, "regex");
        Check(Hit("/(?<=vi)val/") == 0 && Hit("brave|viva") == 0 && Hit("/^al/") < 0, "expression operators");
        Check(Hit("[vw]iv") == 0 && Hit("[TEST]", "[TEST]") == 0, "leading character class and literal bracketed title");
        Check(Hit("C++", "C++") == 0 && Hit(".exe", "aexe") == 3 && Hit("[", "[TEST]") == 1, "literal symbols");
        Check(new LauncherSearch("/[/").Invalid && !new LauncherSearch("[").Invalid, "invalid pattern");
        Check(new LauncherSearch("/"+new string('x',1500)+"/").Invalid, "bounded pattern");
        Check(!new LauncherSearch(@"C:\docs\setup.exe").IsPattern && !new LauncherSearch("https://e.org/a.*").IsPattern, "direct targets");
        Check(LauncherSearch.IsUrl("WWW.EXAMPLE.COM") && LauncherSearch.IsPath(@"\\server\share"), "URL and UNC");
        var slow = new LauncherSearch("/^(a+)+$/");
        Check(slow.Score(new string('a',5000)+"!",null,null,null,null,null,null)<0 && slow.TimedOut, "regex timeout");
        foreach (int size in new[] {650, 752, 855, 1000, 1200, 1920})
        foreach (bool full in new[] {true,false})
        foreach (int count in Enumerable.Range(0,5))
        {
            double area = size - (full ? 24 : 184);
            var layout = HeaderLayout.Measure(area, count, count > 0, full, 37);
            var used = (full ? 0 : layout.TitleLimit) + 37 * ((full ? 2 : 1) + (layout.Compact ? 1 : count))
                + (layout.AccountName ? 150 : 0);
            Check(area - used >= 152, "search width budget");
            Check(!layout.Compact && (!layout.AccountName || count > 0), "toolbar actions fit");
        }
        Check(HeaderLayout.Measure(335,4,true,false,37).Compact, "very small restore");
        Console.WriteLine("PASS DeckZ search, bounded regex and responsive header");
    }
}
