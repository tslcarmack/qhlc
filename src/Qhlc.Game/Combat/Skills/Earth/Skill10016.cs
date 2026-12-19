namespace Qhlc.Game;

/// <summary>岩怪（10016）：敌方最多 3 人，造成伤害。</summary>
/// <remarks>
/// 连续砸地三次，扬尘、裂地、击倒并显示跟随目标的星环，首击结算伤害。
/// 原表现类：TRocky3。音效：WA0066.wav。
/// </remarks>
internal sealed class Skill10016(SkillContext cast) : RockyPlayback(cast);
