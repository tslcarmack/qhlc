namespace Qhlc.Game;

/// <summary>冰劍（11003）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 两种冰剑图层交替延伸，剑尖抵达目标时命中。
/// 原表现类：TIceSword。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill11003(SkillContext cast) : IceSwordPlayback(cast);
