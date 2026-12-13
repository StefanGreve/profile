namespace PowerPrompt.Core.Internals.Terminal;

/// <summary>
///     Provides the foreground color sequences of <c>$PSStyle.Foreground</c>, which the prompt of
///     <c>profile.ps1</c> is drawn with.
/// </summary>
internal static class AnsiCodes
{
    /// <summary>
    ///     The sequence of <c>$PSStyle.Foreground.Red</c>.
    /// </summary>
    internal const string Red = "\e[31m";

    /// <summary>
    ///     The sequence of <c>$PSStyle.Foreground.Green</c>.
    /// </summary>
    internal const string Green = "\e[32m";

    /// <summary>
    ///     The sequence of <c>$PSStyle.Foreground.Yellow</c>.
    /// </summary>
    internal const string Yellow = "\e[33m";

    /// <summary>
    ///     The sequence of <c>$PSStyle.Foreground.Blue</c>.
    /// </summary>
    internal const string Blue = "\e[34m";

    /// <summary>
    ///     The sequence of <c>$PSStyle.Foreground.Magenta</c>.
    /// </summary>
    internal const string Magenta = "\e[35m";

    /// <summary>
    ///     The sequence of <c>$PSStyle.Foreground.Cyan</c>.
    /// </summary>
    internal const string Cyan = "\e[36m";

    /// <summary>
    ///     The sequence of <c>$PSStyle.Foreground.White</c>.
    /// </summary>
    internal const string White = "\e[37m";

    /// <summary>
    ///     The sequence of <c>$PSStyle.Foreground.BrightBlack</c>.
    /// </summary>
    internal const string BrightBlack = "\e[90m";

    /// <summary>
    ///     The sequence of <c>$PSStyle.Foreground.BrightBlue</c>.
    /// </summary>
    internal const string BrightBlue = "\e[94m";

    /// <summary>
    ///     The sequence of <c>$PSStyle.Foreground.BrightCyan</c>.
    /// </summary>
    internal const string BrightCyan = "\e[96m";
}
