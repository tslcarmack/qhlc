using Qhlc.Core.Public;

namespace Qhlc.Core.Nts.Tables;

/// <summary>读取物品表，为装备目录和图标查询提供记录。</summary>
public static class ItemTable
{
    public const int RecordSize = 370;

    /// <summary>读取 Item.Dat 的非零编号模板，跳过版本记录；不在这里应用章节覆盖。</summary>
    public static IReadOnlyList<ItemRecord> Load(string assetsRoot)
    {
        var file = NtsTableFile.Open(Path.Combine(NtsPaths.DataDirectory(assetsRoot), "Item.Dat"), RecordSize);
        var list = new List<ItemRecord>(file.Rows.Count);
        var ids = new HashSet<int>();
        foreach (var rec in file.EnumerateDataRows())
        {
            int U8(int offset) => (int)NtsRecordFields.ReadScrambled(rec, offset, 1, NtsRecordFields.ItemU8Key, NtsRecordFields.ItemBias);
            int U16(int offset) => (int)NtsRecordFields.ReadScrambled(rec, offset, 2, NtsRecordFields.ItemU16Key, NtsRecordFields.ItemBias);
            int U32(int offset) => (int)NtsRecordFields.ReadScrambled(rec, offset, 4, NtsRecordFields.ItemU32Key, NtsRecordFields.ItemBias);

            var id = U16(22);
            if (id == 0) continue;
            if (!ids.Add(id)) throw new InvalidDataException($"Item.Dat 编号重复：{id}");
            list.Add(new ItemRecord(id, NtsText.DecodeItemName(rec), U8(21), U8(48),
                U16(32), U32(38), U16(34), U32(42), U8(93), U16(24),
                U32(50), U32(54), U32(58), U32(62), U32(66), U32(70), U32(74), U32(78))
            {
                AlternateIconId = U16(26),
                AppearanceA = U16(28),
                AppearanceB = U16(30),
                Effect1Limit = U8(36),
                Effect2Limit = U8(37),
                MaterialType = U8(46),
                MaterialValue = U8(47),
                UseAction = U8(49),
                SynthesisBlock = U8(82) == 1,
                MinLevel = U8(83),
                BuyPrice = U32(84),
                SellPrice = U32(88),
                SexRestriction = U8(92),
                ParamA = U32(94),
                Element = U8(98),
                ParamB = U32(99),
                SkillOrParam = U16(103),
                MinRebirth = U8(105),
                BattlePointCost = U16(106),
                ShipSizeBit = U8(108),
                ContextRef = U16(109),
                ExtraFlags = U8(111),
                SetId = U16(112),
                MiasmaParam = U8(114),
                Description = NtsText.DecodeItemDescription(rec),
            });
        }
        return list.AsReadOnly();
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
