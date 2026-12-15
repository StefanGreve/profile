namespace PowerPrompt.Tests;

/// <summary>
///     Provides the category names the tests are filtered by.
/// </summary>
public static class Categories
{
    /// <summary>
    ///     Category for tests that run the git CLI against repositories they create, and compare the tool with it.
    /// </summary>
    public const string Integration = "integration";

    /// <summary>
    ///     Category for tests that verify the tool's own logic in isolation, against fixtures in memory or in a
    ///     temporary directory.
    /// </summary>
    public const string Internal = "internal";

    /// <summary>
    ///     Category for tests that pin a bug of the prompt that <c>profile.ps1</c> rendered itself, so that it cannot
    ///     return unnoticed.
    /// </summary>
    public const string Regression = "regression";
}
