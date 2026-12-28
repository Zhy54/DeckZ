using System;
using System.Collections.Generic;
using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Tab = Microsoft.UI.Xaml.Controls.TabViewItem;

namespace DeckZ;

public sealed partial class MainWindow
{
    // Index zero follows the label. Preserve the user's hue on light and dark tabs.
    private static readonly (string Light, string Dark)[] badgeTints =
    {
        ("242424", "F1F1F1"), ("D13438", "FF8589"), ("C45008", "FFA167"),
        ("947000", "F6CF54"), ("078345", "4CD888"), ("006CCA", "69B7FF"),
        ("7643CF", "C2A1FF"), ("B52E77", "FF91C7")
    };

    private Brush BadgeInk(int tint, Brush fallback)
    {
        if (tint < 1 || tint > badgeTints.Length) return fallback;
        var pair = badgeTints[tint - 1];
        bool dark = fallback is SolidColorBrush b
            ? b.Color.R * 299 + b.Color.G * 587 + b.Color.B * 114 > 150000
            : Container.ActualTheme == ElementTheme.Dark;
        return Palette.Brush(dark ? pair.Dark : pair.Light);
    }

    private static FrameworkElement BadgeMark(string glyph, bool emoji, int size, Brush ink)
    {
        if (emoji)
            return new TextBlock
            {
                FontFamily = new FontFamily("Segoe UI Emoji"), Text = glyph, FontSize = size * .90,
                IsTextScaleFactorEnabled = false, TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                Width = size, IsColorFontEnabled = true
            };
        var mark = new FontIcon
        {
            Glyph = glyph, FontSize = size - 1, Width = size, IsTextScaleFactorEnabled = false
        };
        if (ink != null) mark.Foreground = ink;
        return mark;
    }

    private async void OpenBadgeGallery(Tab page)
    {
        if (!CanManagePages || !pageOrder.Contains(page)) return;
        try
        {
            var dialog = CreateBadgeGallery(page, out var selection);
            var result = await dialog.ShowAsync();
            if (!CanManagePages || !pageOrder.Contains(page)) return;
            if (result == ContentDialogResult.Primary) ChangeBadge(page, selection());
            else if (result == ContentDialogResult.Secondary) PickBadge(page);
        }
        catch (Exception error) { Notice(PageText("Badge"), error.Message); }
    }

