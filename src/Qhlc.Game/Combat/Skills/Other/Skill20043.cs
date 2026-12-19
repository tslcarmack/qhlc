namespace Qhlc.Game;

/// <summary>巨石（20043）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，L10723沿直线飞向落点。
/// 原表现类：TBigRollStone。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20043(SkillContext cast) : StripPlayback(cast);
