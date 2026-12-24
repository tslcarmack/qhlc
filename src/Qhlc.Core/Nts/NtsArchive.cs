using System.Buffers.Binary;
using System.Text;

namespace Qhlc.Core.Nts;

/// <summary>
/// BMg / JMg container (32-byte directory entries; tsdocs sprites.ts).
/// </summary>
public sealed class NtsArchive
{
    private const int DirEntrySize = 32;

    private readonly byte[] _data;
    private readonly string? _payloadPath;
    private readonly Dictionary<string, (int Offset, int Size)> _entries;

    private NtsArchive(byte[] data, Dictionary<string, (int Offset, int Size)> entries, string? payloadPath)
    {
        _data = data;
        _payloadPath = payloadPath;
        _entries = entries;
    }

    /// <summary>只读目录模式保留归档位置，按条目取数据，适合体积较大的地图和特效包。</summary>
    public static NtsArchive Open(string path, bool directoryOnly = false)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Path is required.", nameof(path));
        if (!File.Exists(path))
            throw new FileNotFoundException("Archive not found.", path);

        using var file = File.OpenRead(path);
        if (file.Length < 2)
            throw new InvalidDataException("Archive too small.");

        Span<byte> header = stackalloc byte[2];
        file.ReadExactly(header);
        var count = BinaryPrimitives.ReadUInt16LittleEndian(header);
        if (count == 0)
            throw new InvalidDataException("Archive entry count is zero.");

        var dirEnd = 2 + DirEntrySize * count;
        if (dirEnd > file.Length)
            throw new InvalidDataException("Archive directory extends past file end.");
        var data = new byte[directoryOnly ? dirEnd : checked((int)file.Length)];
        file.ReadExactly(data.AsSpan(2));

        var entries = new Dictionary<string, (int Offset, int Size)>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < count; i++)
        {
            var p = 2 + i * DirEntrySize;
            var nameLen = data[p];
            if (nameLen is < 1 or > 23)
                continue;

            var name = Encoding.Latin1.GetString(data, p + 1, nameLen);
            var offset = (int)BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(p + 24));
            var size = (int)BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(p + 28));
            if (size < 0 || offset < dirEnd || (long)offset + size > file.Length)
                continue;

            entries.TryAdd(name, (offset, size));
        }

        return new NtsArchive(directoryOnly ? [] : data, entries, directoryOnly ? file.Name : null);
    }

    public bool TryReadEntry(string entryName, out byte[] payload)
    {
        payload = Array.Empty<byte>();
        if (string.IsNullOrEmpty(entryName))
            return false;

        if (!_entries.TryGetValue(entryName, out var e))
            return false;

        payload = new byte[e.Size];
        if (_payloadPath != null)
        {
            using var file = File.OpenRead(_payloadPath);
            file.Position = e.Offset;
            file.ReadExactly(payload);
            return true;
        }
        Buffer.BlockCopy(_data, e.Offset, payload, 0, e.Size);
        return true;
    }

    /// <summary>供同程序集的专用解析器遍历有效目录，无需读取条目内容。</summary>
    internal IEnumerable<string> EntryNames => _entries.Keys;

    public bool ContainsEntry(string entryName) =>
        !string.IsNullOrEmpty(entryName) && _entries.ContainsKey(entryName);
}
