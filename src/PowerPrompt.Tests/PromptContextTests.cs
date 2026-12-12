using System.Threading.Tasks;

namespace PowerPrompt.Tests;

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
}
