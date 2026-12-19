namespace Qhlc.Game;

/// <summary>烽火燎原（12014）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 火焰从上方落到敌阵固定位置，落地时引爆大范围火光。
/// 原表现类：TBeacon。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill12014(SkillContext cast) : StripPlayback(cast);
