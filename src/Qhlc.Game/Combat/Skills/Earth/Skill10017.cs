namespace Qhlc.Game;

/// <summary>召喚小中岩（10017）：敌方最多 6 人，造成伤害。</summary>
/// <remarks>
/// 连续砸地三次，扬尘、裂地、击倒并显示跟随目标的星环，首击结算伤害。
/// 原表现类：TRocky2。音效：WA0066.wav。
/// </remarks>
internal sealed class Skill10017(SkillContext cast) : RockyPlayback(cast);