    // Build only while the picker is open. A cancelled dialog never writes tab state.
    private ContentDialog CreateBadgeGallery(Tab page, out Func<TabBadge> selection)
    {
        var old = BadgeFor(page);
        string art = old?.Art;
        int tint = old?.Tint ?? 0;
        bool emoji = TabBadge.IsEmoji(art);
        var lang = LocalizationManager.GetCurrentLanguage();
        var dialog = new ContentDialog
        {
            XamlRoot = Container.XamlRoot, RequestedTheme = Container.ActualTheme,
            Title = PageText("Badge") + " · " + page.Header,
            PrimaryButtonText = ViewText("Apply"), SecondaryButtonText = PageText("ChooseBadge"),
            CloseButtonText = ViewText("Cancel"), IsPrimaryButtonEnabled = old != null
        };
        double width = Math.Clamp(Container.ActualWidth - 104, 248, 384);
        var root = new StackPanel { Spacing = 12, Width = width };
        dialog.Content = root;
        var header = new Grid { ColumnSpacing = 6 };
        header.ColumnDefinitions.Add(new ColumnDefinition());
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var modes = new FlowLine();
        var icons = new ToggleButton { Content = PageText("Icons"), Padding = new Thickness(10, 5, 10, 5) };
        var faces = new ToggleButton { Content = PageText("Emoji"), Padding = new Thickness(10, 5, 10, 5) };
        modes.Children.Add(icons);
        modes.Children.Add(faces);
        var clear = new Button { Content = PageText("Clear"), Padding = new Thickness(9, 5, 9, 5) };
        Grid.SetColumn(clear, 1);
        header.Children.Add(modes);
        header.Children.Add(clear);
        root.Children.Add(header);
        var search = new TextBox { PlaceholderText = PageText("SearchArt") };
        AutomationProperties.SetName(search, search.PlaceholderText);
        root.Children.Add(search);
        var colors = new FlowLine();
        root.Children.Add(colors);

        var grid = new FlowLine { HorizontalAlignment = HorizontalAlignment.Stretch };
        var viewport = new ScrollViewer
        {
            Content = grid, HorizontalScrollMode = ScrollMode.Disabled,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Height = Math.Clamp(Container.ActualHeight - 360, 104, 222)
        };
        root.Children.Add(viewport);
        var selected = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        var preview = new ContentControl { VerticalAlignment = VerticalAlignment.Center };
        var show = new CheckBox { Content = PageText("ShowBadge"), IsChecked = old is { Hidden: false } };
        selected.Children.Add(preview);
        selected.Children.Add(show);
        root.Children.Add(selected);
        selection = () => art == null ? null : new TabBadge
        {
            Art = art, Hidden = show.IsChecked != true, Tint = TabBadge.IsEmoji(art) ? 0 : tint
        }.Normalize(false);

        var tiles = new Dictionary<string, Button>();
        Brush accent = Palette.Brush(Container.ActualTheme == ElementTheme.Dark ? "72CBFF" : "0078B7");
        Brush transparent = new SolidColorBrush(Microsoft.UI.Colors.Transparent);
        Brush ink = Palette.Brush(Container.ActualTheme == ElementTheme.Dark ? "E5EDF5" : "263746");
        var swatches = new List<Button>();
        void UpdateSelection()
        {
            clear.IsEnabled = show.IsEnabled = art != null;
            dialog.IsPrimaryButtonEnabled = old != null || art != null;
            foreach (var item in tiles)
            {
                item.Value.BorderBrush = art == item.Key ? accent : transparent;
                if (item.Value.Content is FontIcon icon) icon.Foreground = BadgeInk(tint, ink);
            }
            for (int i = 0; i < swatches.Count; i++)
                swatches[i].BorderBrush = tint == i ? accent : transparent;
            preview.Content = TabBadge.Glyph(art) is { } mark
                ? BadgeMark(mark, TabBadge.IsEmoji(art), 22, BadgeInk(tint, ink))
                : art == null ? null : new SymbolIcon(Symbol.Pictures);
        }
        Button Cell(string title, double side, object content)
        {
            var button = new Button
            {
                Content = content, Padding = new Thickness(0), MinWidth = 0, MinHeight = 0,
                Width = side, Height = side, CornerRadius = new CornerRadius(7),
                BorderThickness = new Thickness(2), BorderBrush = transparent, Background = transparent
            };
            AutomationProperties.SetName(button, title);
            ToolTipService.SetToolTip(button, title);
            return button;
        }

        for (int i = 0; i <= badgeTints.Length; i++)
        {
            int index = i;
            object circle = index == 0
                ? new TextBlock { Text = "A", FontSize = 15, IsTextScaleFactorEnabled = false }
                : new Ellipse { Width = 20, Height = 20, Fill = BadgeInk(index, ink) };
            var swatch = Cell(PageText("Tint" + index), 32, circle);
            swatch.CornerRadius = new CornerRadius(16);
            swatch.Click += (_, _) => { tint = index; UpdateSelection(); };
            swatches.Add(swatch);
            colors.Children.Add(swatch);
        }

        void Populate()
        {
            grid.Children.Clear();
            tiles.Clear();
            icons.IsChecked = !emoji;
            faces.IsChecked = emoji;
            colors.Visibility = emoji ? Visibility.Collapsed : Visibility.Visible;
            foreach (var choice in TabBadge.Find(search.Text, emoji))
            {
                string id = emoji ? "Emoji." + choice.Id : choice.Id;
                var mark = BadgeMark(emoji ? choice.Emoji : choice.Glyph, emoji, 22, BadgeInk(tint, ink));
                var cell = Cell(choice.Title(lang), 38, mark);
                cell.Click += (_, _) =>
                {
                    art = id;
                    show.IsChecked = true;
                    UpdateSelection();
                };
                tiles.Add(id, cell);
                grid.Children.Add(cell);
            }
            if (tiles.Count == 0)
                grid.Children.Add(new TextBlock { Text = PageText("NoArt"), Opacity = .75, TextWrapping = TextWrapping.Wrap });
            viewport.ChangeView(null, 0, null, true);
            UpdateSelection();
        }
        clear.Click += (_, _) => { art = null; show.IsChecked = false; UpdateSelection(); };
        icons.Click += (_, _) => { emoji = false; Populate(); };
        faces.Click += (_, _) => { emoji = true; Populate(); };
        search.TextChanged += (_, _) => Populate();
        Populate();
        return dialog;
    }
}
