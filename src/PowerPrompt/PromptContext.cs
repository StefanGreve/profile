using System;

namespace PowerPrompt;

/// <summary>
///     The facts about the calling process that the prompt shows.
/// </summary>
/// <param name="UserName"></param>
/// <param name="MachineName"></param>
/// <param name="IsPrivileged"></param>
/// <param name="UseColors">
///     Whether the prompt carries color sequences, as <see cref="SupportsColors"/> decides.
/// </param>
internal sealed record PromptContext(string UserName, string MachineName, bool IsPrivileged, bool UseColors)
{
    /// <summary>
    ///     Gets the context of the current process.
    /// </summary>
    internal static PromptContext Current =>
        new PromptContext(
            Environment.UserName,
            Environment.MachineName,
            Environment.IsPrivilegedProcess,
            SupportsColors(Environment.GetEnvironmentVariable("NO_COLOR"), Environment.GetEnvironmentVariable("TERM")));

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
