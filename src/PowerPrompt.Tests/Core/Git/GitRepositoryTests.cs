using System;
using System.IO;
using System.Threading.Tasks;

using PowerPrompt.Core.Git;
using PowerPrompt.Tests.Fixtures;

namespace PowerPrompt.Tests.Core.Git;

/// <summary>
///     Unit tests for the <see cref="GitRepository"/> class, against repositories that a <see cref="GitFixture"/>
///     writes without git.
/// </summary>
[Category(Categories.Internal)]
public class GitRepositoryTests
{
    private const string Commit = "1111111111111111111111111111111111111111";

    private const string OtherCommit = "2222222222222222222222222222222222222222";

    private const string TagName = "3333333333333333333333333333333333333333";

    private const string InnerTagName = "4444444444444444444444444444444444444444";

    private const int CommitType = 1;

    private const int TagType = 4;

    private const int OffsetDeltaType = 6;

    #region Branch Tests

    /// <summary>
    ///     Verifies that a checked-out branch other than the default branch shows its name.
    /// </summary>
    [Test]
    public async Task ReadHead_Test_Branch_ReturnsTheBranch()
    {
        // Arrange
        using GitFixture fixture = GitFixture.Create()
            .WithHead("ref: refs/heads/feature")
            .WithReference("refs/heads/feature", Commit);

        // Act
        string head = Open(fixture.WorkTree).ReadHead();

        // Assert
        await Assert.That(head).IsEqualTo("feature");
    }

    /// <summary>
    ///     Verifies that a detached head shows the first seven characters of its commit.
    /// </summary>
    [Test]
    public async Task ReadHead_Test_DetachedHead_ReturnsTheAbbreviatedCommit()
    {
        // Arrange
        using GitFixture fixture = GitFixture.Create().WithHead(Commit);

        // Act
        string head = Open(fixture.WorkTree).ReadHead();

        // Assert
        await Assert.That(head).IsEqualTo("1111111");
    }

    /// <summary>
    ///     Verifies that a tag on the commit of a branch other than the default branch does not replace the branch.
    /// </summary>
    [Test]
    public async Task ReadHead_Test_OtherBranchWithTag_ReturnsTheBranch()
    {
        // Arrange
        using GitFixture fixture = GitFixture.Create()
            .WithHead("ref: refs/heads/feature")
            .WithReference("refs/heads/master", Commit)
            .WithReference("refs/heads/feature", Commit)
            .WithReference("refs/tags/v1.0.0", Commit);

        // Act
        string head = Open(fixture.WorkTree).ReadHead();

        // Assert
        await Assert.That(head).IsEqualTo("feature");
    }

    #endregion // Branch Tests

    #region Default Branch Tests

    /// <summary>
    ///     Verifies that a tag on the commit of the default branch, as <c>origin/HEAD</c> names it, replaces the branch.
    /// </summary>
    [Test]
    public async Task ReadHead_Test_DefaultBranchFromOriginHead_ReturnsTheTag()
    {
        // Arrange
        using GitFixture fixture = GitFixture.Create()
            .WithHead("ref: refs/heads/main")
            .WithReference("refs/heads/main", Commit)
            .WithReference("refs/remotes/origin/HEAD", "ref: refs/remotes/origin/main")
            .WithReference("refs/tags/v1.0.0", Commit);

        // Act
        string head = Open(fixture.WorkTree).ReadHead();

        // Assert
        await Assert.That(head).IsEqualTo("v1.0.0");
    }

    /// <summary>
    ///     Verifies that without <c>origin/HEAD</c> the default branch falls back to <c>master</c>, which the prompt
    ///     of <c>profile.ps1</c> never did, since <c>git rev-parse</c> printed <c>origin/HEAD</c> and skipped the
    ///     fallback.
    /// </summary>
    [Test]
    [Category(Categories.Regression)]
    public async Task ReadHead_Test_NoOriginHead_FallsBackToMaster()
    {
        // Arrange
        using GitFixture fixture = GitFixture.Create()
            .WithHead("ref: refs/heads/master")
            .WithReference("refs/heads/master", Commit)
            .WithReference("refs/tags/v1.0.0", Commit);

        // Act
        string head = Open(fixture.WorkTree).ReadHead();

        // Assert
        await Assert.That(head).IsEqualTo("v1.0.0");
    }

