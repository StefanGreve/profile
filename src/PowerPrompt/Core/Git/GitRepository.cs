using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace PowerPrompt.Core.Git;

/// <summary>
///     Reads the state of a Git repository from its files, without starting <c>git</c>.
/// </summary>
/// <remarks>
///     Covers loose and packed references, worktrees and submodules, annotated tags whose object is loose or stored
///     whole in a pack, and <c>user.name</c> from the repository and the global configuration. Includes in the
///     configuration, deltified tag objects, SHA-256 repositories and the reftable format are left out.
/// </remarks>
internal sealed class GitRepository
{
    private const string SymbolicPrefix = "ref: ";
    private const string HeadsPrefix = "refs/heads/";
    private const string TagsPrefix = "refs/tags/";
    private const string OriginHeadPrefix = "ref: refs/remotes/origin/";
    private const string GitDirectoryPrefix = "gitdir:";
    private const string PackedTraitsPrefix = "# pack-refs with:";
    private const int ObjectNameLength = 40;
    private const int AbbreviatedLength = 7;
    private const int MaxDepth = 5;

    private static readonly string[] DefaultBranchCandidates = ["main", "master"];
    private static readonly SearchValues<char> HexDigits = SearchValues.Create("0123456789abcdef");

    private readonly string _gitDirectory;
    private readonly string _commonDirectory;
    private PackedReferences? _packedReferences;
    private PackIndex[]? _packs;

    private GitRepository(string gitDirectory, string commonDirectory)
    {
        this._gitDirectory = gitDirectory;
        this._commonDirectory = commonDirectory;
    }

    private PackedReferences Packed =>
        this._packedReferences ??= ReadPackedReferences(Path.Join(this._commonDirectory, "packed-refs"));

    private PackIndex[] Packs =>
        this._packs ??= FindPacks(Path.Join(this._commonDirectory, "objects", "pack"));

    /// <summary>
    ///     Finds the repository that contains a directory, from the directory upwards.
    /// </summary>
    /// <param name="path">
    ///     The directory to start from.
    /// </param>
    /// <returns>
    ///     The repository, or <see langword="null"/> when no parent directory holds one.
    /// </returns>
    internal static GitRepository? Discover(string path)
    {
        for (string? directory = Path.GetFullPath(path); !string.IsNullOrEmpty(directory); directory = Path.GetDirectoryName(directory))
        {
            string dotGit = Path.Join(directory, ".git");

            if (Directory.Exists(dotGit) && File.Exists(Path.Join(dotGit, "HEAD")))
            {
                return Open(dotGit);
            }

            if (File.Exists(dotGit)
                && ReadFirstLine(dotGit) is string pointer
                && pointer.StartsWith(GitDirectoryPrefix, StringComparison.Ordinal))
            {
                return Open(Path.GetFullPath(pointer[GitDirectoryPrefix.Length..].Trim(), directory));
            }
        }

        return null;
    }

    /// <summary>
    ///     Reads the head as the prompt shows it: the first tag in version order on the commit when the default branch
    ///     is checked out, the branch otherwise, and the abbreviated commit when the head is detached.
    /// </summary>
    /// <returns>
    ///     The tag, the branch, or the first seven characters of the commit.
    /// </returns>
    internal string ReadHead()
    {
        string head = ReadFirstLine(Path.Join(this._gitDirectory, "HEAD")) ?? string.Empty;

        if (head.StartsWith(SymbolicPrefix, StringComparison.Ordinal))
        {
            string target = head[SymbolicPrefix.Length..];

            if (target.StartsWith(HeadsPrefix, StringComparison.Ordinal))
            {
                string branch = target[HeadsPrefix.Length..];

                if (string.Equals(branch, this.ReadDefaultBranch(), StringComparison.Ordinal)
                    && this.ResolveReference(target) is string commit
                    && this.FindTag(commit) is string tag)
                {
                    return tag;
                }

                return branch;
            }

            head = this.ResolveReference(target) ?? string.Empty;
        }

        return head.Length > AbbreviatedLength ? head[..AbbreviatedLength] : head;
    }

    /// <summary>
    ///     Reads <c>user.name</c> from the repository configuration, then from the global one, then from the one in the
    ///     XDG configuration directory.
    /// </summary>
    /// <param name="home">
    ///     The home directory, which holds the global <c>.gitconfig</c>.
    /// </param>
    /// <param name="xdgConfigHome">
    ///     The value of <c>XDG_CONFIG_HOME</c>, or <see langword="null"/> for <c>.config</c> in the home directory.
    /// </param>
    /// <returns>
    ///     The user name, or <see langword="null"/> when no configuration sets it.
    /// </returns>
    internal string? ReadUserName(string home, string? xdgConfigHome)
    {
        string xdgDirectory = string.IsNullOrEmpty(xdgConfigHome) ? Path.Join(home, ".config") : xdgConfigHome;

        return GitConfig.ReadValue(Path.Join(this._commonDirectory, "config"), "user", "name")
            ?? GitConfig.ReadValue(Path.Join(home, ".gitconfig"), "user", "name")
            ?? GitConfig.ReadValue(Path.Join(xdgDirectory, "git", "config"), "user", "name");
    }

    #region Helpers

    private static GitRepository Open(string gitDirectory)
    {
        string? common = ReadFirstLine(Path.Join(gitDirectory, "commondir"));

        return new GitRepository(gitDirectory, common is null ? gitDirectory : Path.GetFullPath(common, gitDirectory));
    }

