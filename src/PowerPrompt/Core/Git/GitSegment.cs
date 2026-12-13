using System;
using System.IO;

namespace PowerPrompt.Core.Git;

/// <summary>
///     The state of the repository that the prompt shows after the duration.
/// </summary>
/// <param name="Head">
///     The tag, the branch, or the abbreviated commit, as <see cref="GitRepository.ReadHead"/> reads it.
/// </param>
/// <param name="UserName">
///     The configured <c>user.name</c>, or <see langword="null"/> when it was not asked for or no configuration sets it.
/// </param>
internal sealed record GitSegment(string Head, string? UserName)
{
    /// <summary>
    ///     Reads the segment of the repository that contains a directory.
    /// </summary>
    /// <param name="path">
    ///     The directory the prompt shows.
    /// </param>
    /// <param name="withUserName">
    ///     Whether to read <c>user.name</c> as well.
    /// </param>
    /// <returns>
    ///     The segment, or <see langword="null"/> when the directory is in no repository or the repository cannot be
    ///     read, so that the prompt leaves the segment out instead of failing.
    /// </returns>
    internal static GitSegment? Read(string path, bool withUserName)
    {
        try
        {
            if (GitRepository.Discover(path) is not GitRepository repository)
            {
                return null;
            }

            string? userName = withUserName
                ? repository.ReadUserName(HomeDirectory, Environment.GetEnvironmentVariable("XDG_CONFIG_HOME"))
                : null;

            return new GitSegment(repository.ReadHead(), userName);
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    #region Helpers

    private static string HomeDirectory =>
        Environment.GetEnvironmentVariable("HOME") is { Length: > 0 } home
            ? home
            : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    #endregion
}
