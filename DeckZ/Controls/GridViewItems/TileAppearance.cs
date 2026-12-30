using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using DeckZ.Classes;
using System;

namespace DeckZ.Controls.GridViewItems
{
    internal static class TileAppearance
    {
        internal static double ListHeight(TabViewOptions view)
            => Math.Ceiling(Math.Max(view.ListIconSize, view.ListFontSize * 1.6)) + 12;

        internal static void ApplyList(Border border, Grid panel, FrameworkElement icon, TextBlock label,
            TabViewOptions view, double width)
        {
            if (panel.ColumnDefinitions.Count == 0)
            {
                panel.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                panel.ColumnDefinitions.Add(new ColumnDefinition());
                panel.RowDefinitions[0].Height = new GridLength(1, GridUnitType.Star);
                panel.RowDefinitions[1].Height = new GridLength(0);
                Grid.SetRow(label, 0);
                Grid.SetColumn(label, 1);
            }

            border.Margin = new Thickness(0);
            label.Height = double.NaN;
            label.VerticalAlignment = VerticalAlignment.Center;
            border.Width = width;
            border.Height = ListHeight(view);
            icon.Width = icon.Height = view.ListIconSize;
            icon.HorizontalAlignment = HorizontalAlignment.Left;
            icon.VerticalAlignment = VerticalAlignment.Center;
            icon.Margin = new Thickness(6, 0, 8, 0);
            label.Margin = new Thickness(0, 0, 8, 0);
            label.HorizontalAlignment = HorizontalAlignment.Stretch;
            label.TextAlignment = TextAlignment.Left;
            label.TextWrapping = TextWrapping.NoWrap;
            label.MaxLines = 1;
            label.MinHeight = 0;
            label.FontSize = view.ListFontSize;
            if (view.ListFontFamily.Length == 0)
                label.ClearValue(TextBlock.FontFamilyProperty);
            else
                label.FontFamily = new FontFamily(view.ListFontFamily);
        }

        internal static void RestoreGrid(Grid panel, FrameworkElement icon, TextBlock label)
        {
            panel.ColumnDefinitions.Clear();
            panel.RowDefinitions[0].Height = new GridLength(5, GridUnitType.Star);
            panel.RowDefinitions[1].Height = GridLength.Auto;
            Grid.SetRow(label, 1);
            Grid.SetColumn(label, 0);
            icon.ClearValue(FrameworkElement.WidthProperty);
            icon.ClearValue(FrameworkElement.HeightProperty);
            icon.ClearValue(FrameworkElement.MarginProperty);
            icon.HorizontalAlignment = HorizontalAlignment.Stretch;
            icon.VerticalAlignment = VerticalAlignment.Stretch;
            label.ClearValue(FrameworkElement.MarginProperty);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.TextAlignment = TextAlignment.Center;
            label.ClearValue(TextBlock.TextWrappingProperty);
            label.ClearValue(TextBlock.MaxLinesProperty);
        }

        internal static IconGridOptions Icons => App.MainWindow?.CurrentIcons ?? MainWindow.LegacyIcons;

        private static (string Name, double Size, int Lines, double Scale) measured;
        private static double textHeight;
        private static readonly Windows.UI.ViewManagement.UISettings textSettings = new();

        // Measure the actual font at the user's Windows text scaling. Keep rows uniform
        // even when the first tile happens to have just one short line.
        private static double MeasureCaption(IconGridOptions options)
        {
            var key = (options.Font, options.Size, options.Lines, textSettings.TextScaleFactor);
            if (key == measured) return textHeight;
            var sample = new TextBlock
            {
                FontSize = options.Size,
                Text = options.Lines == 2 ? "Ag国\nAg国" : "Ag国"
            };
            if (options.Font.Length > 0) sample.FontFamily = new FontFamily(options.Font);
            sample.Measure(new Windows.Foundation.Size(double.PositiveInfinity, double.PositiveInfinity));
            textHeight = Math.Ceiling(sample.DesiredSize.Height) + 1;
            measured = key;
            return textHeight;
        }

        internal static void Apply(Border border, TextBlock label, double scale, string name)
        {
            var options = Icons;
            const double verticalBorder = 5;
            double content = Math.Max(1, 95 * scale - verticalBorder);
            double caption = Math.Max(MeasureCaption(options), content * 2 / 7);
            border.Width = options.Width * scale;
            border.Height = verticalBorder + content * 5 / 7 + caption;
            border.Margin = new Thickness(0, 0, options.GapX, options.GapY);
            label.MinHeight = 0;
            label.Height = caption;
            label.VerticalAlignment = VerticalAlignment.Top;
            label.HorizontalAlignment = HorizontalAlignment.Stretch;
            label.TextAlignment = TextAlignment.Center;
            label.MaxLines = options.Lines;
            label.TextWrapping = options.Lines == 2 ? TextWrapping.Wrap : TextWrapping.NoWrap;
            label.Text = ItemCaption.Display(name, options.Lines == 2);
            label.FontSize = options.Size;
            if (string.IsNullOrEmpty(options.Font))
                label.ClearValue(TextBlock.FontFamilyProperty);
            else
                label.FontFamily = new FontFamily(options.Font);
        }
    }
}
