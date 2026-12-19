namespace Qhlc.Game;

/// <summary>百步穿楊（14036）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 目标身上先出现瞄准效果，900 毫秒后箭矢和命中光效同时出现。
/// 原表现类：TExactShoot。音效：WA0077.wav。
/// </remarks>
internal sealed class Skill14036(SkillContext cast) : ExactShootPlayback(cast);
