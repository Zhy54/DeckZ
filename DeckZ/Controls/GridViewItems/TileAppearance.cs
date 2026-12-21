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

        internal static void Apply(Border border, TextBlock label, double scale)
        {
            // Preserve the original 5:2 icon/label split unless the text needs more room.
            const double verticalBorder = 5;
            double height = 95 * scale;
            double normalLabel = (height - verticalBorder) * 2 / 7;
            double labelHeight = Math.Max(UserSettingsClass.LabelSize * 1.6, normalLabel);
            border.Width = UserSettingsClass.TileWidth * scale;
            border.Height = height + labelHeight - normalLabel;
            label.MinHeight = labelHeight;
            label.FontSize = UserSettingsClass.LabelSize;
            if (string.IsNullOrEmpty(UserSettingsClass.LabelFont))
                label.ClearValue(TextBlock.FontFamilyProperty);
            else
                label.FontFamily = new FontFamily(UserSettingsClass.LabelFont);
        }
    }
}
