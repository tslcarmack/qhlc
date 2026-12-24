namespace Qhlc.Core.Public;

/// <summary>人物表记录。角色创建时读取基础属性与模型号，不在表记录上扣血。</summary>
public readonly record struct NpcRecord(
    int Id,
    string Name,
    int ModelId,
    int Level,
    int Hp,
    int Sp,
    int Atk,
    int Def,
    int Int,
    int Agi,
    int Faction)
{
    /// <summary>+11 类别，与阵营独立。</summary>
    public int Kind { get; init; }
    /// <summary>+16 模型辅助参数。</summary>
    public int ModelAux { get; init; }
    /// <summary>+18 第一外观组，整组空码为</summary>
    public int Look1 { get; init; }
    /// <summary>+22 第二外观组。</summary>
    public int Look2 { get; init; }
    /// <summary>+26 第三外观组。</summary>
    public int Look3 { get; init; }
    /// <summary>+30 第四外观组。</summary>
    public int Look4 { get; init; }
    /// <summary>+34 原客户端的禁止捕捉标志。</summary>
    public bool NoCapture { get; init; }
    /// <summary>+35 武器矩阵行。</summary>
    public int WeaponRow { get; init; }
    /// <summary>+36 武器矩阵列。</summary>
    public int WeaponColumn { get; init; }
    /// <summary>+46 体质。</summary>
    public int Constitution { get; init; }
    /// <summary>+48 能量。</summary>
    public int Energy { get; init; }
    /// <summary>+59 阵营槽初值，不能当击杀经验。</summary>
    public int FactionValue { get; init; }
    /// <summary>+61 属性原码，不限定为剧情四系。</summary>
    public int Element { get; init; }
    /// <summary>+62 第一基础技能。</summary>
    public int Skill1 { get; init; }
    /// <summary>+64 第二基础技能。</summary>
    public int Skill2 { get; init; }
    /// <summary>+66 第三基础技能。</summary>
    public int Skill3 { get; init; }
    /// <summary>+68 第一候选物品，仅保留引用，不推导掉率。</summary>
    public int ItemRef1 { get; init; }
    /// <summary>+70 第二候选物品。</summary>
    public int ItemRef2 { get; init; }
    /// <summary>+72 第三候选物品。</summary>
    public int ItemRef3 { get; init; }
    /// <summary>+74 第四候选物品。</summary>
    public int ItemRef4 { get; init; }
    /// <summary>+76 第五候选物品。</summary>
    public int ItemRef5 { get; init; }
    /// <summary>+78 第六候选物品。</summary>
    public int ItemRef6 { get; init; }
    /// <summary>+80 疑似兵阶或编组。</summary>
    public int TroopRankCandidate { get; init; }
    /// <summary>+81 第一扩展技能。</summary>
    public int ExtraSkillA { get; init; }
    /// <summary>+83 转生阶段。</summary>
    public int RebirthStage { get; init; }
    /// <summary>+84 稀疏装备引用，使用场合未证。</summary>
    public int ItemRefCandidate { get; init; }
    /// <summary>+86 第二扩展技能。</summary>
    public int ExtraSkillB { get; init; }
    /// <summary>+88 仅对应第二扩展技能。</summary>
    public int ExtraSkillBLevel { get; init; }
    /// <summary>+89 马鞍配对类别。</summary>
    public int MountClass { get; init; }
    /// <summary>+91 允许武将强化。</summary>
    public bool CanEnhance { get; init; }
    /// <summary>+93 第三扩展技能。</summary>
    public int ExtraSkillC { get; init; }
    /// <summary>+95 物件标志，具体用途未证。</summary>
    public int ObjectFlag { get; init; }
}
