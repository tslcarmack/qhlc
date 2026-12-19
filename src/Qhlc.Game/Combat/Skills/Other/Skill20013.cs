namespace Qhlc.Game;

/// <summary>井闌/箭塔（20013）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，L10073沿弧线飞向落点。
/// 原表现类：TArrowTower。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20013(SkillContext cast) : StripPlayback(cast);
