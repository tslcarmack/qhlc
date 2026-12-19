namespace Qhlc.Game;

/// <summary>岩怪（10016）：敌方最多 3 人，造成伤害。</summary>
/// <remarks>
/// 召唤岩怪，砸地时同时出现岩块与尘土，随后倒放收尾帧。
/// 原表现类：TRocky3。音效：WA0066.wav。
/// </remarks>
internal sealed class Skill10016(SkillContext cast) : RockyPlayback(cast);
