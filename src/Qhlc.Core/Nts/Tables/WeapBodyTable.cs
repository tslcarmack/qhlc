using System.Buffers.Binary;

namespace Qhlc.Core.Nts.Tables;

/// <summary>根据武器和身体类型查找外观模型，供装备目录使用。</summary>
public sealed class WeapBodyTable
{
    public const int Dim = 41;
    public const uint Key = 0xECEA;
    public const int Bias = 5;
    private readonly ushort[] _cells;

    public static WeapBodyTable Load(string assetsRoot)
    {
        var path = Path.Combine(NtsPaths.DataDirectory(assetsRoot), "WeapBody.Dat");
        var bytes = File.ReadAllBytes(path);
        if (bytes.Length != 2 * Dim * Dim)
            throw new InvalidDataException($"WeapBody.Dat size {bytes.Length}");
        var cells = new ushort[Dim * Dim];
        for (var i = 0; i < cells.Length; i++)
        {
            var raw = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(i * 2, 2));
            cells[i] = (ushort)(((raw ^ Key) - Bias) & 0xFFFF);
        }

        return new WeapBodyTable(cells);
    }

    private WeapBodyTable(ushort[] cells) => _cells = cells;

    public int GetModel(int row, int col)
    {
        if ((uint)row >= Dim || (uint)col >= Dim)
            return 0;
        return _cells[row * Dim + col];
    }
}