    /// <summary>
    ///     Verifies that of several tags on the commit the lowest version is shown, where the prompt of
    ///     <c>profile.ps1</c> rendered <c>System.Object[]</c>.
    /// </summary>
    [Test]
    [Category(Categories.Regression)]
    public async Task ReadHead_Test_SeveralTags_ReturnsTheLowestVersion()
    {
        // Arrange
        using GitFixture fixture = GitFixture.Create()
            .WithHead("ref: refs/heads/master")
            .WithReference("refs/heads/master", Commit)
            .WithReference("refs/tags/v1.10.0", Commit)
            .WithReference("refs/tags/v1.9.0", Commit)
            .WithReference("refs/tags/v2.0.0", Commit);

        // Act
        string head = Open(fixture.WorkTree).ReadHead();

        // Assert
        await Assert.That(head).IsEqualTo("v1.9.0");
    }

    #endregion // Default Branch Tests

    #region Packed Reference Tests

    /// <summary>
    ///     Verifies that the branch and a tag resolve from <c>packed-refs</c>, with the tag matched through its
    ///     peeled line.
    /// </summary>
    [Test]
    public async Task ReadHead_Test_PackedReferences_ResolveTheBranchAndThePeeledTag()
    {
        // Arrange
        using GitFixture fixture = GitFixture.Create()
            .WithHead("ref: refs/heads/master")
            .WithFile(
                Path.Join("repository", ".git", "packed-refs"),
                $"# pack-refs with: peeled fully-peeled sorted \n{Commit} refs/heads/master\n{TagName} refs/tags/v1.0.0\n^{Commit}\n");

        // Act
        string head = Open(fixture.WorkTree).ReadHead();

        // Assert
        await Assert.That(head).IsEqualTo("v1.0.0");
    }

    /// <summary>
    ///     Verifies that a <c>packed-refs</c> file without the peeled trait has its tags peeled from their objects.
    /// </summary>
    [Test]
    public async Task ReadHead_Test_PackedReferencesWithoutPeeledTrait_PeelsTheTagObject()
    {
        // Arrange
        using GitFixture fixture = GitFixture.Create()
            .WithHead("ref: refs/heads/master")
            .WithFile(Path.Join("repository", ".git", "packed-refs"), $"{Commit} refs/heads/master\n{TagName} refs/tags/v1.0.0\n")
            .WithLooseObject(TagName, "tag", TagBody(Commit));

        // Act
        string head = Open(fixture.WorkTree).ReadHead();

        // Assert
        await Assert.That(head).IsEqualTo("v1.0.0");
    }

    /// <summary>
    ///     Verifies that a loose tag shadows the packed tag of the same name.
    /// </summary>
    [Test]
    public async Task ReadHead_Test_LooseReference_ShadowsThePackedTag()
    {
        // Arrange
        using GitFixture fixture = GitFixture.Create()
            .WithHead("ref: refs/heads/master")
            .WithReference("refs/heads/master", Commit)
            .WithFile(Path.Join("repository", ".git", "packed-refs"), $"# pack-refs with: peeled \n{Commit} refs/tags/v1.0.0\n")
            .WithReference("refs/tags/v1.0.0", OtherCommit);

        // Act
        string head = Open(fixture.WorkTree).ReadHead();

        // Assert
        await Assert.That(head).IsEqualTo("master");
    }

    #endregion // Packed Reference Tests

    #region Tag Object Tests

    /// <summary>
    ///     Verifies that an annotated tag is peeled from its loose object.
    /// </summary>
    [Test]
    public async Task ReadHead_Test_LooseTagObject_IsPeeled()
    {
        // Arrange
        using GitFixture fixture = GitFixture.Create()
            .WithHead("ref: refs/heads/master")
            .WithReference("refs/heads/master", Commit)
            .WithReference("refs/tags/v1.0.0", TagName)
            .WithLooseObject(TagName, "tag", TagBody(Commit));

        // Act
        string head = Open(fixture.WorkTree).ReadHead();

        // Assert
        await Assert.That(head).IsEqualTo("v1.0.0");
    }

