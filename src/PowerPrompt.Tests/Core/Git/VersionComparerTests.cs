using System.Threading.Tasks;

using PowerPrompt.Core.Git;

namespace PowerPrompt.Tests.Core.Git;

/// <summary>
///     Unit tests for the <see cref="VersionComparer"/> class.
/// </summary>
[Category(Categories.Internal)]
public class VersionComparerTests
{
    #region Compare Tests

    /// <summary>
    ///     Verifies that runs of digits compare as numbers, and that runs with leading zeros order as the manual page of
    ///     <c>strverscmp</c> lists them: <c>000 &lt; 00 &lt; 01 &lt; 010 &lt; 09 &lt; 0 &lt; 1 &lt; 9 &lt; 10</c>.
    /// </summary>
    [Test]
    [Arguments("v1.9.0", "v1.10.0")]
    [Arguments("v1.0.0", "v2.0.0")]
    [Arguments("v2.0.0", "zeta")]
    [Arguments("1.2", "1.10")]
    [Arguments("000", "00")]
    [Arguments("00", "01")]
    [Arguments("01", "010")]
    [Arguments("010", "09")]
    [Arguments("09", "0")]
    [Arguments("0", "1")]
    [Arguments("9", "10")]
    public async Task Compare_Test_OrderedPair_SortsTheFirstBeforeTheSecond(string first, string second)
    {
        // Act
        int forward = VersionComparer.Instance.Compare(first, second);
        int backward = VersionComparer.Instance.Compare(second, first);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(forward).IsNegative();
            await Assert.That(backward).IsPositive();
        }
    }

    /// <summary>
    ///     Verifies that equal names compare as equal.
    /// </summary>
    [Test]
    public async Task Compare_Test_EqualNames_ReturnsZero()
    {
        // Act
        int order = VersionComparer.Instance.Compare("v1.0.0", "v1.0.0");

        // Assert
        await Assert.That(order).IsZero();
    }

    #endregion // Compare Tests
}
