using System;
using System.Collections.Generic;

namespace DeckZ.Classes;

internal readonly record struct TabRowLayout(int[] Lengths, int Columns, double Width, bool Scrolls)
{
    // Measured text governs wrapping. Every row reserves the same columns,
    // including the vacant trailing cells of a shorter final row.
    internal static TabRowLayout Measure(IEnumerable<double> widths, double available, bool wrap, double maxWidth)
    {
        int rows = 1, count = 0;
        double used = 0;
        foreach (double width in widths)
        {
            if (wrap && used + width > available && used > 0)
            {
                rows++;
                used = 0;
            }
            used += Math.Min(width, available);
            count++;
        }
        if (count == 0 || available < 1) return new(Array.Empty<int>(), 0, 0, false);
        int perRow = count / rows;
        int remainder = count % rows;
        int columns = perRow + (remainder > 0 ? 1 : 0);
        var lengths = new int[rows];
        for (int row = 0; row < rows; row++) lengths[row] = perRow + (row < remainder ? 1 : 0);
        return new(lengths, columns, Math.Clamp(available / columns, 60, maxWidth), !wrap && used > available);
    }
}
