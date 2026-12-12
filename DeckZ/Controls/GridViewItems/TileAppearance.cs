using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using DeckZ.Classes;
using System;

namespace DeckZ.Controls.GridViewItems
{
    internal static class TileAppearance
    {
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
