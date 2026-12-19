namespace Qhlc.Core.Public;

/// <summary>技能表原始记录。Mp 是施法消耗，P32 参与威力计算，TargetParam 用于推断范围。</summary>
public readonly record struct SkillRecord(
    int Id,
    string Name,
    int Kind,
    int Mp,
    int P32,
    int TargetParam,
    string Description = "");
