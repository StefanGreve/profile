using System;
using System.IO;
using System.Threading.Tasks;

using PowerPrompt.Core.Git;
using PowerPrompt.Tests.Fixtures;

namespace PowerPrompt.Tests.Core.Git;

/// <summary>
///     Integration tests that compare the <see cref="GitRepository"/> class with the git CLI, on repositories that
///     the git CLI creates.
/// </summary>
[Category(Categories.Integration)]
public class GitRepositoryIntegrationTests
{
    #region ReadHead Tests

    /// <summary>
    ///     Verifies that on the default branch the tool shows the first tag on the commit in version order, as
    ///     <c>git tag --points-at HEAD --sort=version:refname</c> lists them, with loose references and objects and
    ///     after <c>git gc</c> has packed both.
    /// </summary>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReadHead_Test_TagsOnTheDefaultBranch_MatchGit(bool collectGarbage)
    {
        // Arrange
        using var git = new GitCli();
        string repository = InitWithTags(git);

        if (collectGarbage)
        {
            git.Run(repository, "gc", "--quiet");
        }

        string expected = FirstLine(git.Run(repository, "tag", "--points-at", "HEAD", "--sort=version:refname"));

        // Act
        string head = Open(repository).ReadHead();

        // Assert
        await Assert.That(head).IsEqualTo(expected);
    }

    /// <summary>
    ///     Verifies that annotated tags are peeled from a pack while their references stay loose, the state that
    ///     <c>git repack</c> leaves behind.
    /// </summary>
    [Test]
    public async Task ReadHead_Test_LooseReferencesToPackedTags_MatchGit()
    {
        // Arrange
        using var git = new GitCli();
        string repository = InitWithTags(git);
        git.Run(repository, "repack", "-a", "-d", "--quiet");
        string tagObject = git.Run(repository, "rev-parse", "refs/tags/v1.9.0");
        string expected = FirstLine(git.Run(repository, "tag", "--points-at", "HEAD", "--sort=version:refname"));

        // Act
        string head = Open(repository).ReadHead();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(File.Exists(Path.Join(repository, ".git", "refs", "tags", "v1.9.0"))).IsTrue();
            await Assert.That(File.Exists(Path.Join(repository, ".git", "objects", tagObject[..2], tagObject[2..]))).IsFalse();
            await Assert.That(head).IsEqualTo(expected);
        }
    }

    /// <summary>
    ///     Verifies that a branch other than the default branch shows as <c>git branch --show-current</c> prints it.
    /// </summary>
    [Test]
    public async Task ReadHead_Test_OtherBranch_MatchesGit()
    {
        // Arrange
        using var git = new GitCli();
        string repository = InitWithTags(git);
        git.Run(repository, "checkout", "--quiet", "-b", "feature/prompt");
        string expected = git.Run(repository, "branch", "--show-current");

        // Act
        string head = Open(repository).ReadHead();

        // Assert
        await Assert.That(head).IsEqualTo(expected);
    }

    /// <summary>
    ///     Verifies that a detached head shows as <c>git rev-parse --short HEAD</c> prints it.
    /// </summary>
    [Test]
    public async Task ReadHead_Test_DetachedHead_MatchesGit()
    {
        // Arrange
        using var git = new GitCli();
        string repository = git.Init("detached");
        git.Run(repository, "checkout", "--quiet", "--detach", "HEAD~1");
        string expected = git.Run(repository, "rev-parse", "--short", "HEAD");

        // Act
        string head = Open(repository).ReadHead();

        // Assert
        await Assert.That(head).IsEqualTo(expected);
    }

    /// <summary>
    ///     Verifies that a worktree shows its own branch, as <c>git branch --show-current</c> prints it there.
    /// </summary>
    [Test]
    public async Task ReadHead_Test_Worktree_MatchesGit()
    {
        // Arrange
        using var git = new GitCli();
        string repository = git.Init("main");
        string worktree = Path.Join(git.Root, "worktree");
        git.Run(repository, "worktree", "add", "--quiet", "-b", "feature", worktree);
        string expected = git.Run(worktree, "branch", "--show-current");

        // Act
        string head = Open(Path.Join(worktree, "nested")).ReadHead();

        // Assert
        await Assert.That(head).IsEqualTo(expected);
    }

    #endregion // ReadHead Tests

    #region ReadUserName Tests

    /// <summary>
    ///     Verifies that <c>user.name</c> reads as <c>git config user.name</c> prints it.
    /// </summary>
    [Test]
    public async Task ReadUserName_Test_RepositoryConfig_MatchesGit()
    {
        // Arrange
        using var git = new GitCli();
        string repository = git.Init("user");
        git.Run(repository, "config", "user.name", "Stefan \"The\" Greve");
        string expected = git.Run(repository, "config", "user.name");

        // Act
        string? userName = Open(repository).ReadUserName(git.Root, xdgConfigHome: null);

        // Assert
        await Assert.That(userName).IsEqualTo(expected);
    }

    #endregion // ReadUserName Tests

    #region Helpers

    private static string InitWithTags(GitCli git)
    {
        string repository = git.Init("tags");
        git.Run(repository, "tag", "v2.0.0");
        git.Run(repository, "tag", "-a", "v1.10.0", "-m", "annotated");
        git.Run(repository, "tag", "-a", "v1.9.0", "-m", "annotated");
        git.Run(repository, "tag", "zeta");

        return repository;
    }

    private static GitRepository Open(string path)
    {
        Directory.CreateDirectory(path);

        return GitRepository.Discover(path) ?? throw new DirectoryNotFoundException($"No repository at {path}.");
    }

    private static string FirstLine(string text) =>
        text.Split('\n', StringSplitOptions.TrimEntries)[0];

    #endregion
}