    /// <summary>
    ///     Verifies that a tag of a tag is peeled down to the commit.
    /// </summary>
    [Test]
    public async Task ReadHead_Test_NestedTagObjects_ArePeeledToTheCommit()
    {
        // Arrange
        using GitFixture fixture = GitFixture.Create()
            .WithHead("ref: refs/heads/master")
            .WithReference("refs/heads/master", Commit)
            .WithReference("refs/tags/v1.0.0", TagName)
            .WithLooseObject(TagName, "tag", TagBody(InnerTagName))
            .WithLooseObject(InnerTagName, "tag", TagBody(Commit));

        // Act
        string head = Open(fixture.WorkTree).ReadHead();

        // Assert
        await Assert.That(head).IsEqualTo("v1.0.0");
    }

    /// <summary>
    ///     Verifies that an annotated tag is peeled from a pack, through 32-bit offsets and through the table of
    ///     64-bit offsets.
    /// </summary>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReadHead_Test_PackedTagObject_IsPeeled(bool largeOffsets)
    {
        // Arrange
        using GitFixture fixture = GitFixture.Create()
            .WithHead("ref: refs/heads/master")
            .WithReference("refs/heads/master", Commit)
            .WithReference("refs/tags/v1.0.0", TagName)
            .WithPack(largeOffsets, (Commit, CommitType, "tree 0000000000000000000000000000000000000000\n"), (TagName, TagType, TagBody(Commit)));

        // Act
        string head = Open(fixture.WorkTree).ReadHead();

        // Assert
        await Assert.That(head).IsEqualTo("v1.0.0");
    }

    /// <summary>
    ///     Verifies that a deltified tag object counts as no match instead of failing.
    /// </summary>
    [Test]
    public async Task ReadHead_Test_DeltifiedTagObject_IsNoMatch()
    {
        // Arrange
        using GitFixture fixture = GitFixture.Create()
            .WithHead("ref: refs/heads/master")
            .WithReference("refs/heads/master", Commit)
            .WithReference("refs/tags/v1.0.0", TagName)
            .WithPack(largeOffsets: false, (TagName, OffsetDeltaType, "delta"));

        // Act
        string head = Open(fixture.WorkTree).ReadHead();

        // Assert
        await Assert.That(head).IsEqualTo("master");
    }

    #endregion // Tag Object Tests

    #region Worktree Tests

    /// <summary>
    ///     Verifies that a worktree reads its own head and the branches of the repository it belongs to, with an
    ///     absolute and a relative <c>gitdir</c> line.
    /// </summary>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ReadHead_Test_Worktree_ReadsItsOwnHead(bool absolute)
    {
        // Arrange
        using GitFixture fixture = GitFixture.Create()
            .WithHead("ref: refs/heads/master")
            .WithReference("refs/heads/master", Commit)
            .WithReference("refs/heads/feature", OtherCommit)
            .WithReference(Path.Join("worktrees", "feature", "HEAD"), "ref: refs/heads/feature")
            .WithReference(Path.Join("worktrees", "feature", "commondir"), "../..");

        string gitDirectory = absolute
            ? Path.Join(fixture.GitDirectory, "worktrees", "feature")
            : "../repository/.git/worktrees/feature";

        fixture.WithFile(Path.Join("feature", ".git"), $"gitdir: {gitDirectory}\n");

        // Act
        string head = Open(Path.Join(fixture.Root, "feature")).ReadHead();

        // Assert
        await Assert.That(head).IsEqualTo("feature");
    }

    #endregion // Worktree Tests

    #region ReadUserName Tests

    /// <summary>
    ///     Verifies that the repository configuration comes before the global one, which comes before the one in the
    ///     XDG configuration directory.
    /// </summary>
    [Test]
    [Arguments(true, true, true, "Local")]
    [Arguments(false, true, true, "Global")]
    [Arguments(false, false, true, "Xdg")]
    [Arguments(false, false, false, null)]
    public async Task ReadUserName_Test_Configurations_FollowGitsPrecedence(bool local, bool global, bool xdg, string? expected)
    {
        // Arrange
        using GitFixture fixture = GitFixture.Create().WithHead("ref: refs/heads/master");

        if (local)
        {
            fixture.WithFile(Path.Join("repository", ".git", "config"), "[user]\n\tname = Local\n");
        }

        if (global)
        {
            fixture.WithFile(Path.Join("home", ".gitconfig"), "[user]\n\tname = Global\n");
        }

        if (xdg)
        {
            fixture.WithFile(Path.Join("home", ".config", "git", "config"), "[user]\n\tname = Xdg\n");
        }

        // Act
        string? userName = Open(fixture.WorkTree).ReadUserName(Path.Join(fixture.Root, "home"), xdgConfigHome: null);

        // Assert
        await Assert.That(userName).IsEqualTo(expected);
    }

