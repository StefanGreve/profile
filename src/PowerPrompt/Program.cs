using System;
using System.IO;
using System.Text;

using PowerPrompt.Cli;
using PowerPrompt.Core;
using PowerPrompt.Core.Git;

namespace PowerPrompt;

/// <summary>
///     Entry point for the <c>powerprompt</c> command line tool, which renders the prompt of <c>profile.ps1</c>.
/// </summary>
internal static class Program
{
    /// <summary>
    ///     Writes the prompt to standard output.
    /// </summary>
    /// <param name="args">
    ///     Command line arguments passed to the tool.
    /// </param>
    /// <returns>
    ///     Zero on success, a non-zero exit code when the command line is invalid.
    /// </returns>
    public static int Main(string[] args)
    {
        return PromptOptions
            .CreateCommand(static options =>
            {
                var git = GitSegment.Read(options.Repository ?? options.Path, options.GitUser);
                Write(PromptRenderer.Render(options, PromptContext.Read(options.Battery), git));
                return 0;
            })
            .Parse(args)
            .Invoke();
    }

    #region Helpers

    private static void Write(string text)
    {
        using Stream output = Console.OpenStandardOutput();
        output.Write(Encoding.UTF8.GetBytes(text));
    }

    #endregion
}
