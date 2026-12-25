"""Compile unedited methods from the production partial classes against plain objects.
No WinUI, app entry point, keyboard, tray or desktop APIs in the test host."""
from pathlib import Path
import sys
src=Path(__file__).resolve().parents[1]/'DeckZ'
def part(name,start,end):
    text=(src/(name+'.cs')).read_text(encoding='utf-8-sig')
    a=text.index(start)
    return text[a:text.index(end,a+len(start))]
def main(name,a,b):return part('MainWindow.'+name,a,b)
def store(a,b):return part('Classes/UserSettingsClass',a,b)
result='''using System.IO.Compression;
using DeckZ.Classes;
using DeckZ.Controls.GridViewItems;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Runtime.CompilerServices;
using Windows.UI;
using Tab=Microsoft.UI.Xaml.Controls.TabViewItem;
namespace DeckZ.Classes {
''' + store('public class UserSettingsJson','    public static class UserSettingsClass') + '''
public static partial class UserSettingsClass {
''' + store('private static void SerialiseGridViewTileToJson','        public static void SaveItems(ItemCollection') + \
store('public static void SaveItems(List<UserControl>','     public static void SaveTabs(') + \
store('public static void ExportSettings','     public static void WriteSettingsFile') + \
store('public static void SaveTabsWithItemList','        public static List<GridViewTile> FindAllLinkedFolder') + \
store('public async static Task<List<UserControl>> LoadItems()', '\n    }\n}') + '''
}}
namespace DeckZ {
public sealed partial class MainWindow {
''' + main('Directory','private PageBook<Tab>', '    private void SyncDirectory()') + \
main('Tabs','private void InitializeTabs()', '        private void AttachTabContextMenu') + \
main('Tabs','private async void DeleteTab_Click', '        private void MainTabView_SelectionChanged') + \
main('Tabs','private void SelectTab', '    private void LoadCurrentTabItems()') + \
main('Tabs','public void SaveAllTabs','\n    }\n}') + \
main('WinX','internal const string WinXPageId', '    internal IReadOnlyList<UserControl> WinXRemoved') + \
main('WinX','internal List<RemovedItemData> GetRemovedItemData', '    private void WireTabReordering') + \
main('Editor','internal Tab CurrentPage','    readonly DispatcherTimer') + \
main('TabLock','static readonly ConditionalWeakTable', '    void ApplyTabLock') + \
main('LaunchBehavior','private sealed class PageBehavior','    internal static bool ResolveLaunchBehavior') + \
main('Free','private static readonly ConditionalWeakTable','    private bool showingBoard') + \
main('Free','private static string[] BoardIds','    private void EnableBoard()') + \
main('ListView','private static readonly ConditionalWeakTable','    private ItemsWrapGrid') + \
main('ListView','internal static TabViewOptions SavedView','    private double ListRowPitch') + \
main('Hotkeys','private readonly LaunchQueue','        internal void ShowLauncher()') + '''
}}
'''
Path(sys.argv[1]).write_text(result,encoding='utf8')