    /// <summary>
    ///     Verifies that <c>XDG_CONFIG_HOME</c> replaces <c>.config</c> in the home directory.
    /// </summary>
    [Test]
    public async Task ReadUserName_Test_XdgConfigHome_ReplacesTheDefaultDirectory()
    {
        // Arrange
        using GitFixture fixture = GitFixture.Create()
            .WithHead("ref: refs/heads/master")
            .WithFile(Path.Join("xdg", "git", "config"), "[user]\n\tname = Xdg\n");

        // Act
        string? userName = Open(fixture.WorkTree).ReadUserName(Path.Join(fixture.Root, "home"), Path.Join(fixture.Root, "xdg"));

        // Assert
        await Assert.That(userName).IsEqualTo("Xdg");
    }

    #endregion // ReadUserName Tests

    #region GitSegment Tests

    /// <summary>
    ///     Verifies that the segment carries the head, and no user name unless it is asked for.
    /// </summary>
    [Test]
    public async Task GitSegmentRead_Test_WorkTree_ReadsTheHead()
    {
        // Arrange
        using GitFixture fixture = GitFixture.Create()
            .WithHead("ref: refs/heads/feature")
            .WithReference("refs/heads/feature", Commit);

        // Act
        var segment = GitSegment.Read(fixture.WorkTree, withUserName: false);

        // Assert
        await Assert.That(segment).IsEqualTo(new GitSegment("feature", null));
    }

    /// <summary>
    ///     Verifies that a path that is not fully qualified, such as the path of a PowerShell provider, has no segment
    ///     instead of the segment of the repository around the working directory of the process.
    /// </summary>
    [Test]
    [Arguments(@"HKLM:\SOFTWARE")]
    [Arguments(@"Repo:\src")]
    [Arguments(@"Microsoft.PowerShell.Core\FileSystem::\\server\share\src")]
    [Arguments("src")]
    public async Task GitSegmentRead_Test_RelativePath_ReturnsNull(string path)
    {
        // Act
        var segment = GitSegment.Read(path, withUserName: false);

        // Assert
        await Assert.That(segment).IsNull();
    }

    /// <summary>
    ///     Verifies that a path the file system rejects has no segment instead of failing.
    /// </summary>
    [Test]
    public async Task GitSegmentRead_Test_InvalidPath_ReturnsNull()
    {
        // Arrange
        string path = Path.Join(Path.GetTempPath(), "repository\0name");

        // Act
        var segment = GitSegment.Read(path, withUserName: false);

        // Assert
        await Assert.That(segment).IsNull();
    }

    /// <summary>
    ///     Verifies that a pack index with a 64-bit offset beyond any file has no segment instead of failing.
    /// </summary>
    [Test]
    public async Task GitSegmentRead_Test_CorruptPackOffset_ReturnsNull()
    {
        // Arrange
        using GitFixture fixture = GitFixture.Create()
            .WithHead("ref: refs/heads/master")
            .WithReference("refs/heads/master", Commit)
            .WithReference("refs/tags/v1.0.0", TagName)
            .WithPack(largeOffsets: true, (Commit, CommitType, "tree 0000000000000000000000000000000000000000\n"), (TagName, TagType, TagBody(Commit)));

        string index = Path.Join(fixture.GitDirectory, "objects", "pack", "pack-fixture.idx");
        byte[] content = File.ReadAllBytes(index);
        content.AsSpan(content.Length - 40 - (2 * sizeof(ulong)), 2 * sizeof(ulong)).Fill(0xFF);
        File.WriteAllBytes(index, content);

        // Act
        var segment = GitSegment.Read(fixture.WorkTree, withUserName: false);

        // Assert
        await Assert.That(segment).IsNull();
    }

    #endregion // GitSegment Tests

    #region Helpers

    private static GitRepository Open(string path) =>
        GitRepository.Discover(path) ?? throw new DirectoryNotFoundException($"No repository at {path}.");

    private static string TagBody(string target) =>
        $"object {target}\ntype commit\ntag v1.0.0\ntagger Test User <test@example.invalid> 1764068400 +0100\n\nannotated\n";

    #endregion
}
