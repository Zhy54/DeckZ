using System;
using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage.Pickers;
using Tab = Microsoft.UI.Xaml.Controls.TabViewItem;

namespace DeckZ;

public sealed partial class MainWindow
{
    private void AddPageCommands(MenuFlyout menu, Tab page)
    {
        if (page == directory || IsWinXPage(page))
        {
            var show = new ToggleMenuFlyoutItem { Text = PageText("ShowBadge") };
            void Refresh()
            {
                show.IsChecked = BadgeFor(page)?.Hidden != true;
                show.IsEnabled = CanManagePages;
            }
            menu.Opening += (_, _) => Refresh();
            show.Click += (_, _) => ChangeBadge(page, new TabBadge { Hidden = !show.IsChecked });
            menu.Items.Add(show);
            Refresh();
            return;
        }

        var home = new ToggleMenuFlyoutItem { Text = PageText("SetHome") };
        home.Click += (_, _) => ChooseHome(home.IsChecked ? page : null);
        menu.Items.Add(home);
        var artwork = new MenuFlyoutItem { Text = PageText("Badge") + "…", Icon = new SymbolIcon(Symbol.Pictures) };
        artwork.Click += (_, _) => OpenBadgeGallery(page);
        menu.Items.Add(artwork);
        void RefreshOptions()
        {
            home.IsChecked = book.Home == page;
            home.IsEnabled = artwork.IsEnabled = CanManagePages;
        }
        RefreshOptions();
        menu.Opening += (_, _) => RefreshOptions();
    }

    private async void PickBadge(Tab page)
    {
        if (!CanManagePages) return;
        try
        {
            var picker = new FileOpenPicker();
            WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
            foreach (string ext in new[] { ".png", ".jpg", ".jpeg", ".bmp", ".ico", ".gif" })
                picker.FileTypeFilter.Add(ext);
            var file = await picker.PickSingleFileAsync();
            if (file == null || !CanManagePages || !pageOrder.Contains(page)) return;
            using (var stream = await file.OpenReadAsync())
            {
                await Windows.Graphics.Imaging.BitmapDecoder.CreateAsync(stream);
            }
            if (!CanManagePages || !pageOrder.Contains(page)) return;
            string name = System.IO.Path.GetFileName(ProfileStore.KeepIcon(file.Path));
            ChangeBadge(page, new TabBadge { Art = name });
        }
        catch (Exception error) { Notice(PageText("Badge"), error.Message); }
    }

    private FrameworkElement BadgeVisual(Tab page, Brush ink)
    {
        if (!HasBadge(page)) return null;
        if (IsWinXPage(page))
            return new Image { Source = WinXCommands.Artwork("WinX"), Width = 16, Height = 16 };
        var badge = BadgeFor(page);
        string art = badge?.Art;
        string glyph = page == directory ? "\uE8FD" : TabBadge.Glyph(art);
        if (glyph != null)
            return BadgeMark(glyph, TabBadge.IsEmoji(art), 16, BadgeInk(badge?.Tint ?? 0, ink));
        var path = TabBadge.FilePath(ProfileLocation.Current.Settings, art);
        if (path == null) return null;
        var image = new BitmapImage { DecodePixelWidth = 48, UriSource = new Uri(path) };
        return new Image { Source = image, Width = 16, Height = 16, Stretch = Stretch.Uniform };
    }
}
