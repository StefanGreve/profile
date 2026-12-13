using System;
using System.Collections.Generic;
using System.Text;

namespace PowerPrompt.Core.Git;

/// <summary>
///     Orders tag names as <c>git tag --sort=version:refname</c> does, so that <c>v1.9.0</c> comes before
///     <c>v1.10.0</c>.
/// </summary>
/// <remarks>
///     A port of the <c>versioncmp</c> function of Git, which follows <c>strverscmp</c> of the GNU C library: runs of
///     digits compare as numbers, and a run that starts with a zero compares as a fraction. The
///     <c>versionsort.suffix</c> setting is not read.
/// </remarks>
internal sealed class VersionComparer : IComparer<string>
{
    private const byte Normal = 0;
    private const byte Integral = 3;
    private const byte Fractional = 6;
    private const byte Zeros = 9;
    private const sbyte Cmp = 2;
    private const sbyte Len = 3;

    /// <summary>
    ///     Gets the shared instance.
    /// </summary>
    internal static VersionComparer Instance { get; } = new VersionComparer();

    private static ReadOnlySpan<byte> NextState =>
    [
        Normal, Integral, Zeros,
        Normal, Integral, Integral,
        Normal, Fractional, Fractional,
        Normal, Fractional, Zeros,
    ];

    private static ReadOnlySpan<sbyte> ResultType =>
    [
        Cmp, Cmp, Cmp, Cmp, Len, Cmp, Cmp, Cmp, Cmp,
        Cmp, -1, -1, +1, Len, Len, +1, Len, Len,
        Cmp, Cmp, Cmp, Cmp, Cmp, Cmp, Cmp, Cmp, Cmp,
        Cmp, +1, +1, -1, Cmp, Cmp, -1, Cmp, Cmp,
    ];

    /// <inheritdoc/>
    public int Compare(string? x, string? y)
    {
        if (ReferenceEquals(x, y))
        {
            return 0;
        }

        if (x is null)
        {
            return -1;
        }

        if (y is null)
        {
            return 1;
        }

        byte[] left = Encoding.UTF8.GetBytes(x);
        byte[] right = Encoding.UTF8.GetBytes(y);
        int index = 0;
        int c1 = At(left, index);
        int c2 = At(right, index);
        int state = Normal + Class(c1);
        int difference;

        while ((difference = c1 - c2) == 0)
        {
            if (c1 == 0)
            {
                return 0;
            }

            state = NextState[state];
            index++;
            c1 = At(left, index);
            c2 = At(right, index);
            state += Class(c1);
        }

        int result = ResultType[(state * 3) + Class(c2)];

        if (result == Cmp)
        {
            return difference;
        }

        if (result != Len)
        {
            return result;
        }

        for (int position = index + 1; ; position++)
        {
            if (!IsDigit(At(left, position)))
            {
                return IsDigit(At(right, position)) ? -1 : difference;
            }

            if (!IsDigit(At(right, position)))
            {
                return 1;
            }
        }
    }

    #region Helpers

    private static int At(byte[] text, int index) =>
        index < text.Length ? text[index] : 0;

    private static bool IsDigit(int character) =>
        character is >= '0' and <= '9';

    private static int Class(int character) =>
        (character == '0' ? 1 : 0) + (IsDigit(character) ? 1 : 0);

    #endregion
}
