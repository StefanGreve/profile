using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace PowerPrompt.Core.Interop;

internal static partial class NativeMethods
{
    #region IOKit

    /// <summary>
    ///     Copies a snapshot of the power sources, which <see cref="CFRelease"/> releases.
    /// </summary>
    /// <returns>
    ///     The snapshot, or <see cref="nint.Zero"/> when the call fails.
    /// </returns>
    [SupportedOSPlatform("macos")]
    [LibraryImport(Libraries.IOKit)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint IOPSCopyPowerSourcesInfo();

    /// <summary>
    ///     Copies the power sources of a snapshot as an array, which <see cref="CFRelease"/> releases.
    /// </summary>
    /// <param name="blob">
    ///     The snapshot from <see cref="IOPSCopyPowerSourcesInfo"/>.
    /// </param>
    /// <returns>
    ///     The array, or <see cref="nint.Zero"/> when the call fails.
    /// </returns>
    [SupportedOSPlatform("macos")]
    [LibraryImport(Libraries.IOKit)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint IOPSCopyPowerSourcesList(nint blob);

    /// <summary>
    ///     Gets the description of a power source as a dictionary, which the snapshot owns.
    /// </summary>
    /// <param name="blob">
    ///     The snapshot from <see cref="IOPSCopyPowerSourcesInfo"/>.
    /// </param>
    /// <param name="ps">
    ///     A power source from <see cref="IOPSCopyPowerSourcesList"/>.
    /// </param>
    /// <returns>
    ///     The dictionary, or <see cref="nint.Zero"/> when the call fails.
    /// </returns>
    [SupportedOSPlatform("macos")]
    [LibraryImport(Libraries.IOKit)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint IOPSGetPowerSourceDescription(nint blob, nint ps);

    /// <summary>
    ///     Gets the type of the power source that powers the device, which the snapshot owns: <c>AC Power</c>,
    ///     <c>Battery Power</c> or <c>UPS Power</c>.
    /// </summary>
    /// <param name="snapshot">
    ///     The snapshot from <see cref="IOPSCopyPowerSourcesInfo"/>.
    /// </param>
    /// <returns>
    ///     The type as a string, or <see cref="nint.Zero"/> when the call fails.
    /// </returns>
    [SupportedOSPlatform("macos")]
    [LibraryImport(Libraries.IOKit)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint IOPSGetProvidingPowerSourceType(nint snapshot);

    #endregion // IOKit
}
