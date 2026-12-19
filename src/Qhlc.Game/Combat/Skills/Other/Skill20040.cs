namespace Qhlc.Game;

/// <summary>釘牆（20040）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，L10714沿直线飞向落点。
/// 原表现类：TRockWall。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20040(SkillContext cast) : StripPlayback(cast);
