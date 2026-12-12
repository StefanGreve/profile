using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace PowerPrompt;

/// <summary>
///     Renders the prompt of <c>profile.ps1</c> from the parsed options and the calling process.
/// </summary>
internal static class PromptRenderer
{
    /// <summary>
    ///     Renders the prompt.
    /// </summary>
    /// <param name="options">
    ///     The parsed command line.
    /// </param>
    /// <param name="context">
    ///     The user, host and elevation of the calling process.
    /// </param>
    /// <returns>
    ///     The prompt, with its color sequences and the line break before the marker.
    /// </returns>
    internal static string Render(PromptOptions options, PromptContext context)
    {
        var prompt = new StringBuilder(160);

        prompt.Append('[')
            .Append(AnsiCodes.BrightCyan).Append(context.UserName)
            .Append(AnsiCodes.White).Append('@').Append(context.MachineName).Append(' ')
            .Append(AnsiCodes.Green).Append(new DirectoryInfo(options.Path).Name)
            .Append(AnsiCodes.White).Append(']');

        if (options.DurationMs is long durationMs)
        {
            prompt.Append(' ')
                .Append(AnsiCodes.Yellow).Append('(').Append(FormatDuration(durationMs)).Append(')')
                .Append(AnsiCodes.White);
        }

        prompt.Append(Environment.NewLine)
            .Append(context.IsPrivileged ? '#' : '>', options.Nested + 1)
            .Append(' ');

        return prompt.ToString();
    }

    /// <summary>
    ///     Formats a duration as <c>HH:mm:ss:fff</c>. Days are dropped, as in the prompt that <c>profile.ps1</c>
    ///     rendered itself.
    /// </summary>
    /// <param name="milliseconds">
    ///     The duration in milliseconds.
    /// </param>
    /// <returns>
    ///     The formatted duration, without parentheses.
    /// </returns>
    internal static string FormatDuration(long milliseconds)
    {
        var duration = TimeSpan.FromMilliseconds(milliseconds);

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{duration.Hours:D2}:{duration.Minutes:D2}:{duration.Seconds:D2}:{duration.Milliseconds:D3}");
    }
}
