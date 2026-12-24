using Qhlc.Core.Public;

namespace Qhlc.Core.Nts.Tables;

/// <summary>读取技能原始记录，实际效果由玩法层的技能目录装配。</summary>
public static class SkillTable
{
    public const int RecordSize = 86;

    /// <summary>读取原表元数据。研习条件和效果类别仅供查询，不在这里推导章节玩法。</summary>
    public static IReadOnlyList<SkillRecord> Load(string assetsRoot)
    {
        var file = NtsTableFile.Open(Path.Combine(NtsPaths.DataDirectory(assetsRoot), "Skill.Dat"), RecordSize);
        var list = new List<SkillRecord>(file.Rows.Count);
        foreach (var rec in file.EnumerateDataRows())
        {
            int U8(int offset) => (int)NtsRecordFields.ReadScrambled(rec, offset, 1, NtsRecordFields.SkillU8Key, NtsRecordFields.SkillBias);
            int U16(int offset) => (int)NtsRecordFields.ReadScrambled(rec, offset, 2, NtsRecordFields.SkillU16Key, NtsRecordFields.SkillBias);

            var id = U16(22);
            if (id == 0) continue;
            if (rec[0] > 20 || rec[55] > 30)
                throw new InvalidDataException($"Skill.Dat 技能 {id} 名称或说明过长");

            var name = NtsText.DecodeSkillName(rec);
            var description = NtsText.DecodeReversedBig5(rec.AsSpan(RecordSize - rec[55], rec[55]));
            list.Add(new SkillRecord(id, name, U8(21), U16(24), U8(32), U8(34), description)
            {
                AttributeCode = U8(26),
                Data27 = NtsRecordFields.ReadScrambled(rec, 27, 4, NtsRecordFields.SkillU32Key, NtsRecordFields.SkillBias),
                Flag31 = U8(31),
                EffectCode = U8(33),
                Param35 = U8(35),
                Param36 = U8(36),
                Param37 = U8(37),
                Flag38 = U8(38),
                Param39 = U8(39),
                LearnPoints = U8(40),
                RankUpPoints = U8(41),
                MaxLevel = U8(42),
                PrerequisiteSkillId = U16(43),
                Param45 = U16(45),
                Param47 = U8(47),
                SecondPrerequisiteSkillId = U16(48),
                Param50 = U8(50),
                Param51 = U16(51),
                Param53 = U16(53),
            });
        }
        return list.AsReadOnly();
    }
}
