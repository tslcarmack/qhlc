namespace Qhlc.Game;

/// <summary>全體天雷（14060）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 雷云从上方进入战场，闪电落地扬尘，随后各目标同时出现三层雷击。
/// 原表现类：TSkill_14060。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill14060(SkillContext cast) : StripPlayback(cast);
