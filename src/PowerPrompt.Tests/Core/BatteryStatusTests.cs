using System.IO;
using System.Threading.Tasks;

using PowerPrompt.Core;
using PowerPrompt.Tests.Fixtures;

using TUnit.Core.Enums;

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
    ///     Verifies that a power source reports a charge only on battery power or while the battery is charging, as
    ///     the share of the current in the maximum capacity, whatever their unit.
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

    #region ReadPowerSupplyClass Tests

    /// <summary>
    ///     Verifies that Linux reports the charge of a battery only while it discharges or charges, and not while it
    ///     is full, idle on AC power, or in an unknown state.
    /// </summary>
    [Test]
    [Arguments("Discharging", 75)]
    [Arguments("Charging", 75)]
    [Arguments("Full", null)]
    [Arguments("Not charging", null)]
    [Arguments("Unknown", null)]
    public async Task ReadPowerSupplyClass_Test_Status_ReportsTheChargeWhileDischargingOrCharging(string status, int? expected)
    {
        // Arrange
        using PowerSupplyFixture fixture = PowerSupplyFixture.Create()
            .WithSupply("AC", ("type", "Mains"), ("online", "0"))
            .WithSupply("BAT0", ("type", "Battery"), ("present", "1"), ("status", status), ("energy_now", "36000000"), ("energy_full", "48000000"), ("capacity", "75"));

        // Act
        int? percent = BatteryStatus.ReadPowerSupplyClass(fixture.ClassDirectory);

        // Assert
        await Assert.That(percent).IsEqualTo(expected);
    }

    /// <summary>
    ///     Verifies that the capacity of a battery comes from its energy, then from its charge, and last from its
    ///     charge in percent, and that a capacity of zero when full counts as missing.
    /// </summary>
    [Test]
    [Arguments("36000000", "48000000", "3000000", "5000000", "42", 75)]
    [Arguments(null, null, "3000000", "5000000", "42", 60)]
    [Arguments("36000000", "0", "3000000", "5000000", "42", 60)]
    [Arguments(null, null, null, null, "42", 42)]
    [Arguments(null, "48000000", null, "5000000", "42", 42)]
    [Arguments(null, null, null, null, null, null)]
    public async Task ReadPowerSupplyClass_Test_Capacity_PrefersEnergyThenChargeThenPercent(string? energyNow, string? energyFull, string? chargeNow, string? chargeFull, string? capacity, int? expected)
    {
        // Arrange
        using PowerSupplyFixture fixture = PowerSupplyFixture.Create()
            .WithSupply("BAT0", ("type", "Battery"), ("status", "Discharging"), ("energy_now", energyNow), ("energy_full", energyFull), ("charge_now", chargeNow), ("charge_full", chargeFull), ("capacity", capacity));

        // Act
        int? percent = BatteryStatus.ReadPowerSupplyClass(fixture.ClassDirectory);

        // Assert
        await Assert.That(percent).IsEqualTo(expected);
    }

    /// <summary>
    ///     Verifies that two batteries show one charge, each weighted by its capacity when full, so that a full small
    ///     battery and an almost empty large one show 32 instead of their mean of 55 percent, and that the charge
    ///     shows while one battery discharges and the other is idle.
    /// </summary>
    [Test]
    public async Task ReadPowerSupplyClass_Test_TwoBatteries_WeightsEachByItsCapacityWhenFull()
    {
        // Arrange
        using PowerSupplyFixture fixture = PowerSupplyFixture.Create()
            .WithSupply("BAT0", ("type", "Battery"), ("status", "Unknown"), ("energy_now", "23000000"), ("energy_full", "23000000"))
            .WithSupply("BAT1", ("type", "Battery"), ("status", "Discharging"), ("energy_now", "7200000"), ("energy_full", "72000000"));

        // Act
        int? percent = BatteryStatus.ReadPowerSupplyClass(fixture.ClassDirectory);

        // Assert
        await Assert.That(percent).IsEqualTo(32);
    }

    /// <summary>
    ///     Verifies that the battery of a peripheral, which reports the <c>Device</c> scope, and an absent battery
    ///     neither add to the charge nor show it while they discharge.
    /// </summary>
    [Test]
    [Arguments("Discharging", 75)]
    [Arguments("Full", null)]
    public async Task ReadPowerSupplyClass_Test_PeripheralAndAbsentBatteries_AreSkipped(string status, int? expected)
    {
        // Arrange
        using PowerSupplyFixture fixture = PowerSupplyFixture.Create()
            .WithSupply("BAT0", ("type", "Battery"), ("scope", "System"), ("status", status), ("energy_now", "36000000"), ("energy_full", "48000000"))
            .WithSupply("BAT1", ("type", "Battery"), ("present", "0"), ("status", "Discharging"), ("capacity", "10"))
            .WithSupply("hidpp_battery_0", ("type", "Battery"), ("scope", "Device"), ("status", "Discharging"), ("capacity", "10"));

        // Act
        int? percent = BatteryStatus.ReadPowerSupplyClass(fixture.ClassDirectory);

        // Assert
        await Assert.That(percent).IsEqualTo(expected);
    }

    /// <summary>
    ///     Verifies that a device whose power supplies include no battery, such as a desktop, reports no charge.
    /// </summary>
    [Test]
    public async Task ReadPowerSupplyClass_Test_NoBattery_ReturnsNull()
    {
        // Arrange
        using PowerSupplyFixture fixture = PowerSupplyFixture.Create()
            .WithSupply("AC", ("type", "Mains"), ("online", "1"))
            .WithSupply("usb", ("type", "USB"), ("online", "0"));

        // Act
        int? percent = BatteryStatus.ReadPowerSupplyClass(fixture.ClassDirectory);

        // Assert
        await Assert.That(percent).IsNull();
    }

    /// <summary>
    ///     Verifies that a system without the power supply class, such as a container without sysfs, reports no
    ///     charge.
    /// </summary>
    [Test]
    public async Task ReadPowerSupplyClass_Test_MissingDirectory_ReturnsNull()
    {
        // Arrange
        using var fixture = PowerSupplyFixture.Create();

        // Act
        int? percent = BatteryStatus.ReadPowerSupplyClass(Path.Join(fixture.Root, "missing"));

        // Assert
        await Assert.That(percent).IsNull();
    }

    /// <summary>
    ///     Verifies that a battery is found through the symbolic link from the class directory to its device, as
    ///     sysfs lists the power supplies.
    /// </summary>
    [Test]
    [ExcludeOn(OS.Windows)]
    public async Task ReadPowerSupplyClass_Test_LinkedSupply_ReportsTheCharge()
    {
        // Arrange
        using PowerSupplyFixture fixture = PowerSupplyFixture.Create()
            .WithLinkedSupply("BAT0", ("type", "Battery"), ("status", "Discharging"), ("energy_now", "36000000"), ("energy_full", "48000000"));

        // Act
        int? percent = BatteryStatus.ReadPowerSupplyClass(fixture.ClassDirectory);

        // Assert
        await Assert.That(percent).IsEqualTo(75);
    }

    #endregion // ReadPowerSupplyClass Tests
}
