namespace Qhlc.Game;

/// <summary>天崩地裂（10012）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 多处巨石同时落下，先扬起碎石和尘土，随后爆发第二阶段的地裂效果。
/// 原表现类：TDoom。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill10012(SkillContext cast) : StripPlayback(cast);
