using System;
using System.CommandLine;
using System.Linq;
using System.Threading.Tasks;

using PowerPrompt.Cli;

namespace PowerPrompt.Tests.Cli;

/// <summary>
///     Unit tests for the <see cref="PromptOptions"/> class.
/// </summary>
[Category(Categories.Internal)]
public class PromptOptionsTests
{
    #region Binding Tests

    /// <summary>
    ///     Verifies that a command line without options binds the current directory, the top level, no duration and
    ///     no Git user name.
    /// </summary>
    [Test]
    public async Task CreateCommand_Test_NoOptions_BindsTheDefaults()
    {
        // Act
        PromptOptions? options = Bind([]);

        // Assert
        await Assert.That(options).IsEqualTo(new PromptOptions(Environment.CurrentDirectory, 0, null, GitUser: false, Timestamp: false, Battery: false));
    }

    /// <summary>
    ///     Verifies that every option binds its value.
    /// </summary>
    [Test]
    public async Task CreateCommand_Test_AllOptions_BindTheirValues()
    {
        // Act
        PromptOptions? options = Bind(["--path", "repos", "--repository", "C:/repos", "--nested", "2", "--duration-ms", "1234", "--git-user", "--timestamp", "--battery"]);

        // Assert
        await Assert.That(options).IsEqualTo(new PromptOptions("repos", 2, 1234, GitUser: true, Timestamp: true, Battery: true) { Repository = "C:/repos" });
    }

    #endregion // Binding Tests

    #region Validation Tests

    /// <summary>
    ///     Verifies that a negative nested level or duration is rejected with the name of its option.
    /// </summary>
    [Test]
    [Arguments("--nested=-1", "--nested must not be negative.")]
    [Arguments("--duration-ms=-5", "--duration-ms must not be negative.")]
    public async Task CreateCommand_Test_NegativeValue_IsRejected(string argument, string message)
    {
        // Arrange
        RootCommand command = PromptOptions.CreateCommand(static _ => 0);

        // Act
        ParseResult result = command.Parse([argument]);

        // Assert
        await Assert.That(result.Errors.Select(static error => error.Message)).Contains(message);
    }

    /// <summary>
    ///     Verifies that a value of the wrong type and an unknown option are rejected at parse time.
    /// </summary>
    [Test]
    [Arguments("--nested two")]
    [Arguments("--duration-ms 1.5")]
    [Arguments("--unknown")]
    public async Task CreateCommand_Test_InvalidCommandLine_IsRejected(string commandLine)
    {
        // Arrange
        RootCommand command = PromptOptions.CreateCommand(static _ => 0);

        // Act
        ParseResult result = command.Parse(commandLine.Split(' '));

        // Assert
        await Assert.That(result.Errors).IsNotEmpty();
    }

    #endregion // Validation Tests

    #region Helpers

    private static PromptOptions? Bind(string[] args)
    {
        PromptOptions? bound = null;

        RootCommand command = PromptOptions.CreateCommand(options =>
        {
            bound = options;
            return 0;
        });

        _ = command.Parse(args).Invoke();

        return bound;
    }

    #endregion
}
