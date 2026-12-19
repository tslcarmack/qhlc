namespace Qhlc.Game;

/// <summary>三昧真火（12013）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 起手 1 秒后同时叠加三层火焰，三层分别以 80、130、110 毫秒的帧间隔播放。
/// 原表现类：TThreeFire。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill12013(SkillContext cast) : ThreeFirePlayback(cast);
