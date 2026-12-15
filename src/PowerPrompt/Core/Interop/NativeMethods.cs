namespace PowerPrompt.Core.Interop;

/// <summary>
///     The native functions the tool calls, one file per library.
/// </summary>
internal static partial class NativeMethods
{
    /// <summary>
    ///     The names of the native libraries.
    /// </summary>
    private static class Libraries
    {
        /// <summary>
        ///     The Windows kernel library.
        /// </summary>
        internal const string Kernel32 = "kernel32.dll";

        /// <summary>
        ///     The macOS framework for devices and power sources.
        /// </summary>
        internal const string IOKit = "/System/Library/Frameworks/IOKit.framework/IOKit";

        /// <summary>
        ///     The macOS framework for the types that IOKit returns.
        /// </summary>
        internal const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";
    }
}
