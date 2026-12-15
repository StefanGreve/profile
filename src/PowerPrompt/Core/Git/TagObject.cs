using System;
using System.IO;
using System.Text;

namespace PowerPrompt.Core.Git;

/// <summary>
///     Reads the object that an annotated tag points at, from the inflated content of the tag object.
/// </summary>
internal static class TagObject
{
    private const int PrefixLength = 128;

    /// <summary>
    ///     Reads the <c>object</c> line of a tag object.
    /// </summary>
    /// <param name="content">
    ///     The inflated object.
    /// </param>
    /// <param name="withHeader">
    ///     Indicates whether the content starts with the <c>tag &lt;size&gt;</c> header of a loose object, which a pack
    ///     leaves out.
    /// </param>
    /// <returns>
    ///     The name of the object the tag points at, or <see langword="null"/> when the content is no tag object.
    /// </returns>
    internal static string? ReadTarget(Stream content, bool withHeader)
    {
        Span<byte> buffer = stackalloc byte[PrefixLength];
        ReadOnlySpan<byte> text = buffer[..content.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false)];

        if (withHeader)
        {
            int end = text.IndexOf((byte)0);

            if (!text.StartsWith("tag "u8) || end < 0)
            {
                return null;
            }

            text = text[(end + 1)..];
        }

        if (!text.StartsWith("object "u8))
        {
            return null;
        }

        text = text["object "u8.Length..];
        int newline = text.IndexOf((byte)'\n');

        return newline < 0 ? null : Encoding.ASCII.GetString(text[..newline]);
    }
}
