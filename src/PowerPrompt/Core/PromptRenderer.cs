using System;
using System.Globalization;
using System.IO;
using System.Text;

using PowerPrompt.Cli;
using PowerPrompt.Core.Git;
using PowerPrompt.Core.Internals.Terminal;

namespace PowerPrompt.Core;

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
    /// <param name="git">
    ///     The state of the repository that contains the directory, or <see langword="null"/> outside a repository.
    /// </param>
    /// <returns>
    ///     The prompt, with its color sequences and the line break before the marker.
    /// </returns>
    internal static string Render(PromptOptions options, PromptContext context, GitSegment? git)
    {
        var prompt = new StringBuilder(160);
        bool colors = context.UseColors;

        // [username@host cwd]
        prompt.Append('[')
            .Append(Paint(AnsiCodes.BrightCyan, colors))
            .Append(context.UserName)
            .Append(Paint(AnsiCodes.White, colors))
            .Append('@')
            .Append(context.MachineName)
            .Append(' ')
            .Append(Paint(AnsiCodes.Green, colors))
            .Append(new DirectoryInfo(options.Path).Name)
            .Append(Paint(AnsiCodes.White, colors))
            .Append(']');

        if (context.BatteryPercent is int percent)
        {
            // [ddd%]
            prompt.Append(' ')
                .Append(Paint(AnsiCodes.White, colors))
                .Append('[')
                .Append(Paint(BatteryStatus.ChargeColor(percent), colors))
                .Append(percent.ToString(CultureInfo.InvariantCulture))
                .Append('%')
                .Append(Paint(AnsiCodes.White, colors))
                .Append(']');
        }

        if (options.DurationMs is long durationMs)
        {
            // (HH:mm:ss:fff)
            prompt.Append(' ')
                .Append(Paint(AnsiCodes.Yellow, colors))
                .Append('(')
                .Append(FormatDuration(durationMs))
                .Append(')')
                .Append(Paint(AnsiCodes.White, colors));
        }

        if (options.Timestamp)
        {
            // (HH:mm:ss)
            prompt.Append(' ')
                .Append(Paint(AnsiCodes.BrightBlack, colors))
                .Append('(')
                .Append(context.LocalTime.ToString("HH:mm:ss", CultureInfo.InvariantCulture))
                .Append(')')
                .Append(Paint(AnsiCodes.White, colors));
        }

        if (git is not null)
        {
            // ([gituser@]branch|tag|commit)
            prompt.Append(' ')
                .Append(Paint(AnsiCodes.Blue, colors))
                .Append('(')
                .Append(Paint(AnsiCodes.Cyan, colors))
                .Append(options.GitUser ? git.UserName : null)
                .Append(Paint(AnsiCodes.Blue, colors))
                .Append(Paint(AnsiCodes.BrightBlue, colors))
                .Append(options.GitUser ? "@" : null)
                .Append(Paint(AnsiCodes.Blue, colors))
                .Append(git.Head)
                .Append(')')
                .Append(Paint(AnsiCodes.White, colors));
        }

        if (context.VirtualEnvironment is string environment)
        {
            // (name)
            prompt.Append(' ')
                .Append(Paint(AnsiCodes.Magenta, colors))
                .Append('(')
                .Append(environment)
                .Append(')')
                .Append(Paint(AnsiCodes.White, colors));
        }

        // #|>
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

    #region Helpers

    private static string Paint(string code, bool useColors) =>
        useColors ? code : string.Empty;

    #endregion
}
