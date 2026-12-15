using System.IO;
using System.Threading.Tasks;

using PowerPrompt.Cli;

namespace PowerPrompt.Tests.Cli;

/// <summary>
///     Unit tests for the <see cref="PromptContext"/> class.
/// </summary>
[Category(Categories.Internal)]
public class PromptContextTests
{
    #region SupportsColors Tests

    /// <summary>
    ///     Verifies that the prompt colors by default, and that <c>NO_COLOR</c> with any value, <c>0</c> included,
    ///     and a dumb terminal switch the colors off.
    /// </summary>
    [Test]
    [Arguments(null, null, true)]
    [Arguments(null, "xterm-256color", true)]
    [Arguments("", null, true)]
    [Arguments("1", null, false)]
    [Arguments("0", null, false)]
    [Arguments(null, "dumb", false)]
    public async Task SupportsColors_Test_Environment_DecidesTheColors(string? noColor, string? term, bool expected)
    {
        // Act
        bool colors = PromptContext.SupportsColors(noColor, term);

        // Assert
        await Assert.That(colors).IsEqualTo(expected);
    }

    #endregion // SupportsColors Tests

    #region VirtualEnvironmentName Tests

    /// <summary>
    ///     Verifies that the name of a virtual environment is the last segment of its directory, with or without a
    ///     trailing separator.
    /// </summary>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task VirtualEnvironmentName_Test_Directory_ReturnsTheLastSegment(bool trailingSeparator)
    {
        // Arrange
        string directory = Path.Join(Path.GetTempPath(), "project", "venv") + (trailingSeparator ? Path.DirectorySeparatorChar : string.Empty);

        // Act
        string? name = PromptContext.VirtualEnvironmentName(directory);

        // Assert
        await Assert.That(name).IsEqualTo("venv");
    }

    /// <summary>
    ///     Verifies that an unset or empty <c>VIRTUAL_ENV</c> means that no virtual environment is active.
    /// </summary>
    [Test]
    [Arguments(null)]
    [Arguments("")]
    public async Task VirtualEnvironmentName_Test_NoDirectory_ReturnsNull(string? directory)
    {
        // Act
        string? name = PromptContext.VirtualEnvironmentName(directory);

        // Assert
        await Assert.That(name).IsNull();
    }

    #endregion // VirtualEnvironmentName Tests
}
