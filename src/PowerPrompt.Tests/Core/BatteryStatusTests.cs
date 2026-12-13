using System.Threading.Tasks;

using PowerPrompt.Core;

namespace PowerPrompt.Tests.Core;

/// <summary>
///     Unit tests for the <see cref="BatteryStatus"/> class.
/// </summary>
[Category(Categories.Internal)]
public class BatteryStatusTests
{
    #region ChargeColor Tests

    /// <summary>
    ///     Verifies the color bands of the prompt that <c>profile.ps1</c> rendered itself: green from 70, yellow from
    ///     30, red below, and white outside 0 to 100.
    /// </summary>
    [Test]
    [Arguments(100, "\e[32m")]
    [Arguments(70, "\e[32m")]
    [Arguments(69, "\e[33m")]
    [Arguments(30, "\e[33m")]
    [Arguments(29, "\e[31m")]
    [Arguments(0, "\e[31m")]
    [Arguments(101, "\e[37m")]
    [Arguments(-1, "\e[37m")]
    public async Task ChargeColor_Test_Percent_PicksTheColorOfItsBand(int percent, string color)
    {
        // Act
        string code = BatteryStatus.ChargeColor(percent);

        // Assert
        await Assert.That(code).IsEqualTo(color);
    }

    #endregion // ChargeColor Tests

    #region FromPowerStatus Tests

    /// <summary>
    ///     Verifies that Windows reports a charge only on battery power, with a battery, and with a known charge.
    /// </summary>
    [Test]
    [Arguments((byte)0, (byte)0, (byte)85, 85)]
    [Arguments((byte)0, (byte)8, (byte)40, 40)]
    [Arguments((byte)1, (byte)0, (byte)85, null)]
    [Arguments((byte)255, (byte)0, (byte)85, null)]
    [Arguments((byte)0, (byte)128, (byte)0, null)]
    [Arguments((byte)0, (byte)255, (byte)85, null)]
    [Arguments((byte)0, (byte)0, (byte)255, null)]
    public async Task FromPowerStatus_Test_Status_ReportsTheChargeOnBatteryPower(byte acLineStatus, byte batteryFlag, byte batteryLifePercent, int? expected)
    {
        // Act
        int? percent = BatteryStatus.FromPowerStatus(acLineStatus, batteryFlag, batteryLifePercent);

        // Assert
        await Assert.That(percent).IsEqualTo(expected);
    }

    #endregion // FromPowerStatus Tests
}
