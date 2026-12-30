using System.Text.Json;
using System.Runtime.CompilerServices;
using DeckZ.Classes;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.UI;

namespace Windows.UI
{
    public record struct Color(byte A, byte R, byte G, byte B)
    {
        public static Color FromArgb(byte a,byte r,byte g,byte b) => new(a,r,g,b);
    }
}
namespace Microsoft.UI.Xaml.Media.Imaging
{
    public enum DecodePixelType { Physical, Logical }
    public class BitmapImage(Uri uri=null) { public Uri UriSource=uri; public DecodePixelType DecodePixelType; public int DecodePixelWidth; }
}
namespace Microsoft.UI.Xaml.Controls
{
    public class UserControl {}
    public class TabViewItem { public object Header,Tag,IconSource; public bool IsClosable; }
    public class SymbolIconSource { public object Symbol; }
    public class TabView { public List<object> TabItems=new(); public object SelectedItem; }
    public enum ContentDialogButton { Close, Primary }
    public enum ContentDialogResult { None, Primary }
    public class ContentDialog
    {
        public static ContentDialogResult Answer;
        public static int Count;
        public object Title,Content,PrimaryButtonText,CloseButtonText,XamlRoot;
        public ContentDialogButton DefaultButton;
        public Task<ContentDialogResult> ShowAsync()
        {
            if(DefaultButton!=ContentDialogButton.Close) throw new Exception("unsafe default");
            Count++;
            return Task.FromResult(Answer);
        }
    }
}

namespace DeckZ.Controls.GridViewItems
{
    public class GridViewTile : UserControl
    {
        public string ItemId=Guid.NewGuid().ToString("N"),PresetId,SystemAction,ExecutingPath="",ExecutingArguments="",Description="",DisplayText="",Link="",CustomImagePath="";
        public bool AllowUnavailableTarget,IsLinkedFolder;
        public bool? HideAfterLaunch;
        public double Size;
        public BitmapImage ImageSource;
        internal bool DeferredIcon;
        public void AssociateGroup(GridViewTileGroup group){}
    }
    public class GridViewTileGroup : UserControl
    {
        public double Size;
        public string DisplayText;
        public List<GridViewTile> Items=new();
    }
}
namespace DeckZ.Classes
{
    public static class LocalizationManager
    {
        public static string GetString(string key,params object[] args)=>key;
        public static string GetCurrentLanguage()=>"zh-CN";
    }
    public static class IconHelpers
    {
        public static BitmapImage GetWebsiteIcon(string path)=>new();
        public static Task<BitmapImage> GetFileIcon(string path)=>Task.FromResult(new BitmapImage());
        public static Task<BitmapImage> GetFolderIcon(string path)=>Task.FromResult(new BitmapImage());
    }
    public static partial class UserSettingsClass
    {
        public static string SettingsDir=ProfileLocation.Current.Settings;
        public static string DataDir=Path.Combine(SettingsDir,"Files");
        public static bool RestartPending;
        public static List<string> ErrorPaths=new();
        public static double GridScale=1;
        public static bool IsPathDirectory(string path)=>Directory.Exists(path);
        private static Task UpdateItemsFromLinkedFolders(List<UserControl> items)=>Task.CompletedTask;
        public static void WriteSettingsFile()=>throw new NotSupportedException();
    }
}
namespace DeckZ
{
    public static class App { public static MainWindow MainWindow; }
    public sealed partial class MainWindow
    {
        private class Fake { internal List<UserControl> Items=new(); internal object XamlRoot; internal Visibility Visibility; internal void QueuePageRefresh(){} }
        private readonly TabView MainTabView=new();
        private enum Visibility { Collapsed, Visible }
        private readonly Fake ItemsGridView=new(),Container=new(),LoadingDialog=new(),preferences=null;
        private TabViewItem _previousTab;
        private readonly Dictionary<TabViewItem,Color> _tabColors=new();
        private object undoMove;
        private bool Editing,quitting;
        private int shown,notices;
        private void ApplyTabLock(){}
        private void ShowLauncher()=>shown++;
        private void Notice(string title,string body)=>notices++;
        private void LoadCurrentTabItems()
        {
            ItemsGridView.Items.Clear();
            if(CurrentPage!=null) ItemsGridView.Items.AddRange(Members(CurrentPage));
        }
        private void PaintTabs(){}
        private void UpdateTabColorSeparator(TabViewItem page,Color color){}
        private void AttachTabContextMenu(TabViewItem page){}
        private void SyncDirectory(){}
        private void RefreshShortcuts(){ shortcutRefreshes++; }
        private int shortcutRefreshes;
        private void Guard(){}
    }
}
