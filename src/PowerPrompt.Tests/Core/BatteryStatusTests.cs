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
    ///     Verifies that Windows reports a charge only on battery power or while the battery is charging, with a
    ///     battery, and with a known charge.
    /// </summary>
    [Test]
    [Arguments((byte)0, (byte)0, (byte)85, 85)]
    [Arguments((byte)0, (byte)8, (byte)40, 40)]
    [Arguments((byte)1, (byte)8, (byte)60, 60)]
    [Arguments((byte)1, (byte)9, (byte)90, 90)]
    [Arguments((byte)255, (byte)8, (byte)70, 70)]
    [Arguments((byte)1, (byte)0, (byte)85, null)]
    [Arguments((byte)1, (byte)1, (byte)100, null)]
    [Arguments((byte)255, (byte)0, (byte)85, null)]
    [Arguments((byte)0, (byte)128, (byte)0, null)]
    [Arguments((byte)1, (byte)136, (byte)50, null)]
    [Arguments((byte)0, (byte)255, (byte)85, null)]
    [Arguments((byte)1, (byte)255, (byte)85, null)]
    [Arguments((byte)0, (byte)0, (byte)255, null)]
    [Arguments((byte)1, (byte)8, (byte)255, null)]
    public async Task FromPowerStatus_Test_Status_ReportsTheChargeOnBatteryPowerOrWhileCharging(byte acLineStatus, byte batteryFlag, byte batteryLifePercent, int? expected)
    {
        // Act
        int? percent = BatteryStatus.FromPowerStatus(acLineStatus, batteryFlag, batteryLifePercent);

        // Assert
        await Assert.That(percent).IsEqualTo(expected);
    }

    #endregion // FromPowerStatus Tests

    #region FromPowerSource Tests

    /// <summary>
    ///     Verifies that macOS reports a charge only on battery power or while the battery is charging, as the share
    ///     of the current in the maximum capacity, whatever their unit.
    /// </summary>
    [Test]
    [Arguments(true, false, 85, 100, 85)]
    [Arguments(false, true, 60, 100, 60)]
    [Arguments(true, true, 60, 100, 60)]
    [Arguments(true, false, 4000, 5000, 80)]
    [Arguments(true, false, 2, 3, 67)]
    [Arguments(false, false, 100, 100, null)]
    [Arguments(false, false, 60, 100, null)]
    [Arguments(true, false, 50, 0, null)]
    public async Task FromPowerSource_Test_Source_ReportsTheChargeOnBatteryPowerOrWhileCharging(bool onBattery, bool charging, int currentCapacity, int maxCapacity, int? expected)
    {
        // Act
        int? percent = BatteryStatus.FromPowerSource(onBattery, charging, currentCapacity, maxCapacity);

        // Assert
        await Assert.That(percent).IsEqualTo(expected);
    }

    #endregion // FromPowerSource Tests
}