    private string? ReadDefaultBranch()
    {
        string? originHead = ReadFirstLine(Path.Join(this._commonDirectory, "refs", "remotes", "origin", "HEAD"));

        if (originHead is not null && originHead.StartsWith(OriginHeadPrefix, StringComparison.Ordinal))
        {
            return originHead[OriginHeadPrefix.Length..];
        }

        foreach (string candidate in DefaultBranchCandidates)
        {
            if (this.ResolveReference(HeadsPrefix + candidate) is not null)
            {
                return candidate;
            }
        }

        return null;
    }

    private string? ResolveReference(string name)
    {
        for (int depth = 0; depth < MaxDepth; depth++)
        {
            string? value = ReadFirstLine(Path.Join(this._commonDirectory, name));

            if (value is null)
            {
                return this.Packed.References.TryGetValue(name, out PackedReference packed) ? packed.Target : null;
            }

            if (!value.StartsWith(SymbolicPrefix, StringComparison.Ordinal))
            {
                return value;
            }

            name = value[SymbolicPrefix.Length..];
        }

        return null;
    }

    private string? FindTag(string commit)
    {
        var tags = new HashSet<string>(StringComparer.Ordinal);

        foreach ((string name, PackedReference packed) in this.Packed.References)
        {
            if (name.StartsWith(TagsPrefix, StringComparison.Ordinal)
                && this.PointsAt(packed.Target, packed.Peeled, this.Packed.IsPeeled, commit))
            {
                tags.Add(name[TagsPrefix.Length..]);
            }
        }

        string looseRoot = Path.Join(this._commonDirectory, "refs", "tags");

        if (Directory.Exists(looseRoot))
        {
            foreach (string file in Directory.EnumerateFiles(looseRoot, "*", SearchOption.AllDirectories))
            {
                string name = Path.GetRelativePath(looseRoot, file).Replace('\\', '/');

                if (ReadFirstLine(file) is string target && this.PointsAt(target, peeled: null, peeledByGit: false, commit))
                {
                    tags.Add(name);
                }
                else
                {
                    tags.Remove(name);
                }
            }
        }

        string? first = null;

        foreach (string tag in tags)
        {
            if (first is null || VersionComparer.Instance.Compare(tag, first) < 0)
            {
                first = tag;
            }
        }

        return first;
    }

    // With the "peeled" trait, packed-refs records the target of every annotated tag, so a tag without a peeled line
    // points at its commit directly and needs no object read.
    private bool PointsAt(string target, string? peeled, bool peeledByGit, string commit) =>
        string.Equals(target, commit, StringComparison.Ordinal)
        || string.Equals(peeled, commit, StringComparison.Ordinal)
        || (peeled is null && !peeledByGit && string.Equals(this.Peel(target), commit, StringComparison.Ordinal));

    private string? Peel(string objectName)
    {
        string? target = this.ReadTagTarget(objectName);

        for (int depth = 1; target is not null && depth < MaxDepth; depth++)
        {
            string? next = this.ReadTagTarget(target);

            if (next is null)
            {
                return target;
            }

            target = next;
        }

        return target;
    }

    private string? ReadTagTarget(string objectName)
    {
        if (objectName.Length != ObjectNameLength || objectName.AsSpan().ContainsAnyExcept(HexDigits))
        {
            return null;
        }

        string loose = Path.Join(this._commonDirectory, "objects", objectName[..2], objectName[2..]);

        if (File.Exists(loose))
        {
            using FileStream file = File.OpenRead(loose);
            using var inflater = new ZLibStream(file, CompressionMode.Decompress);

            return TagObject.ReadTarget(inflater, withHeader: true);
        }

        byte[] name = Convert.FromHexString(objectName);

        foreach (PackIndex pack in this.Packs)
        {
            if (pack.FindOffset(name) is long offset)
            {
                return pack.ReadTagTarget(offset);
            }
        }

        return null;
    }

    private static PackIndex[] FindPacks(string directory) =>
        Directory.Exists(directory)
            ? Array.ConvertAll(Directory.GetFiles(directory, "*.idx"), static path => new PackIndex(path))
            : [];

    private static PackedReferences ReadPackedReferences(string path)
    {
        var references = new Dictionary<string, PackedReference>(StringComparer.Ordinal);
        bool isPeeled = false;

        if (!File.Exists(path))
        {
            return new PackedReferences(references, isPeeled);
        }

        string? last = null;

        foreach (string line in File.ReadLines(path))
        {
            if (line.StartsWith(PackedTraitsPrefix, StringComparison.Ordinal))
            {
                foreach (string trait in line[PackedTraitsPrefix.Length..].Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    isPeeled |= trait is "peeled" or "fully-peeled";
                }

                continue;
            }

            if (line.Length == 0 || line[0] == '#')
            {
                continue;
            }

            if (line[0] == '^')
            {
                if (last is not null)
                {
                    references[last] = references[last] with { Peeled = line[1..].Trim() };
                }

                continue;
            }

            int space = line.IndexOf(' ', StringComparison.Ordinal);

            if (space > 0)
            {
                last = line[(space + 1)..].Trim();
                references[last] = new PackedReference(line[..space], null);
            }
        }

        return new PackedReferences(references, isPeeled);
    }

    private static string? ReadFirstLine(string path)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        string text = File.ReadAllText(path);
        int newline = text.IndexOf('\n', StringComparison.Ordinal);

        return (newline < 0 ? text : text[..newline]).Trim();
    }

    #endregion

    private sealed record PackedReferences(Dictionary<string, PackedReference> References, bool IsPeeled);

    private readonly record struct PackedReference(string Target, string? Peeled);
}
