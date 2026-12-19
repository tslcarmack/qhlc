namespace Qhlc.Game;

/// <summary>火爆一擊（12027）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 蓄力 400 毫秒后冲到目标身前，接触时迸出三层火花，随后每隔 500 毫秒触发一段打击，最后腾空归位。
/// 原表现类：TBombPunch。音效：WB0009.WAV、WB0010.wav、WB0011.wav。
/// </remarks>
internal sealed class Skill12027(SkillContext cast) : BombPunchPlayback(cast);
