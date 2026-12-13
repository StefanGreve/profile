using System.IO;
using System.Threading.Tasks;

using PowerPrompt.Core.Git;
using PowerPrompt.Tests.Fixtures;

namespace PowerPrompt.Tests.Core.Git;

/// <summary>
///     Unit tests for the <see cref="GitConfig"/> class.
/// </summary>
[Category(Categories.Internal)]
public class GitConfigTests
{
    #region ReadValue Tests

    /// <summary>
    ///     Verifies that values are read as <c>git config</c> reads them: quotes, escapes and comments, case-insensitive
    ///     sections and keys, the last of several values, and no match in a subsection.
    /// </summary>
    [Test]
    [Arguments("[user]\n\tname = Stefan\n", "Stefan")]
    [Arguments("[user]\n\tname = \"Stefan Greve\"\n", "Stefan Greve")]
    [Arguments("[user]\n\tname = Stefan # comment\n", "Stefan")]
    [Arguments("[user]\n\tname = \"Stefan # no comment\"\n", "Stefan # no comment")]
    [Arguments("[user]\n\tname = Ste\\\"fan\n", "Ste\"fan")]
    [Arguments("[user]\n\tname = \"  padded  \"\n", "  padded  ")]
    [Arguments("[User]\n\tName = Stefan\n", "Stefan")]
    [Arguments("[user] name = Inline\n", "Inline")]
    [Arguments("[user]\n\tname = First\n[user]\n\tname = Second\n", "Second")]
    [Arguments("[user \"work\"]\n\tname = Work\n", null)]
    [Arguments("[core]\n\tname = Core\n[user]\n\temail = user@example.invalid\n", null)]
    public async Task ReadValue_Test_Config_ReadsTheValueAsGitDoes(string config, string? expected)
    {
        // Arrange
        using GitFixture fixture = GitFixture.Create().WithFile("config", config);

        // Act
        string? value = GitConfig.ReadValue(Path.Join(fixture.Root, "config"), "user", "name");

        // Assert
        await Assert.That(value).IsEqualTo(expected);
    }

    /// <summary>
    ///     Verifies that a missing file sets no value.
    /// </summary>
    [Test]
    public async Task ReadValue_Test_MissingFile_ReturnsNull()
    {
        // Arrange
        using var fixture = GitFixture.Create();

        // Act
        string? value = GitConfig.ReadValue(Path.Join(fixture.Root, "config"), "user", "name");

        // Assert
        await Assert.That(value).IsNull();
    }

    #endregion // ReadValue Tests
}
