using System;
using System.IO;
using System.Text;

namespace PowerPrompt.Core.Git;

/// <summary>
///     Reads single values from Git configuration files.
/// </summary>
/// <remarks>
///     Follows the syntax of <c>git config</c> for sections, keys, quotes, escapes and comments. Subsections are never
///     matched, and <c>include</c> and <c>includeIf</c> are not followed.
/// </remarks>
internal static class GitConfig
{
    /// <summary>
    ///     Reads the value of a key, as <c>git config</c> returns it: the last one when the file sets it more than once.
    /// </summary>
    /// <param name="path">
    ///     The configuration file.
    /// </param>
    /// <param name="section">
    ///     The section, such as <c>user</c>.
    /// </param>
    /// <param name="key">
    ///     The key, such as <c>name</c>.
    /// </param>
    /// <returns>
    ///     The value, or <see langword="null"/> when the file does not exist or does not set the key.
    /// </returns>
    internal static string? ReadValue(string path, string section, string key)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        string? value = null;
        bool inSection = false;

        foreach (string raw in File.ReadLines(path))
        {
            ReadOnlySpan<char> line = raw.AsSpan().Trim();

            if (!line.IsEmpty && line[0] == '[')
            {
                int end = line.IndexOf(']');
                inSection = end > 0 && line[1..end].Trim().Equals(section, StringComparison.OrdinalIgnoreCase);
                line = end < 0 ? [] : line[(end + 1)..].TrimStart();
            }

            if (!inSection || line.IsEmpty || line[0] is '#' or ';')
            {
                continue;
            }

            int equals = line.IndexOf('=');
            ReadOnlySpan<char> name = (equals < 0 ? line : line[..equals]).TrimEnd();

            if (name.Equals(key, StringComparison.OrdinalIgnoreCase))
            {
                value = equals < 0 ? "true" : ParseValue(line[(equals + 1)..]);
            }
        }

        return value;
    }

    #region Helpers

    private static string ParseValue(ReadOnlySpan<char> raw)
    {
        var value = new StringBuilder(raw.Length);
        int length = 0;
        bool quoted = false;
        raw = raw.TrimStart();

        for (int index = 0; index < raw.Length; index++)
        {
            char current = raw[index];

            if (current == '"')
            {
                quoted = !quoted;
                continue;
            }

            if (!quoted && (current is '#' or ';'))
            {
                break;
            }

            if (current == '\\' && index + 1 < raw.Length)
            {
                index++;
                value.Append(raw[index] switch { 'n' => '\n', 't' => '\t', 'b' => '\b', char escaped => escaped });
                length = value.Length;
                continue;
            }

            value.Append(current);

            if (quoted || !char.IsWhiteSpace(current))
            {
                length = value.Length;
            }
        }

        return value.ToString(0, length);
    }

    #endregion
}
