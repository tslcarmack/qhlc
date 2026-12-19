namespace Qhlc.Game;

/// <summary>召喚小中岩（10017）：敌方最多 6 人，造成伤害。</summary>
/// <remarks>
/// 召唤岩怪，砸地时同时出现岩块与尘土，随后倒放收尾帧。
/// 原表现类：TRocky2。音效：WA0066.wav。
/// </remarks>
internal sealed class Skill10017(SkillContext cast) : RockyPlayback(cast);
