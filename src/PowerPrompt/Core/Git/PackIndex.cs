using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;

using Microsoft.Win32.SafeHandles;

namespace PowerPrompt.Core.Git;

/// <summary>
///     Finds objects in a pack through its index, in version 2 of the index format.
/// </summary>
/// <remarks>
///     Reads only what peeling a tag needs: where an object starts, and the target of a tag object that the pack
///     stores whole. A deltified object counts as no tag, and so does an object name that is not 20 bytes long.
/// </remarks>
internal sealed class PackIndex
{
    private const int NameLength = 20;
    private const int HeaderLength = 8;
    private const int FanoutLength = 256 * sizeof(uint);
    private const int TagType = 4;
    private const uint Version = 2;
    private const uint LargeOffsetFlag = 0x8000_0000;

    private readonly string _indexPath;
    private readonly string _packPath;

    /// <summary>
    ///     Initializes a new instance of the <see cref="PackIndex"/> class.
    /// </summary>
    /// <param name="indexPath">
    ///     The path of the <c>.idx</c> file, next to which the <c>.pack</c> file of the same name lies.
    /// </param>
    internal PackIndex(string indexPath)
    {
        this._indexPath = indexPath;
        this._packPath = Path.ChangeExtension(indexPath, ".pack");
    }

    private static ReadOnlySpan<byte> Signature => [0xFF, (byte)'t', (byte)'O', (byte)'c'];

    /// <summary>
    ///     Finds where an object starts in the pack.
    /// </summary>
    /// <param name="name">
    ///     The binary name of the object.
    /// </param>
    /// <returns>
    ///     The offset of the object in the pack, or <see langword="null"/> when the pack does not hold it.
    /// </returns>
    internal long? FindOffset(ReadOnlySpan<byte> name)
    {
        if (name.Length != NameLength)
        {
            return null;
        }

        using SafeFileHandle index = File.OpenHandle(this._indexPath);
        Span<byte> header = stackalloc byte[HeaderLength];
        Read(index, header, 0);

        if (!header[..Signature.Length].SequenceEqual(Signature) || BinaryPrimitives.ReadUInt32BigEndian(header[Signature.Length..]) != Version)
        {
            return null;
        }

        uint count = ReadUInt32(index, HeaderLength + (255 * sizeof(uint)));
        uint low = name[0] == 0 ? 0 : ReadUInt32(index, HeaderLength + ((name[0] - 1) * sizeof(uint)));
        uint high = ReadUInt32(index, HeaderLength + (name[0] * sizeof(uint)));
        Span<byte> candidate = stackalloc byte[NameLength];

        while (low < high)
        {
            uint middle = low + ((high - low) / 2);
            Read(index, candidate, HeaderLength + FanoutLength + ((long)middle * NameLength));
            int order = candidate.SequenceCompareTo(name);

            if (order == 0)
            {
                return ReadOffset(index, count, middle);
            }

            if (order < 0)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return null;
    }

    /// <summary>
    ///     Reads the target of a tag object that the pack stores whole.
    /// </summary>
    /// <param name="offset">
    ///     Where the object starts in the pack, as <see cref="FindOffset"/> returns it.
    /// </param>
    /// <returns>
    ///     The name of the object the tag points at, or <see langword="null"/> when the object is no tag or is
    ///     deltified.
    /// </returns>
    internal string? ReadTagTarget(long offset)
    {
        using var pack = new FileStream(this._packPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        pack.Position = offset;
        int current = pack.ReadByte();

        if (current < 0 || ((current >> 4) & 0x7) != TagType)
        {
            return null;
        }

        while ((current & 0x80) != 0)
        {
            current = pack.ReadByte();

            if (current < 0)
            {
                return null;
            }
        }

        using var inflater = new ZLibStream(pack, CompressionMode.Decompress);

        return TagObject.ReadTarget(inflater, withHeader: false);
    }

    #region Helpers

    private static long ReadOffset(SafeFileHandle index, uint count, uint position)
    {
        long offsets = HeaderLength + FanoutLength + ((long)count * (NameLength + sizeof(uint)));
        uint offset = ReadUInt32(index, offsets + ((long)position * sizeof(uint)));

        if ((offset & LargeOffsetFlag) == 0)
        {
            return offset;
        }

        Span<byte> buffer = stackalloc byte[sizeof(ulong)];
        Read(index, buffer, offsets + ((long)count * sizeof(uint)) + ((long)(offset & ~LargeOffsetFlag) * sizeof(ulong)));

        return (long)BinaryPrimitives.ReadUInt64BigEndian(buffer);
    }

    private static uint ReadUInt32(SafeFileHandle file, long offset)
    {
        Span<byte> buffer = stackalloc byte[sizeof(uint)];
        Read(file, buffer, offset);

        return BinaryPrimitives.ReadUInt32BigEndian(buffer);
    }

    private static void Read(SafeFileHandle file, Span<byte> buffer, long offset)
    {
        if (RandomAccess.Read(file, buffer, offset) != buffer.Length)
        {
            throw new EndOfStreamException();
        }
    }

    #endregion
}
