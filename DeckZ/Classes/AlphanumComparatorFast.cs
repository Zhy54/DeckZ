using System;
using System.Collections;

namespace DeckZ.Classes;

public class AlphanumComparatorFast : IComparer
{
    public int Compare(object x, object y)
    {
        if (x is not string first || y is not string second || ReferenceEquals(first, second)) return 0;
        ReadOnlySpan<char> left = first, right = second;

        // Item files and groups normally start with a number. Only skip a common
        // directory at a chunk boundary, preserving culture-sensitive comparisons
        // for all other names (including props.json).
        int start = left.LastIndexOfAny('\\', '/') + 1;
        if (start > 0 && start < left.Length && start < right.Length &&
            char.IsDigit(left[start]) && char.IsDigit(right[start]) &&
            left[..start].SequenceEqual(right[..start]))
        {
            left = left[start..];
            right = right[start..];
        }

        while (!left.IsEmpty && !right.IsEmpty)
        {
            bool digitsLeft = char.IsDigit(left[0]), digitsRight = char.IsDigit(right[0]);
            int a = ChunkLength(left, digitsLeft), b = ChunkLength(right, digitsRight);
            int result = digitsLeft && digitsRight
                ? CompareDigits(left[..a], right[..b])
                : left[..a].CompareTo(right[..b], StringComparison.CurrentCulture);
            if (result != 0) return result;
            left = left[a..];
            right = right[b..];
        }
        return first.Length - second.Length;
    }

    private static int ChunkLength(ReadOnlySpan<char> text, bool digits)
    {
        int n = 1;
        while (n < text.Length && char.IsDigit(text[n]) == digits) n++;
        return n;
    }

    private static double Digit(char c) => char.IsAsciiDigit(c) ? c - '0' : char.GetNumericValue(c);

    private static int CompareDigits(ReadOnlySpan<char> left, ReadOnlySpan<char> right)
    {
        // Never narrow a digit run to a machine integer. Non-ASCII decimal
        // digits and leading zeroes follow the same rules as before.
        while (!left.IsEmpty && Digit(left[0]) == 0) left = left[1..];
        while (!right.IsEmpty && Digit(right[0]) == 0) right = right[1..];
        int result = left.Length.CompareTo(right.Length);
        for (int i = 0; result == 0 && i < left.Length; i++)
            result = Digit(left[i]).CompareTo(Digit(right[i]));
        return result;
    }
}

