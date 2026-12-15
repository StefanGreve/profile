using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace PowerPrompt.Tests.Fixtures;

/// <summary>
///     Runs the git CLI against repositories in a temporary directory, isolated from the configuration of the machine
///     and from the repository whose hooks may run the tests.
/// </summary>
internal sealed class GitCli : IDisposable
{
    // A hook exports these for the repository it runs in, and git would then act on that repository.
    private static readonly string[] RepositoryVariables =
    [
        "GIT_DIR",
        "GIT_WORK_TREE",
        "GIT_COMMON_DIR",
        "GIT_INDEX_FILE",
        "GIT_OBJECT_DIRECTORY",
        "GIT_ALTERNATE_OBJECT_DIRECTORIES",
        "GIT_PREFIX",
    ];

    private readonly string _globalConfig;

    /// <summary>
    ///     Initializes a new instance of the <see cref="GitCli"/> class with an empty temporary directory.
    /// </summary>
    internal GitCli()
    {
        this.Root = Path.Join(Path.GetTempPath(), "powerprompt-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(this.Root);
        this._globalConfig = Path.Join(this.Root, "global.gitconfig");
        File.WriteAllText(this._globalConfig, string.Empty);
    }

    /// <summary>
    ///     Gets the temporary directory that holds the repositories.
    /// </summary>
    internal string Root { get; }

    /// <summary>
    ///     Creates a repository on <c>master</c> with two empty commits and a local <c>user.name</c>.
    /// </summary>
    /// <param name="name">
    ///     The directory name of the repository below <see cref="Root"/>.
    /// </param>
    /// <returns>
    ///     The work tree of the repository.
    /// </returns>
    internal string Init(string name)
    {
        string path = Path.Join(this.Root, name);
        this.Run(this.Root, "init", "--quiet", "--initial-branch=master", path);
        this.Run(path, "config", "user.name", "Test User");
        this.Run(path, "commit", "--quiet", "--allow-empty", "-m", "first");
        this.Run(path, "commit", "--quiet", "--allow-empty", "-m", "second");

        return path;
    }

    /// <summary>
    ///     Runs git and returns its output.
    /// </summary>
    /// <param name="workingDirectory">
    ///     The directory git runs in.
    /// </param>
    /// <param name="arguments">
    ///     The arguments after the configuration overrides.
    /// </param>
    /// <returns>
    ///     The standard output, without the trailing line break.
    /// </returns>
    internal string Run(string workingDirectory, params string[] arguments)
    {
        var start = new ProcessStartInfo("git")
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        foreach (string argument in (string[])["-c", "core.fsmonitor=false", "-c", "commit.gpgsign=false", "-c", "tag.gpgsign=false", .. arguments])
        {
            start.ArgumentList.Add(argument);
        }

        foreach (string variable in RepositoryVariables)
        {
            start.Environment.Remove(variable);
        }

        start.Environment["GIT_CONFIG_NOSYSTEM"] = "1";
        start.Environment["GIT_CONFIG_GLOBAL"] = this._globalConfig;
        start.Environment["GIT_AUTHOR_NAME"] = start.Environment["GIT_COMMITTER_NAME"] = "Test User";
        start.Environment["GIT_AUTHOR_EMAIL"] = start.Environment["GIT_COMMITTER_EMAIL"] = "test@example.invalid";
        start.Environment["GIT_AUTHOR_DATE"] = start.Environment["GIT_COMMITTER_DATE"] = "2026-11-25T12:00:00+01:00";

        using Process process = Process.Start(start) ?? throw new InvalidOperationException("git did not start.");
        Task<string> error = process.StandardError.ReadToEndAsync();
        string output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"git {string.Join(' ', arguments)} failed: {error.GetAwaiter().GetResult()}");
        }

        return output.TrimEnd();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        // git writes its objects read-only, which Directory.Delete refuses on Windows.
        foreach (string file in Directory.EnumerateFiles(this.Root, "*", SearchOption.AllDirectories))
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }

        Directory.Delete(this.Root, recursive: true);
    }
}
