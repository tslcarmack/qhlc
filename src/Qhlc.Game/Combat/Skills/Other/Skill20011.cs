namespace Qhlc.Game;

/// <summary>弩車（20011）：敌方最多 3 人，造成伤害。</summary>
/// <remarks>
/// 弩箭从施法位置飞向各目标，抵达后逐处生成命中火花。
/// 原表现类：TBoltCar。音效：WB0008.wav、WB0006.wav。
/// </remarks>
internal sealed class Skill20011(SkillContext cast) : SiegeShotPlayback(cast);
