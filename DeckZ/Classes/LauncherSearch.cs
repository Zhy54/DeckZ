using System;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace DeckZ.Classes;

// Created once per query. No tile visuals, icon loads or filesystem reads.
internal sealed class LauncherSearch
{
    private readonly string query;
    private readonly string[] words;
    private readonly Regex pattern;
    private readonly long started;
    private const StringComparison IgnoreCase = StringComparison.OrdinalIgnoreCase;
    internal bool Empty => query.Length == 0;
    internal bool Invalid { get; }
    internal bool TimedOut { get; private set; }
    internal bool IsPattern => pattern != null;

    internal LauncherSearch(string text)
    {
        query = (text ?? "").Trim();
        words = query.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        if (Empty) return;

        // Delimiters opt into the complete regex syntax. Also accept common
        // unambiguous expressions directly, keeping C++, .exe and paths literal.
        bool delimited = query.Length >= 2 && query[0] == '/' && query[^1] == '/';
        if (!delimited && (IsDirectTarget(query) || !LooksLikePattern(query))) return;
        string expression = delimited ? query[1..^1] : query;
        if (expression.Length is 0 or > 1024) { Invalid = true; return; }
        try
        {
            pattern = new Regex(expression, RegexOptions.CultureInvariant | RegexOptions.IgnoreCase,
                TimeSpan.FromMilliseconds(15));
            started = Stopwatch.GetTimestamp();
        }
        catch (ArgumentException)
        {
            // Half-typed expressions and bracketed filenames remain searchable.
            Invalid = delimited;
        }
    }

    internal static bool IsUrl(string text) =>
        text.StartsWith("http://", IgnoreCase) || text.StartsWith("https://", IgnoreCase)
        || text.StartsWith("www.", IgnoreCase);

    internal static bool IsPath(string text) =>
        (text.Length >= 2 && char.IsLetter(text[0]) && text[1] == ':') || text.StartsWith(@"\\");

    private static bool IsDirectTarget(string text) => IsUrl(text) || IsPath(text);

    private static bool LooksLikePattern(string text) =>
        text.StartsWith('^') || text.EndsWith('$') || text.Contains('|')
        || text.Contains(".*") || text.Contains(".+") || text.Contains("(?")
        || text.Contains(@"\b") || text.Contains(@"\d") || text.Contains(@"\s")
        || (text.Contains('[') && text.IndexOf(']') > text.IndexOf('[')
            && !(text.StartsWith('[') && text.EndsWith(']')));

    // Smaller values win. A display name takes precedence over a path, a
    // description or a page name, independent of the order of the tabs.
    internal int Score(string name, string description, string link, string path,
        string arguments, string group, string page)
    {
        if (Empty || Invalid || TimedOut) return -1;
        if (pattern != null)
        {
            if (Stopwatch.GetElapsedTime(started).TotalMilliseconds > 90) { TimedOut = true; return -1; }
            try
            {
                if (Matches(name)) return 0;
                if (Matches(description) || Matches(link) || (link != path && Matches(path)) || Matches(arguments)) return 4;
                if (Matches(group) || Matches(page)) return 5;
            }
            catch (RegexMatchTimeoutException) { TimedOut = true; }
            return -1;
        }

        if (string.Equals(name, query, IgnoreCase)) return 0;
        if (name?.StartsWith(query, IgnoreCase) == true) return 1;
        if (ItemCaption.Matches(name, query)) return 2;
        if (Contains(description, query) || Contains(link, query) || Contains(path, query)
            || Contains(arguments, query)) return 3;
        if (Contains(group, query) || Contains(page, query)) return 5;
        if (words.Length < 2) return -1;
        foreach (string word in words)
            if (!(Contains(name, word) || Contains(description, word) || Contains(link, word)
                || Contains(path, word) || Contains(arguments, word) || Contains(group, word)
                || Contains(page, word))) return -1;
        return 4;
    }

    private bool Matches(string field) => !string.IsNullOrEmpty(field) && pattern.IsMatch(field);
    private static bool Contains(string field, string value) => field?.Contains(value, IgnoreCase) == true;
}
