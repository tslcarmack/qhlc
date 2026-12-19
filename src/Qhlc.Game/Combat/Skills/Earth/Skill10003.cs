namespace Qhlc.Game;

/// <summary>陷阱（10003）：敌方单体，造成伤害。</summary>
/// <remarks>
/// TBambooTrap：第 1、4、10 帧起跳避让、跨越竹刺和归位受击。落点浮动与跳高按实测反馈调整。
/// 未确定原角色类型的免位移条件，音效沿用表中 WB0011.wav。
/// </remarks>
internal sealed class Skill10003(SkillContext cast) : BambooTrapPlayback(cast);
