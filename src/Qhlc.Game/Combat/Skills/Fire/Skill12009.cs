namespace Qhlc.Game;

/// <summary>飛燄劍（12009）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 蓄力 500 毫秒后瞬移到目标两侧各斩一次，每剑都伴随火焰与命中声，最后跳回原位。
/// 原表现类：TFlyFire。音效：WB0002.WAV。
/// </remarks>
internal sealed class Skill12009(SkillContext cast) : FlyFirePlayback(cast);
