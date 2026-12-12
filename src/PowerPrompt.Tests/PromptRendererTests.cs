using System;
using System.IO;
using System.Threading.Tasks;

using PowerPrompt.Git;

namespace PowerPrompt.Tests;

/// <summary>
///     Unit tests for the <see cref="PromptRenderer"/> class.
/// </summary>
[Category(Categories.Internal)]
public class PromptRendererTests
{
    private static readonly string Directory = Path.Combine(Path.GetTempPath(), "profile");

    private static readonly PromptContext User = new PromptContext("user", "host", IsPrivileged: false, UseColors: true);

    #region Render Tests

    /// <summary>
    ///     Verifies that the prompt carries the colors and the layout of the prompt that <c>profile.ps1</c>
    ///     rendered itself.
    /// </summary>
    [Test]
    public async Task Render_Test_WithDuration_MatchesTheFormerPrompt()
    {
        // Arrange
        var options = new PromptOptions(Directory, Nested: 0, DurationMs: 1234, GitUser: false);

        // Act
        string prompt = PromptRenderer.Render(options, User, git: null);

        // Assert
        string expected = "[\e[96muser\e[37m@host \e[32mprofile\e[37m] \e[33m(00:00:01:234)\e[37m"
            + Environment.NewLine
            + "> ";

        await Assert.That(prompt).IsEqualTo(expected);
    }

    /// <summary>
    ///     Verifies that the prompt leaves the duration out when the caller passes none.
    /// </summary>
    [Test]
    public async Task Render_Test_WithoutDuration_LeavesTheSegmentOut()
    {
        // Arrange
        var options = new PromptOptions(Directory, Nested: 0, DurationMs: null, GitUser: false);

        // Act
        string prompt = PromptRenderer.Render(options, User, git: null);

        // Assert
        await Assert.That(prompt).IsEqualTo("[\e[96muser\e[37m@host \e[32mprofile\e[37m]" + Environment.NewLine + "> ");
    }

    /// <summary>
    ///     Verifies that a context without colors renders the same text without any color sequence.
    /// </summary>
    [Test]
    public async Task Render_Test_WithoutColors_LeavesTheSequencesOut()
    {
        // Arrange
        var options = new PromptOptions(Directory, Nested: 0, DurationMs: 1234, GitUser: true);
        PromptContext context = User with { UseColors = false };

        // Act
        string prompt = PromptRenderer.Render(options, context, new GitSegment("master", "StefanGreve"));

        // Assert
        await Assert.That(prompt).IsEqualTo("[user@host profile] (00:00:01:234) (StefanGreve@master)" + Environment.NewLine + "> ");
    }

    /// <summary>
    ///     Verifies that the marker repeats once per nested prompt level and turns into <c>#</c> for an elevated
    ///     process.
    /// </summary>
    [Test]
    [Arguments(0, false, "> ")]
    [Arguments(2, false, ">>> ")]
    [Arguments(0, true, "# ")]
    [Arguments(1, true, "## ")]
    public async Task Render_Test_Marker_FollowsNestingAndElevation(int nested, bool isPrivileged, string marker)
    {
        // Arrange
        var options = new PromptOptions(Directory, nested, DurationMs: null, GitUser: false);
        PromptContext context = User with { IsPrivileged = isPrivileged };

        // Act
        string prompt = PromptRenderer.Render(options, context, git: null);

        // Assert
        await Assert.That(prompt).EndsWith(Environment.NewLine + marker);
    }

    #endregion // Render Tests

    #region Git Segment Tests

    /// <summary>
    ///     Verifies that the Git segment carries the colors of the <c>[string]::Format</c> call in <c>profile.ps1</c>,
    ///     and that it keeps every color sequence when the user name is left out, as that call did.
    /// </summary>
    [Test]
    [Arguments(true, "StefanGreve", " \e[34m(\e[36mStefanGreve\e[34m\e[94m@\e[34mmaster)\e[37m")]
    [Arguments(true, null, " \e[34m(\e[36m\e[34m\e[94m@\e[34mmaster)\e[37m")]
    [Arguments(false, "StefanGreve", " \e[34m(\e[36m\e[34m\e[94m\e[34mmaster)\e[37m")]
    public async Task Render_Test_GitSegment_MatchesTheFormerPrompt(bool gitUser, string? userName, string segment)
    {
        // Arrange
        var options = new PromptOptions(Directory, Nested: 0, DurationMs: null, gitUser);

        // Act
        string prompt = PromptRenderer.Render(options, User, new GitSegment("master", userName));

        // Assert
        await Assert.That(prompt).IsEqualTo("[\e[96muser\e[37m@host \e[32mprofile\e[37m]" + segment + Environment.NewLine + "> ");
    }

    #endregion // Git Segment Tests

    #region FormatDuration Tests

    /// <summary>
    ///     Verifies that a duration shows hours, minutes, seconds and milliseconds, and drops whole days.
    /// </summary>
    [Test]
    [Arguments(0L, "00:00:00:000")]
    [Arguments(3_723_004L, "01:02:03:004")]
    [Arguments(90_061_001L, "01:01:01:001")]
    public async Task FormatDuration_Test_Milliseconds_FormatsHoursToMilliseconds(long milliseconds, string expected)
    {
        // Act
        string duration = PromptRenderer.FormatDuration(milliseconds);

        // Assert
        await Assert.That(duration).IsEqualTo(expected);
    }

    #endregion // FormatDuration Tests
}
