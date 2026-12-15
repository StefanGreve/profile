using System;
using System.Runtime.Versioning;

using PowerPrompt.Core.Internals.Terminal;
using PowerPrompt.Core.Interop;

namespace PowerPrompt.Core;

/// <summary>
///     Reads the charge of the battery from the operating system, and picks the color the prompt shows it in.
/// </summary>
/// <remarks>
///     Windows reads <c>GetSystemPowerStatus</c>, macOS reads the power sources of IOKit, and other systems report
///     no battery, as <c>Get-Battery</c> of PowerTools does.
/// </remarks>
internal static class BatteryStatus
{
    private const string BatteryPower = "Battery Power";
    private const string TypeKey = "Type";
    private const string InternalBattery = "InternalBattery";
    private const string CurrentCapacityKey = "Current Capacity";
    private const string MaxCapacityKey = "Max Capacity";
    private const string IsChargingKey = "Is Charging";

    /// <summary>
    ///     Reads the charge while the device runs on battery power or the battery is charging.
    /// </summary>
    /// <returns>
    ///     The charge in percent, or <see langword="null"/> on AC power without charging, without a battery, when the
    ///     system reports no charge, or on a system other than Windows and macOS.
    /// </returns>
    internal static int? ReadChargePercent()
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                return ReadWindows();
            }

            if (OperatingSystem.IsMacOS())
            {
                return ReadMacOS();
            }
        }
        catch (DllNotFoundException)
        {
            return null;
        }
        catch (EntryPointNotFoundException)
        {
            return null;
        }

        return null;
    }

    /// <summary>
    ///     Interprets the power status that Windows reports.
    /// </summary>
    /// <param name="acLineStatus">
    ///     The AC line status, <see cref="NativeMethods.AC_LINE_OFFLINE"/> on battery power.
    /// </param>
    /// <param name="batteryFlag">
    ///     The battery flags, with <see cref="NativeMethods.BATTERY_FLAG_CHARGING"/> while the battery is charging and
    ///     <see cref="NativeMethods.BATTERY_FLAG_NO_SYSTEM_BATTERY"/> for no battery.
    /// </param>
    /// <param name="batteryLifePercent">
    ///     The remaining charge, or 255 when unknown.
    /// </param>
    /// <returns>
    ///     The charge in percent on battery power or while the battery is charging, <see langword="null"/> otherwise.
    /// </returns>
    internal static int? FromPowerStatus(byte acLineStatus, byte batteryFlag, byte batteryLifePercent)
    {
        bool onBattery = acLineStatus == NativeMethods.AC_LINE_OFFLINE;
        bool charging = (batteryFlag & NativeMethods.BATTERY_FLAG_CHARGING) != 0;
        bool hasBattery = (batteryFlag & NativeMethods.BATTERY_FLAG_NO_SYSTEM_BATTERY) == 0;

        return (onBattery || charging) && hasBattery && batteryLifePercent <= 100 ? batteryLifePercent : null;
    }

    /// <summary>
    ///     Interprets the internal battery that macOS reports.
    /// </summary>
    /// <param name="onBattery">
    ///     Indicates whether the battery powers the device, as <c>IOPSGetProvidingPowerSourceType</c> reports it.
    /// </param>
    /// <param name="charging">
    ///     Indicates whether the battery is charging, from its <c>Is Charging</c> key.
    /// </param>
    /// <param name="currentCapacity">
    ///     The capacity left, from its <c>Current Capacity</c> key.
    /// </param>
    /// <param name="maxCapacity">
    ///     The capacity when full, in the same unit, from its <c>Max Capacity</c> key.
    /// </param>
    /// <returns>
    ///     The charge in percent on battery power or while the battery is charging, <see langword="null"/> otherwise.
    /// </returns>
    internal static int? FromPowerSource(bool onBattery, bool charging, int currentCapacity, int maxCapacity) =>
        (onBattery || charging) && maxCapacity > 0 ? (int)Math.Round(currentCapacity * 100.0 / maxCapacity) : null;

    /// <summary>
    ///     Picks the color of a charge, in the bands of the prompt that <c>profile.ps1</c> rendered itself.
    /// </summary>
    /// <param name="percent">
    ///     The charge in percent.
    /// </param>
    /// <returns>
    ///     Green from 70, yellow from 30, red below, and white outside 0 to 100.
    /// </returns>
    internal static string ChargeColor(int percent) =>
        percent switch
        {
            >= 70 and <= 100 => AnsiCodes.Green,
            >= 30 and < 70 => AnsiCodes.Yellow,
            >= 0 and < 30 => AnsiCodes.Red,
            _ => AnsiCodes.White,
        };

    #region Helpers

    [SupportedOSPlatform("windows")]
    private static int? ReadWindows() =>
        NativeMethods.GetSystemPowerStatus(out NativeMethods.SYSTEM_POWER_STATUS status)
            ? FromPowerStatus(status.ACLineStatus, status.BatteryFlag, status.BatteryLifePercent)
            : null;

    [SupportedOSPlatform("macos")]
    private static int? ReadMacOS()
    {
        nint snapshot = NativeMethods.IOPSCopyPowerSourcesInfo();

        if (snapshot == 0)
        {
            return null;
        }

        try
        {
            bool onBattery = StringEquals(NativeMethods.IOPSGetProvidingPowerSourceType(snapshot), BatteryPower);
            nint sources = NativeMethods.IOPSCopyPowerSourcesList(snapshot);

            if (sources == 0)
            {
                return null;
            }

            try
            {
                nint count = NativeMethods.CFArrayGetCount(sources);

                for (nint index = 0; index < count; index++)
                {
                    nint description = NativeMethods.IOPSGetPowerSourceDescription(
                        snapshot,
                        NativeMethods.CFArrayGetValueAtIndex(sources, index));

                    if (description != 0
                        && StringEquals(GetValue(description, TypeKey), InternalBattery)
                        && ReadInt32(description, CurrentCapacityKey) is int current
                        && ReadInt32(description, MaxCapacityKey) is int maximum and > 0)
                    {
                        return FromPowerSource(onBattery, ReadBoolean(description, IsChargingKey), current, maximum);
                    }
                }

                return null;
            }
            finally
            {
                NativeMethods.CFRelease(sources);
            }
        }
        finally
        {
            NativeMethods.CFRelease(snapshot);
        }
    }

    [SupportedOSPlatform("macos")]
    private static bool StringEquals(nint value, string expected)
    {
        if (value == 0)
        {
            return false;
        }

        nint other = NativeMethods.CFStringCreateWithCString(0, expected, NativeMethods.kCFStringEncodingUTF8);

        if (other == 0)
        {
            return false;
        }

        try
        {
            return NativeMethods.CFEqual(value, other);
        }
        finally
        {
            NativeMethods.CFRelease(other);
        }
    }

    [SupportedOSPlatform("macos")]
    private static nint GetValue(nint dictionary, string key)
    {
        nint name = NativeMethods.CFStringCreateWithCString(0, key, NativeMethods.kCFStringEncodingUTF8);

        if (name == 0)
        {
            return 0;
        }

        try
        {
            return NativeMethods.CFDictionaryGetValue(dictionary, name);
        }
        finally
        {
            NativeMethods.CFRelease(name);
        }
    }

    [SupportedOSPlatform("macos")]
    private static int? ReadInt32(nint dictionary, string key)
    {
        nint number = GetValue(dictionary, key);

        return number != 0
            && NativeMethods.CFGetTypeID(number) == NativeMethods.CFNumberGetTypeID()
            && NativeMethods.CFNumberGetValue(number, NativeMethods.kCFNumberSInt32Type, out int value)
                ? value
                : null;
    }

    [SupportedOSPlatform("macos")]
    private static bool ReadBoolean(nint dictionary, string key)
    {
        nint value = GetValue(dictionary, key);

        return value != 0
            && NativeMethods.CFGetTypeID(value) == NativeMethods.CFBooleanGetTypeID()
            && NativeMethods.CFBooleanGetValue(value);
    }

    #endregion
}
