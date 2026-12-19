namespace Qhlc.Game;

/// <summary>陷阱（10003）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 法阵结束后在目标位置触发陷阱，随后播放命中效果。
/// 原表现类：TBambooTrap。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill10003(SkillContext cast) : BambooTrapPlayback(cast);
