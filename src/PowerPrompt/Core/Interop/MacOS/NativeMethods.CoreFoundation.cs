using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace PowerPrompt.Core.Interop;

internal static partial class NativeMethods
{
    #region CoreFoundation

    /// <summary>
    ///     The number type for <see cref="CFNumberGetValue"/> that reads a 32-bit signed integer.
    /// </summary>
    internal const nint kCFNumberSInt32Type = 3;

    /// <summary>
    ///     The encoding for <see cref="CFStringCreateWithCString"/> that reads UTF-8.
    /// </summary>
    internal const uint kCFStringEncodingUTF8 = 0x0800_0100;

    /// <summary>
    ///     Gets the number of values in an array.
    /// </summary>
    /// <param name="theArray">
    ///     The array.
    /// </param>
    /// <returns>
    ///     The number of values.
    /// </returns>
    [SupportedOSPlatform("macos")]
    [LibraryImport(Libraries.CoreFoundation)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint CFArrayGetCount(nint theArray);

    /// <summary>
    ///     Gets a value of an array, which the array owns.
    /// </summary>
    /// <param name="theArray">
    ///     The array.
    /// </param>
    /// <param name="idx">
    ///     The index of the value.
    /// </param>
    /// <returns>
    ///     The value.
    /// </returns>
    [SupportedOSPlatform("macos")]
    [LibraryImport(Libraries.CoreFoundation)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint CFArrayGetValueAtIndex(nint theArray, nint idx);

    /// <summary>
    ///     Gets the value of a key in a dictionary, which the dictionary owns.
    /// </summary>
    /// <param name="theDict">
    ///     The dictionary.
    /// </param>
    /// <param name="key">
    ///     The key.
    /// </param>
    /// <returns>
    ///     The value, or <see cref="nint.Zero"/> when the dictionary has no such key.
    /// </returns>
    [SupportedOSPlatform("macos")]
    [LibraryImport(Libraries.CoreFoundation)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint CFDictionaryGetValue(nint theDict, nint key);

    /// <summary>
    ///     Reads the value of a number.
    /// </summary>
    /// <param name="number">
    ///     The number.
    /// </param>
    /// <param name="theType">
    ///     The type to read, such as <see cref="kCFNumberSInt32Type"/>.
    /// </param>
    /// <param name="valuePtr">
    ///     Receives the value.
    /// </param>
    /// <returns>
    ///     <see langword="true"/> when the value fits the type without loss, <see langword="false"/> otherwise.
    /// </returns>
    [SupportedOSPlatform("macos")]
    [LibraryImport(Libraries.CoreFoundation)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [return: MarshalAs(UnmanagedType.U1)]
    internal static partial bool CFNumberGetValue(nint number, nint theType, out int valuePtr);

    /// <summary>
    ///     Reads the value of a Boolean.
    /// </summary>
    /// <param name="boolean">
    ///     The Boolean.
    /// </param>
    /// <returns>
    ///     The value.
    /// </returns>
    [SupportedOSPlatform("macos")]
    [LibraryImport(Libraries.CoreFoundation)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [return: MarshalAs(UnmanagedType.U1)]
    internal static partial bool CFBooleanGetValue(nint boolean);

    /// <summary>
    ///     Creates a string from a C string, which <see cref="CFRelease"/> releases.
    /// </summary>
    /// <param name="alloc">
    ///     The allocator, <see cref="nint.Zero"/> for the default one.
    /// </param>
    /// <param name="cStr">
    ///     The text.
    /// </param>
    /// <param name="encoding">
    ///     The encoding of the text, <see cref="kCFStringEncodingUTF8"/>.
    /// </param>
    /// <returns>
    ///     The string, or <see cref="nint.Zero"/> when the call fails.
    /// </returns>
    [SupportedOSPlatform("macos")]
    [LibraryImport(Libraries.CoreFoundation, StringMarshalling = StringMarshalling.Utf8)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nint CFStringCreateWithCString(nint alloc, string cStr, uint encoding);

    /// <summary>
    ///     Compares two values of any type.
    /// </summary>
    /// <param name="cf1">
    ///     The first value.
    /// </param>
    /// <param name="cf2">
    ///     The second value.
    /// </param>
    /// <returns>
    ///     <see langword="true"/> when the values are equal, <see langword="false"/> otherwise.
    /// </returns>
    [SupportedOSPlatform("macos")]
    [LibraryImport(Libraries.CoreFoundation)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    [return: MarshalAs(UnmanagedType.U1)]
    internal static partial bool CFEqual(nint cf1, nint cf2);

    /// <summary>
    ///     Gets the type of a value.
    /// </summary>
    /// <param name="cf">
    ///     The value.
    /// </param>
    /// <returns>
    ///     The type, to compare with <see cref="CFNumberGetTypeID"/> or <see cref="CFBooleanGetTypeID"/>.
    /// </returns>
    [SupportedOSPlatform("macos")]
    [LibraryImport(Libraries.CoreFoundation)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nuint CFGetTypeID(nint cf);

    /// <summary>
    ///     Gets the type of numbers.
    /// </summary>
    /// <returns>
    ///     The type.
    /// </returns>
    [SupportedOSPlatform("macos")]
    [LibraryImport(Libraries.CoreFoundation)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nuint CFNumberGetTypeID();

    /// <summary>
    ///     Gets the type of Booleans.
    /// </summary>
    /// <returns>
    ///     The type.
    /// </returns>
    [SupportedOSPlatform("macos")]
    [LibraryImport(Libraries.CoreFoundation)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial nuint CFBooleanGetTypeID();

    /// <summary>
    ///     Releases a value that a copy or create function returned.
    /// </summary>
    /// <param name="cf">
    ///     The value.
    /// </param>
    [SupportedOSPlatform("macos")]
    [LibraryImport(Libraries.CoreFoundation)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
    internal static partial void CFRelease(nint cf);

    #endregion // CoreFoundation
}
