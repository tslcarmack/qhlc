using System.Buffers.Binary;

namespace Qhlc.Core.Nts.Tables;

/// <summary>根据武器和身体类型查找外观模型，供装备目录使用。</summary>
public sealed class WeapBodyTable
{
    public const int Dim = 41;
    public const uint Key = 0xECEA;
    public const int Bias = 5;
    private readonly ushort[] _cells;

    /// <summary>保留文件的 41 格行距，仅转换 1..40 行和列，零行零列维持空槽。</summary>
    public static WeapBodyTable Load(string assetsRoot)
    {
        var path = Path.Combine(NtsPaths.DataDirectory(assetsRoot), "WeapBody.Dat");
        var bytes = File.ReadAllBytes(path);
        if (bytes.Length != 2 * Dim * Dim)
            throw new InvalidDataException($"WeapBody.Dat size {bytes.Length}");
        var cells = new ushort[Dim * Dim];
        for (var row = 1; row < Dim; row++)
        {
            for (var col = 1; col < Dim; col++)
            {
                var i = row * Dim + col;
                var raw = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(i * 2, 2));
                cells[i] = (ushort)(((raw ^ Key) - Bias) & 0xFFFF);
            }
        }

        return new WeapBodyTable(cells);
    }

    private WeapBodyTable(ushort[] cells) => _cells = cells;

    /// <summary>按武器行列查询外观号，空槽或越界返回零。</summary>
    public int GetModel(int row, int col)
    {
        if ((uint)row >= Dim || (uint)col >= Dim)
            return 0;
        return _cells[row * Dim + col];
    }
}
