using Qhlc.Core.Public;

namespace Qhlc.Core.Nts.Tables;

/// <summary>读取物品表，为装备目录和图标查询提供记录。</summary>
public static class ItemTable
{
    public const int RecordSize = 370;

    public static IReadOnlyList<ItemRecord> Load(string assetsRoot)
    {
        var path = Path.Combine(NtsPaths.DataDirectory(assetsRoot), "Item.Dat");
        var file = NtsTableFile.Open(path, RecordSize);
        var list = new List<ItemRecord>();
        foreach (var rec in file.EnumerateDataRows())
        {
            if (rec.Length < RecordSize)
                continue;

            var id = (int)NtsRecordFields.ReadScrambled(
                rec, 22, 2, NtsRecordFields.ItemU16Key, NtsRecordFields.ItemBias);
            if (id == 0)
                continue;

            var name = NtsText.DecodeItemName(rec);
            var category = (int)NtsRecordFields.ReadScrambled(
                rec, 21, 1, NtsRecordFields.ItemU8Key, NtsRecordFields.ItemBias);
            var equipSlot = (int)NtsRecordFields.ReadScrambled(
                rec, 48, 1, NtsRecordFields.ItemU8Key, NtsRecordFields.ItemBias);
            var e1c = (int)NtsRecordFields.ReadScrambled(
                rec, 32, 2, NtsRecordFields.ItemU16Key, NtsRecordFields.ItemBias);
            var e2c = (int)NtsRecordFields.ReadScrambled(
                rec, 34, 2, NtsRecordFields.ItemU16Key, NtsRecordFields.ItemBias);
            var e1v = (int)NtsRecordFields.ReadScrambled(
                rec, 38, 4, NtsRecordFields.ItemU32Key, NtsRecordFields.ItemBias);
            var e2v = (int)NtsRecordFields.ReadScrambled(
                rec, 42, 4, NtsRecordFields.ItemU32Key, NtsRecordFields.ItemBias);
            var iconGroup = (int)NtsRecordFields.ReadScrambled(
                rec, 93, 1, NtsRecordFields.ItemU8Key, NtsRecordFields.ItemBias);
            var iconId = (int)NtsRecordFields.ReadScrambled(
                rec, 24, 2, NtsRecordFields.ItemU16Key, NtsRecordFields.ItemBias);
            var pack1 = (int)NtsRecordFields.ReadScrambled(
                rec, 50, 4, NtsRecordFields.ItemU32Key, NtsRecordFields.ItemBias);
            var pack2 = (int)NtsRecordFields.ReadScrambled(
                rec, 54, 4, NtsRecordFields.ItemU32Key, NtsRecordFields.ItemBias);
            var pack3 = (int)NtsRecordFields.ReadScrambled(
                rec, 58, 4, NtsRecordFields.ItemU32Key, NtsRecordFields.ItemBias);
            var pack4 = (int)NtsRecordFields.ReadScrambled(
                rec, 62, 4, NtsRecordFields.ItemU32Key, NtsRecordFields.ItemBias);
            var pack5 = (int)NtsRecordFields.ReadScrambled(
                rec, 66, 4, NtsRecordFields.ItemU32Key, NtsRecordFields.ItemBias);
            var pack6 = (int)NtsRecordFields.ReadScrambled(
                rec, 70, 4, NtsRecordFields.ItemU32Key, NtsRecordFields.ItemBias);
            var pack7 = (int)NtsRecordFields.ReadScrambled(
                rec, 74, 4, NtsRecordFields.ItemU32Key, NtsRecordFields.ItemBias);
            var pack8 = (int)NtsRecordFields.ReadScrambled(
                rec, 78, 4, NtsRecordFields.ItemU32Key, NtsRecordFields.ItemBias);
            list.Add(new ItemRecord(
                id, name, category, equipSlot, e1c, e1v, e2c, e2v, iconGroup, iconId,
                pack1, pack2, pack3, pack4, pack5, pack6, pack7, pack8));
        }

        return list;
    }

    public static bool TryGet(IReadOnlyList<ItemRecord> rows, int id, out ItemRecord row)
    {
        foreach (var r in rows)
        {
            if (r.Id == id)
            {
                row = r;
                return true;
            }
        }

        row = default;
        return false;
    }
}
