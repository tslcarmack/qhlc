namespace Qhlc.Core.Public;

/// <summary>技能表记录。Mp 为 SP 消耗，TargetParam 为范围码。P32 用于本项目计算，原版公式未定。</summary>
public readonly record struct SkillRecord(
    int Id,
    string Name,
    int Kind,
    int Mp,
    int P32,
    int TargetParam,
    string Description = "")
{
    /// <summary>+26：属性码，不能用技能家族 Kind 替代。</summary>
    public int AttributeCode { get; init; }

    /// <summary>+27：数据行的四字节原表值，本版恒零；版本卡单独读取。</summary>
    public uint Data27 { get; init; }

    /// <summary>+31：本版仅 14055 置位。</summary>
    public int Flag31 { get; init; }

    /// <summary>+33：客户端提示中的效果类别，不是动画或特效资源编号。</summary>
    public int EffectCode { get; init; }

    /// <summary>+35：状态相关候选参数，未确认单位。</summary>
    public int Param35 { get; init; }

    /// <summary>+36：用途未定，不按百分比换算。</summary>
    public int Param36 { get; init; }

    /// <summary>+37：状态码候选值，不直接添加战斗状态。</summary>
    public int Param37 { get; init; }

    /// <summary>+38：原表标记，保留原值。</summary>
    public int Flag38 { get; init; }

    /// <summary>+39：召唤类六条为 245，不据此判定可施放性。</summary>
    public int Param39 { get; init; }

    /// <summary>+40：首次研习的基础点数，未应用人物条件修正。</summary>
    public int LearnPoints { get; init; }

    /// <summary>+41：提升一级的基础点数。</summary>
    public int RankUpPoints { get; init; }

    /// <summary>+42：原表技能等级上限，不覆盖章节规则。</summary>
    public int MaxLevel { get; init; }

    /// <summary>+43：首个前置技能编号，零表示本栏无要求；不含客户端特例。</summary>
    public int PrerequisiteSkillId { get; init; }

    /// <summary>+45：双字节参数，含义未定。</summary>
    public int Param45 { get; init; }

    /// <summary>+47：单字节参数，含义未定。</summary>
    public int Param47 { get; init; }

    /// <summary>+48：第二前置技能编号，本版全零。</summary>
    public int SecondPrerequisiteSkillId { get; init; }

    /// <summary>+50：单字节参数，含义未定。</summary>
    public int Param50 { get; init; }

    /// <summary>+51：双字节参数，含义未定。</summary>
    public int Param51 { get; init; }

    /// <summary>+53：双字节参数，本版全零。</summary>
    public int Param53 { get; init; }
}
