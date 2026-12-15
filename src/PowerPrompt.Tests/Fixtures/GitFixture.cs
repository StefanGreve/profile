using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace PowerPrompt.Tests.Fixtures;

/// <summary>
///     Writes the files of a Git repository into a temporary directory, so that a test needs no <c>git</c>.
/// </summary>
internal sealed class GitFixture : IDisposable
{
    private GitFixture(string root)
    {
        this.Root = root;
        this.WorkTree = Path.Join(root, "repository");
        this.GitDirectory = Path.Join(this.WorkTree, ".git");
        Directory.CreateDirectory(this.GitDirectory);
    }

    /// <summary>
    ///     Gets the temporary directory that holds everything the fixture writes.
    /// </summary>
    internal string Root { get; }

    /// <summary>
    ///     Gets the work tree of the repository.
    /// </summary>
    internal string WorkTree { get; }

    /// <summary>
    ///     Gets the <c>.git</c> directory of the repository.
    /// </summary>
    internal string GitDirectory { get; }

    /// <summary>
    ///     Creates a fixture with an empty <c>.git</c> directory.
    /// </summary>
    /// <returns>
    ///     The fixture.
    /// </returns>
    internal static GitFixture Create() =>
        new GitFixture(Path.Join(Path.GetTempPath(), "powerprompt-tests", Guid.NewGuid().ToString("N")));

    /// <summary>
    ///     Writes a file below the temporary directory.
    /// </summary>
    /// <param name="path">
    ///     The path relative to <see cref="Root"/>.
    /// </param>
    /// <param name="content">
    ///     The content of the file.
    /// </param>
    /// <returns>
    ///     The fixture.
    /// </returns>
    internal GitFixture WithFile(string path, string content)
    {
        string fullPath = Path.Join(this.Root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, content);

        return this;
    }

    /// <summary>
    ///     Writes <c>HEAD</c>.
    /// </summary>
    /// <param name="content">
    ///     A symbolic reference such as <c>ref: refs/heads/master</c>, or an object name for a detached head.
    /// </param>
    /// <returns>
    ///     The fixture.
    /// </returns>
    internal GitFixture WithHead(string content) =>
        this.WithReference("HEAD", content);

    /// <summary>
    ///     Writes a loose reference.
    /// </summary>
    /// <param name="name">
    ///     The full name, such as <c>refs/heads/master</c>.
    /// </param>
    /// <param name="target">
    ///     The object name, or a symbolic reference.
    /// </param>
    /// <returns>
    ///     The fixture.
    /// </returns>
    internal GitFixture WithReference(string name, string target) =>
        this.WithFile(Path.Join("repository", ".git", name), target + "\n");

    /// <summary>
    ///     Writes a loose object, compressed as Git stores it.
    /// </summary>
    /// <param name="name">
    ///     The object name, which the fixture does not check against the content.
    /// </param>
    /// <param name="type">
    ///     The object type, such as <c>tag</c>.
    /// </param>
    /// <param name="body">
    ///     The content of the object.
    /// </param>
    /// <returns>
    ///     The fixture.
    /// </returns>
    internal GitFixture WithLooseObject(string name, string type, string body)
    {
        byte[] content = Encoding.UTF8.GetBytes(body);
        string path = Path.Join(this.GitDirectory, "objects", name[..2], name[2..]);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        using FileStream file = File.Create(path);
        using var deflater = new ZLibStream(file, CompressionLevel.Optimal);
        deflater.Write(Encoding.ASCII.GetBytes($"{type} {content.Length}\0"));
        deflater.Write(content);

        return this;
    }

    /// <summary>
    ///     Writes a pack and its index in version 2 of the index format. Checksums are left zero, since the tool does
    ///     not verify them.
    /// </summary>
    /// <param name="largeOffsets">
    ///     Indicates whether the index stores every offset in its table of 64-bit offsets.
    /// </param>
    /// <param name="entries">
    ///     The objects, with their numeric pack type and their content.
    /// </param>
    /// <returns>
    ///     The fixture.
    /// </returns>
    internal GitFixture WithPack(bool largeOffsets, params (string Name, int Type, string Body)[] entries)
    {
        string directory = Path.Join(this.GitDirectory, "objects", "pack");
        Directory.CreateDirectory(directory);

        using var pack = new MemoryStream();
        pack.Write("PACK"u8);
        WriteUInt32(pack, 2);
        WriteUInt32(pack, (uint)entries.Length);
        var offsets = new Dictionary<string, long>(StringComparer.Ordinal);

        foreach ((string name, int type, string body) in entries)
        {
            byte[] content = Encoding.UTF8.GetBytes(body);
            offsets[name] = pack.Position;
            WriteEntryHeader(pack, type, content.Length);

            using (var deflater = new ZLibStream(pack, CompressionLevel.Optimal, leaveOpen: true))
            {
                deflater.Write(content);
            }
        }

        pack.Write(new byte[20]);
        File.WriteAllBytes(Path.Join(directory, "pack-fixture.pack"), pack.ToArray());

        string[] names = [.. offsets.Keys.Order(StringComparer.Ordinal)];
        using var index = new MemoryStream();
        index.Write([0xFF, (byte)'t', (byte)'O', (byte)'c']);
        WriteUInt32(index, 2);

        for (int value = 0; value < 256; value++)
        {
            WriteUInt32(index, (uint)names.Count(name => Convert.FromHexString(name)[0] <= value));
        }

        foreach (string name in names)
        {
            index.Write(Convert.FromHexString(name));
        }

        for (int position = 0; position < names.Length; position++)
        {
            WriteUInt32(index, 0);
        }

        for (int position = 0; position < names.Length; position++)
        {
            WriteUInt32(index, largeOffsets ? 0x8000_0000u | (uint)position : (uint)offsets[names[position]]);
        }

        if (largeOffsets)
        {
            foreach (string name in names)
            {
                WriteUInt64(index, (ulong)offsets[name]);
            }
        }

        index.Write(new byte[40]);
        File.WriteAllBytes(Path.Join(directory, "pack-fixture.idx"), index.ToArray());

        return this;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (Directory.Exists(this.Root))
        {
            Directory.Delete(this.Root, recursive: true);
        }
    }

    #region Helpers

    private static void WriteEntryHeader(Stream stream, int type, long size)
    {
        int current = (type << 4) | (int)(size & 0x0F);
        size >>= 4;

        while (size > 0)
        {
            stream.WriteByte((byte)(current | 0x80));
            current = (int)(size & 0x7F);
            size >>= 7;
        }

        stream.WriteByte((byte)current);
    }

    private static void WriteUInt32(Stream stream, uint value)
    {
        Span<byte> buffer = stackalloc byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32BigEndian(buffer, value);
        stream.Write(buffer);
    }

    private static void WriteUInt64(Stream stream, ulong value)
    {
        Span<byte> buffer = stackalloc byte[sizeof(ulong)];
        BinaryPrimitives.WriteUInt64BigEndian(buffer, value);
        stream.Write(buffer);
    }

    #endregion
}
