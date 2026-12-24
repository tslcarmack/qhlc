using Qhlc.Core.Public;

namespace Qhlc.Core.Nts.Tables;

/// <summary>读取场景索引，供启动时选择可用区域。</summary>
public static class SceneTable
{
    public const int RecordSize = 134;

    /// <summary>跳过版本卡；按短字符串声明的长度读取出口名，不读取槽位尾部。</summary>
    public static IReadOnlyList<SceneRecord> Load(string assetsRoot)
    {
        var path = Path.Combine(NtsPaths.DataDirectory(assetsRoot), "Scene.Dat");
        var file = NtsTableFile.Open(path, RecordSize);
        var list = new List<SceneRecord>();
        foreach (var rec in file.EnumerateDataRows())
        {
            var areaId = (int)NtsRecordFields.ReadScrambled(
                rec, 0, 2, NtsRecordFields.SceneAreaKey, NtsRecordFields.SceneAreaBias);
            var seq = (byte)NtsRecordFields.ReadPlainU8(rec, 2);
            const int nameCapacity = 20;
            var nameByteLength = rec[3];
            if (nameByteLength > nameCapacity)
                throw new InvalidDataException($"Scene.Dat 出口 {areaId}/{seq} 名称过长：{nameByteLength}");
            var name = NtsText.DecodeFixedBig5(rec.AsSpan(4, nameByteLength));
            list.Add(new SceneRecord(areaId, seq, nameByteLength, name));
        }

        return list;
    }
}
