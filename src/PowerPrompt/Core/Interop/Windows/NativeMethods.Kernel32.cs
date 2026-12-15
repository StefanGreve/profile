using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace PowerPrompt.Core.Interop;

internal static partial class NativeMethods
{
    #region kernel32.dll

    /// <summary>
    ///     The value of <see cref="SYSTEM_POWER_STATUS.ACLineStatus"/> while the device runs on battery power.
    /// </summary>
    internal const byte AC_LINE_OFFLINE = 0;

    /// <summary>
    ///     The bit of <see cref="SYSTEM_POWER_STATUS.BatteryFlag"/> that marks a battery that is charging.
    /// </summary>
    internal const byte BATTERY_FLAG_CHARGING = 8;

    /// <summary>
    ///     The bit of <see cref="SYSTEM_POWER_STATUS.BatteryFlag"/> that marks a device without a battery. The value
    ///     255, which marks an unknown status, carries it as well.
    /// </summary>
    internal const byte BATTERY_FLAG_NO_SYSTEM_BATTERY = 128;

    /// <summary>
    ///     Retrieves the power status of the system.
    /// </summary>
    /// <param name="lpSystemPowerStatus">
    ///     Receives the power status.
    /// </param>
    /// <returns>
    ///     <see langword="true"/> when the call succeeds, <see langword="false"/> otherwise.
    /// </returns>
    [SupportedOSPlatform("windows")]
    [LibraryImport(Libraries.Kernel32)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS lpSystemPowerStatus);

    /// <summary>
    ///     The power status of the system, as <see cref="GetSystemPowerStatus"/> fills it.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct SYSTEM_POWER_STATUS
    {
        /// <summary>
        ///     <see cref="AC_LINE_OFFLINE"/> on battery power, 1 on AC power, and 255 when unknown.
        /// </summary>
        internal byte ACLineStatus;

        /// <summary>
        ///     The charge state as bit flags, with <see cref="BATTERY_FLAG_CHARGING"/> while the battery is charging
        ///     and <see cref="BATTERY_FLAG_NO_SYSTEM_BATTERY"/> for no battery.
        /// </summary>
        internal byte BatteryFlag;

        /// <summary>
        ///     The remaining charge in percent, or 255 when unknown.
        /// </summary>
        internal byte BatteryLifePercent;

        /// <summary>
        ///     Indicates whether battery saver is on.
        /// </summary>
        internal byte SystemStatusFlag;

        /// <summary>
        ///     The remaining battery life in seconds, or <see cref="uint.MaxValue"/> when unknown.
        /// </summary>
        internal uint BatteryLifeTime;

        /// <summary>
        ///     The battery life at full charge in seconds, or <see cref="uint.MaxValue"/> when unknown.
        /// </summary>
        internal uint BatteryFullLifeTime;
    }

    #endregion // kernel32.dll
}
