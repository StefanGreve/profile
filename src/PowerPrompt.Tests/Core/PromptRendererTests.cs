using System;
using System.IO;
using System.Threading.Tasks;

using PowerPrompt.Cli;
using PowerPrompt.Core;
using PowerPrompt.Core.Git;

namespace PowerPrompt.Tests.Core;

/// <summary>
///     Unit tests for the <see cref="PromptRenderer"/> class.
/// </summary>
[Category(Categories.Internal)]
public class PromptRendererTests
{
    private static readonly string Directory = Path.Combine(Path.GetTempPath(), "profile");

    private static readonly PromptContext User = new PromptContext("user", "host", IsPrivileged: false, UseColors: true)
    {
        LocalTime = new DateTimeOffset(2026, 12, 12, 8, 9, 10, TimeSpan.FromHours(1)),
    };

    #region Render Tests

    /// <summary>
    ///     Verifies that the prompt carries the colors and the layout of the prompt that <c>profile.ps1</c>
    ///     rendered itself.
    /// </summary>
    [Test]
    public async Task Render_Test_WithDuration_MatchesTheFormerPrompt()
    {
        // Arrange
        var options = new PromptOptions(Directory, Nested: 0, DurationMs: 1234, GitUser: false, Timestamp: false, Battery: false);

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
        var options = new PromptOptions(Directory, Nested: 0, DurationMs: null, GitUser: false, Timestamp: false, Battery: false);

        // Act
        string prompt = PromptRenderer.Render(options, User, git: null);

        // Assert
        await Assert.That(prompt).IsEqualTo("[\e[96muser\e[37m@host \e[32mprofile\e[37m]" + Environment.NewLine + "> ");
    }

    /// <summary>
    ///     Verifies that a context without colors renders every segment without any color sequence.
    /// </summary>
    [Test]
    public async Task Render_Test_WithoutColors_LeavesTheSequencesOut()
    {
        // Arrange
        var options = new PromptOptions(Directory, Nested: 0, DurationMs: 1234, GitUser: true, Timestamp: true, Battery: true);
        PromptContext context = User with { UseColors = false, BatteryPercent = 85, VirtualEnvironment = "venv" };

        // Act
        string prompt = PromptRenderer.Render(options, context, new GitSegment("master", "StefanGreve"));

        // Assert
        string expected = "[user@host profile] [85%] (00:00:01:234) (08:09:10) (StefanGreve@master) (venv)"
            + Environment.NewLine
            + "> ";

        await Assert.That(prompt).IsEqualTo(expected);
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
        var options = new PromptOptions(Directory, nested, DurationMs: null, GitUser: false, Timestamp: false, Battery: false);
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
        var options = new PromptOptions(Directory, Nested: 0, DurationMs: null, gitUser, Timestamp: false, Battery: false);

        // Act
        string prompt = PromptRenderer.Render(options, User, new GitSegment("master", userName));

        // Assert
        await Assert.That(prompt).IsEqualTo("[\e[96muser\e[37m@host \e[32mprofile\e[37m]" + segment + Environment.NewLine + "> ");
    }

    #endregion // Git Segment Tests

    #region Optional Segment Tests

    /// <summary>
    ///     Verifies that the battery sits between the directory and the duration, in the color of its band, as in the
    ///     prompt that <c>profile.ps1</c> rendered itself.
    /// </summary>
    [Test]
    [Arguments(85, "\e[32m")]
    [Arguments(45, "\e[33m")]
    [Arguments(12, "\e[31m")]
    public async Task Render_Test_Battery_MatchesTheFormerPrompt(int percent, string color)
    {
        // Arrange
        var options = new PromptOptions(Directory, Nested: 0, DurationMs: 0, GitUser: false, Timestamp: false, Battery: true);
        PromptContext context = User with { BatteryPercent = percent };

        // Act
        string prompt = PromptRenderer.Render(options, context, git: null);

        // Assert
        string expected = $"[\e[96muser\e[37m@host \e[32mprofile\e[37m] \e[37m[{color}{percent}%\e[37m] \e[33m(00:00:00:000)\e[37m"
            + Environment.NewLine
            + "> ";

        await Assert.That(prompt).IsEqualTo(expected);
    }

    /// <summary>
    ///     Verifies that the timestamp follows the duration in bright black, as in the prompt that
    ///     <c>profile.ps1</c> rendered itself.
    /// </summary>
    [Test]
    public async Task Render_Test_Timestamp_MatchesTheFormerPrompt()
    {
        // Arrange
        var options = new PromptOptions(Directory, Nested: 0, DurationMs: 0, GitUser: false, Timestamp: true, Battery: false);

        // Act
        string prompt = PromptRenderer.Render(options, User, git: null);

        // Assert
        string expected = "[\e[96muser\e[37m@host \e[32mprofile\e[37m] \e[33m(00:00:00:000)\e[37m \e[90m(08:09:10)\e[37m"
            + Environment.NewLine
            + "> ";

        await Assert.That(prompt).IsEqualTo(expected);
    }

    /// <summary>
    ///     Verifies that the virtual environment follows the Git segment as <c> (name)</c> in magenta.
    /// </summary>
    [Test]
    public async Task Render_Test_VirtualEnvironment_FollowsTheGitSegment()
    {
        // Arrange
        var options = new PromptOptions(Directory, Nested: 0, DurationMs: null, GitUser: false, Timestamp: false, Battery: false);
        PromptContext context = User with { VirtualEnvironment = "venv" };

        // Act
        string prompt = PromptRenderer.Render(options, context, new GitSegment("master", null));

        // Assert
        await Assert.That(prompt).Contains("master)\e[37m \e[35m(venv)\e[37m" + Environment.NewLine);
    }

    #endregion // Optional Segment Tests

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
