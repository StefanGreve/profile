using System;
using System.IO;

using PowerPrompt.Core;

namespace PowerPrompt.Cli;

/// <summary>
///     The facts about the calling process that the prompt shows.
/// </summary>
/// <param name="UserName">
///     The name of the user that runs the session.
/// </param>
/// <param name="MachineName">
///     The name of the computer.
/// </param>
/// <param name="IsPrivileged">
///     Indicates whether the session runs elevated, which turns the marker into <c>#</c>.
/// </param>
/// <param name="UseColors">
///     Indicates whether the prompt carries color sequences, as <see cref="SupportsColors"/> decides.
/// </param>
internal sealed record PromptContext(string UserName, string MachineName, bool IsPrivileged, bool UseColors)
{
    /// <summary>
    ///     Gets the local time the prompt renders at.
    /// </summary>
    internal DateTimeOffset LocalTime { get; init; }

    /// <summary>
    ///     Gets the name of the active Python virtual environment, or <see langword="null"/> when none is active.
    /// </summary>
    internal string? VirtualEnvironment { get; init; }

    /// <summary>
    ///     Gets the battery charge in percent while the device runs on battery power or the battery is charging, or
    ///     <see langword="null"/> otherwise and when the prompt does not show it.
    /// </summary>
    internal int? BatteryPercent { get; init; }

    /// <summary>
    ///     Reads the context of the current process.
    /// </summary>
    /// <param name="withBattery">
    ///     Indicates whether to read the battery as well, which the prompt shows only on request.
    /// </param>
    /// <returns>
    ///     The context.
    /// </returns>
    internal static PromptContext Read(bool withBattery) =>
        new PromptContext(
            Environment.UserName,
            Environment.MachineName,
            Environment.IsPrivilegedProcess,
            SupportsColors(Environment.GetEnvironmentVariable("NO_COLOR"), Environment.GetEnvironmentVariable("TERM")))
        {
            LocalTime = TimeProvider.System.GetLocalNow(),
            VirtualEnvironment = VirtualEnvironmentName(Environment.GetEnvironmentVariable("VIRTUAL_ENV")),
            BatteryPercent = withBattery ? BatteryStatus.ReadChargePercent() : null,
        };

    /// <summary>
    ///     Reads the name of a virtual environment from its directory, as <c>profile.ps1</c> did with
    ///     <c>[Path]::GetFileName($env:VIRTUAL_ENV)</c>.
    /// </summary>
    /// <param name="directory">
    ///     The value of <c>VIRTUAL_ENV</c>.
    /// </param>
    /// <returns>
    ///     The last segment of the directory, or <see langword="null"/> when no virtual environment is active.
    /// </returns>
    internal static string? VirtualEnvironmentName(string? directory) =>
        string.IsNullOrEmpty(directory) ? null : Path.GetFileName(Path.TrimEndingDirectorySeparator(directory));

    /// <summary>
    ///     Decides whether the prompt colors, from the environment the session passes on.
    /// </summary>
    /// <param name="noColor">
    ///     The value of <c>NO_COLOR</c>. Any value but the empty string switches colors off, <c>0</c> included.
    /// </param>
    /// <param name="term">
    ///     The value of <c>TERM</c>, which switches colors off when it names a dumb terminal.
    /// </param>
    /// <returns>
    ///     <see langword="true"/> when the prompt colors, <see langword="false"/> otherwise.
    /// </returns>
    /// <remarks>
    ///     Unlike a tool that writes to a terminal, the prompt ignores whether its output is redirected:
    ///     <c>profile.ps1</c> always captures it, and the PowerShell host renders the sequences.
    /// </remarks>
    /// <seealso href="https://no-color.org/">NO_COLOR</seealso>
    internal static bool SupportsColors(string? noColor, string? term) =>
        string.IsNullOrEmpty(noColor) && !string.Equals(term, "dumb", StringComparison.Ordinal);
}
