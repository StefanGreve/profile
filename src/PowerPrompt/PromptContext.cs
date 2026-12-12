using System;

namespace PowerPrompt;

/// <summary>
///     The facts about the calling process that the prompt shows.
/// </summary>
/// <param name="UserName">
///     The name of the user who runs the session.
/// </param>
/// <param name="MachineName">
///     The name of the machine the session runs on.
/// </param>
/// <param name="IsPrivileged">
///     Whether the process runs elevated on Windows or as root elsewhere, which turns the marker into <c>#</c>.
/// </param>
internal sealed record PromptContext(string UserName, string MachineName, bool IsPrivileged)
{
    /// <summary>
    ///     Gets the context of the current process.
    /// </summary>
    internal static PromptContext Current =>
        new PromptContext(Environment.UserName, Environment.MachineName, Environment.IsPrivilegedProcess);
}
