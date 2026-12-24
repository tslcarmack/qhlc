using Qhlc.Core.Public;

namespace Qhlc.Core.Nts.Tables;

/// <summary>读取角色表，为队伍创建提供名称、模型和基础属性。</summary>
public static class NpcTable
{
    public const int RecordSize = 97;

    /// <summary>读取 Npc.Dat 的非零编号模板，跳过版本记录；不在这里应用章节覆盖。</summary>
    public static IReadOnlyList<NpcRecord> Load(string assetsRoot)
    {
        var file = NtsTableFile.Open(Path.Combine(NtsPaths.DataDirectory(assetsRoot), "Npc.Dat"), RecordSize);
        var list = new List<NpcRecord>(file.Rows.Count);
        var ids = new HashSet<int>();
        foreach (var rec in file.EnumerateDataRows())
        {
            int U8(int offset) => (int)NtsRecordFields.ReadScrambled(rec, offset, 1, NtsRecordFields.NpcU8Key, NtsRecordFields.NpcBias);
            int U16(int offset) => (int)NtsRecordFields.ReadScrambled(rec, offset, 2, NtsRecordFields.NpcU16Key, NtsRecordFields.NpcBias);
            int U32(int offset) => (int)NtsRecordFields.ReadScrambled(rec, offset, 4, NtsRecordFields.NpcU32Key, NtsRecordFields.NpcBias);

            var id = U16(12);
            if (id == 0) continue;
            if (!ids.Add(id)) throw new InvalidDataException($"Npc.Dat 编号重复：{id}");
            var name = NtsText.DecodeNpcName(rec);
            if (string.IsNullOrEmpty(name)) continue;
            list.Add(new NpcRecord(id, name, U16(14), U8(37), U32(38), U32(42),
                U16(52), U16(54), U16(50), U16(56), U8(58))
            {
                Kind = U8(11),
                ModelAux = U16(16),
                Look1 = U32(18),
                Look2 = U32(22),
                Look3 = U32(26),
                Look4 = U32(30),
                NoCapture = U8(34) == 1,
                WeaponRow = U8(35),
                WeaponColumn = U8(36),
                Constitution = U16(46),
                Energy = U16(48),
                FactionValue = U16(59),
                Element = U8(61),
                Skill1 = U16(62),
                Skill2 = U16(64),
                Skill3 = U16(66),
                ItemRef1 = U16(68),
                ItemRef2 = U16(70),
                ItemRef3 = U16(72),
                ItemRef4 = U16(74),
                ItemRef5 = U16(76),
                ItemRef6 = U16(78),
                TroopRankCandidate = U8(80),
                ExtraSkillA = U16(81),
                RebirthStage = U8(83),
                ItemRefCandidate = U16(84),
                ExtraSkillB = U16(86),
                ExtraSkillBLevel = U8(88),
                MountClass = U16(89),
                CanEnhance = U16(91) == 1,
                ExtraSkillC = U16(93),
                ObjectFlag = U16(95),
            });
        }
        return list.AsReadOnly();
    }
}
