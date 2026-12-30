using System;

namespace DeckZ.Classes;

// The Grid measures the real title and buttons at Auto width. Its star column
// gives every unused pixel (including a short account name) to the search box.
internal readonly record struct HeaderLayout(double TitleLimit, bool Compact, bool AccountName)
{
    internal static HeaderLayout Measure(double width, int count, bool account, bool full, double stride)
    {
        const double minSearch = 152, minTitle = 100, maxTitle = 280;
        double room = width - (full ? 2 : 1) * stride; // App settings and fullscreen close
        // Toggling actions must never grow the title or reveal the account name
        // at the expense of the space just released. Use a fixed four-slot budget.
        bool narrow = room - 4 * stride < minSearch + (full ? 0 : minTitle);
        bool compact = narrow && count > 1;
        double titleBudget = room - (narrow ? 1 : 4) * stride - minSearch;
        // Expanded identity adds up to 23 + 6 + 134 + 18 - 32 DIP.
        bool showName = account && !narrow && room - 4 * stride >= (full ? 0 : maxTitle) + 220 + 150;
        return new(Math.Clamp(titleBudget, 64, maxTitle), compact, showName);
    }
}
