namespace Qhlc.Game;

/// <summary>烈術豪火（12028）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 火球飞到目标区域中心后分裂，碎片飞向各个目标并爆炸。
/// 原表现类：TMagmaBomb。音效：WA0080.wav。
/// </remarks>
internal sealed class Skill12028(SkillContext cast) : StripPlayback(cast);
