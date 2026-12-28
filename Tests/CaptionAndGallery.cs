using System.Text.Json;
using DeckZ.Classes;

namespace DeckZ;
public sealed partial class MainWindow
{
    private static void CaptionAndGalleryChecks()
    {
        var comparator = new AlphanumComparatorFast();
        Check(comparator.Compare(@"fixture-d49077eea67a4348810047505b978e2c\2.json",
            @"fixture-d49077eea67a4348810047505b978e2c\10.json") < 0,"long numeric directory component");
        Check(comparator.Compare("90000000001.json","89999999999.json") > 0,"long numeric filename");
        var legacy = JsonSerializer.Deserialize<TabViewOptions>("""{"mode":"grid","listFontSize":16}""").Normalize();
        Check(legacy.Icons == null && legacy.ListFontSize == 16, "read older profile without overwriting grid");
        var icons = new IconGridOptions { Size = 18, Font = "Example", Lines = 2, GapX = 15, GapY = 26, Width = 110, Alignment = "FixedColumns" };
        var previous = legacy with { Icons = icons };
        var list = previous with { Mode = "list", ListFontSize = 29 };
        var grid = JsonSerializer.Deserialize<TabViewOptions>(JsonSerializer.Serialize(list)).Normalize() with { Mode = "grid" };
        Check(grid.Icons == icons && grid.ListFontSize == 29 && grid.Icons.Size == 18 && grid.Icons.Pitch(1)==125,
            "round trip independent list size, gap and icon options");
        Check((new IconGridOptions { Size=120, GapX=-5, GapY=999, Width=0, Lines=5, Alignment="?" }).Normalize()
            is { Size:24, GapX:0, GapY:96, Width:80, Lines:2, Alignment:"Left" }, "grid constraints");
        Check((new IconGridOptions { Size=double.NaN, GapY=double.PositiveInfinity }).Normalize() is { Size:12, GapY:4 },
            "non-finite grid fallback");
        foreach (string separator in new[] { "\r", "\n", "\r\n" })
        {
            string title = "One"+separator+"Commander";
            Check(ItemCaption.Inline(title)=="One Commander" && ItemCaption.Display(title,true)=="One\nCommander",
                "WinUI / pasted / LF newlines");
            Check(ItemCaption.Display(title,false)=="One Commander" && ItemCaption.Matches(title,"OneCommander")
                && ItemCaption.Matches(title,"one commander"),"flat display and search across lines");
            Check(JsonSerializer.Deserialize<string>(JsonSerializer.Serialize(title))==title,"break survives serialization");
        }
        Check(ItemCaption.Display("工具\n第 2 行\n附注",true)=="工具\n第 2 行 附注","extra pasted lines");
        Check(ItemCaption.Display("Visual Studio Code",true)=="Visual Studio Code","spaces survive for natural wrapping");
        Check(TabBadge.Symbols.Length>=72 && TabBadge.Catalog.Length>=98,"gallery inventory");
        Check(TabBadge.Symbols.Select(v=>v.Glyph).Distinct().Count()==TabBadge.Symbols.Length,"unique icons");
        Check(TabBadge.Catalog.Select(v=>v.Emoji).Distinct().Count()==TabBadge.Catalog.Length,"unique emoji");
        foreach (var choice in TabBadge.Catalog)
        {
            string id = "Emoji."+choice.Id;
            Check(TabBadge.Glyph(id)==choice.Emoji && new TabBadge{ Art=id, Tint=4 }.Normalize(false)?.Tint == 0, "emoji " + choice.Id);
            Check(new[]{"zh-CN","en-US","ja-JP","ko-KR"}.All(l=>TabBadge.Find(choice.Title(l),true).Contains(choice)),
                "search labels " + choice.Id);
        }
        Check(TabBadge.Find("code Codex",false).Any(c=>c.Id=="Code")&&TabBadge.Find("工具",false).Any(c=>c.Id=="Tools")
            && TabBadge.Find("生物",true).Any(c=>c.Id=="DNA") && TabBadge.Find("NoSuchSymbol",false).Length==0,"search");
        Check(new TabBadge{Art="Emoji.unknown"}.Normalize(false)==null && new TabBadge{Art="Emoji.../path"}.Normalize(false)==null,
            "unknown emoji rejected");
        Check(new TabBadge{Art="Home",Tint=77}.Normalize(false)?.Tint==0 && new TabBadge{Art="Code",Tint=6}.Normalize(true)==null,
            "invalid tint and special pages");
        Console.WriteLine("PASS caption breaks and search, independent layout, gallery, tint, long profile paths");
    }
}
