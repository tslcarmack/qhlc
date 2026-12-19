namespace Qhlc.Game;

/// <summary>左龍爪（20018）：敌方最多 6 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，L10093沿直线飞向落点。
/// 原表现类：TLeftClaw。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20018(SkillContext cast) : StripPlayback(cast);
