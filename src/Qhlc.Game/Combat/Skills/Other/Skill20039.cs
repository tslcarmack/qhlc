namespace Qhlc.Game;

/// <summary>神箭塔（20039）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移后拉弓，L10072沿弧线飞向落点，在目标处播放L10000图层。
/// 原表现类：TGodArrowTower。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20039(SkillContext cast) : StripPlayback(cast);
