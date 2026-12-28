using DeckZ.Classes;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DeckZ
{
    // Reading the system font collection is deferred until the dropdown opens.
    public sealed partial class SettingsWindow
    {
        internal static readonly System.Lazy<string[]> InstalledFontNames = new(() =>
        {
            var names = new System.Collections.Generic.SortedSet<string>(System.StringComparer.CurrentCultureIgnoreCase);
            using var fonts = new System.Drawing.Text.InstalledFontCollection();
            foreach (var family in fonts.Families)
            {
                using (family) names.Add(family.Name);
            }
            return System.Linq.Enumerable.ToArray(names);
        });
    }
}
