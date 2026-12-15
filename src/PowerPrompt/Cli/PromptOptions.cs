using System;
using System.CommandLine;
using System.CommandLine.Parsing;
using System.Globalization;

namespace PowerPrompt.Cli;

/// <summary>
///     The values of the command line, after parsing.
/// </summary>
/// <param name="Path">
///     The directory whose name the prompt shows.
/// </param>
/// <param name="Nested">
///     The nested prompt level of the calling session.
/// </param>
/// <param name="DurationMs">
///     The duration of the last command in milliseconds, or <see langword="null"/> to leave the segment out.
/// </param>
/// <param name="GitUser">
///     Indicates whether the Git segment shows <c>user.name</c> and <c>@</c> before the head.
/// </param>
/// <param name="Timestamp">
///     Indicates whether the prompt shows the current time after the duration.
/// </param>
/// <param name="Battery">
///     Indicates whether the prompt shows the battery charge while the device runs on battery power or the battery
///     is charging.
/// </param>
internal sealed record PromptOptions(string Path, int Nested, long? DurationMs, bool GitUser, bool Timestamp, bool Battery)
{
    /// <summary>
    ///     Gets the file system directory whose repository the Git segment shows, or <see langword="null"/> to look
    ///     it up from <see cref="Path"/>.
    /// </summary>
    /// <remarks>
    ///     <c>profile.ps1</c> passes the location as the shell shows it in <see cref="Path"/>, such as <c>Repo:\</c> on
    ///     a PowerShell drive, and its file system path here, so that the name stays as the shell shows it.
    /// </remarks>
    internal string? Repository { get; init; }

    /// <summary>
    ///     Creates the command line of the tool.
    /// </summary>
    /// <param name="action">
    ///     Receives the parsed options and returns the exit code.
    /// </param>
    /// <returns>
    ///     The root command, ready to parse the arguments.
    /// </returns>
    internal static RootCommand CreateCommand(Func<PromptOptions, int> action)
    {
        var path = new Option<string>("--path")
        {
            Description = "Directory whose name the prompt shows.",
            DefaultValueFactory = static _ => Environment.CurrentDirectory,
        };

        var repository = new Option<string?>("--repository")
        {
            Description = "File system directory whose repository the Git segment shows. Defaults to --path.",
        };

        var nested = new Option<int>("--nested")
        {
            Description = "Nested prompt level of the calling session.",
        };

        var durationMs = new Option<long?>("--duration-ms")
        {
            Description = "Duration of the last command in milliseconds. Without it, the prompt shows no duration.",
        };

        var gitUser = new Option<bool>("--git-user")
        {
            Description = "Show the Git user name before the head of the repository.",
        };

        var timestamp = new Option<bool>("--timestamp")
        {
            Description = "Show the current time after the duration.",
        };

        var battery = new Option<bool>("--battery")
        {
            Description = "Show the battery charge while the device runs on battery power or the battery is charging.",
        };

        nested.Validators.Add(RejectNegative);
        durationMs.Validators.Add(RejectNegative);

        var command = new RootCommand("Renders the prompt of profile.ps1.")
        {
            path,
            repository,
            nested,
            durationMs,
            gitUser,
            timestamp,
            battery,
        };

        command.SetAction(parseResult => action(new PromptOptions(
            parseResult.GetValue(path)!,
            parseResult.GetValue(nested),
            parseResult.GetValue(durationMs),
            parseResult.GetValue(gitUser),
            parseResult.GetValue(timestamp),
            parseResult.GetValue(battery))
        {
            Repository = parseResult.GetValue(repository),
        }));

        return command;
    }

    #region Helpers

    // Validators run before conversion errors are recorded, and reading the value of an unconvertible token throws
    // (dotnet/command-line-api#2645), so the token is parsed here and type errors are left to the parser.
    private static void RejectNegative(OptionResult result)
    {
        if (result.Tokens is [{ Value: string token }]
            && long.TryParse(token, NumberStyles.Integer, CultureInfo.CurrentCulture, out long value)
            && value < 0)
        {
            result.AddError($"{result.Option.Name} must not be negative.");
        }
    }

    #endregion
}
