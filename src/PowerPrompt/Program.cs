using System;
using System.CommandLine;
using System.IO;
using System.Text;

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
        var path = new Option<string>("--path")
        {
            Description = "Directory whose name the prompt shows.",
            DefaultValueFactory = static _ => Environment.CurrentDirectory,
        };

        var nested = new Option<int>("--nested")
        {
            Description = "Nested prompt level of the calling session.",
        };

        nested.Validators.Add(static result =>
        {
            if (result.GetValueOrDefault<int>() < 0)
            {
                result.AddError("--nested must not be negative.");
            }
        });

        var root = new RootCommand("Renders the prompt of profile.ps1.") { path, nested };

        root.SetAction(parseResult =>
        {
            Write(Render(parseResult.GetValue(path)!, parseResult.GetValue(nested)));
            return 0;
        });

        return root.Parse(args).Invoke();
    }

    private static string Render(string path, int nested) =>
        new StringBuilder(128)
            .Append('[')
            .Append(Environment.UserName).Append('@').Append(Environment.MachineName).Append(' ')
            .Append(new DirectoryInfo(path).Name)
            .Append(']')
            .Append(Environment.NewLine)
            .Append(Environment.IsPrivilegedProcess ? '#' : '>', nested + 1)
            .Append(' ')
            .ToString();

    private static void Write(string text)
    {
        using Stream output = Console.OpenStandardOutput();
        output.Write(Encoding.UTF8.GetBytes(text));
    }
}
