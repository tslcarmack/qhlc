namespace Qhlc.Game;

/// <summary>招喚大岩（10019）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 召唤岩怪，砸地时同时出现岩块与尘土，随后倒放收尾帧。
/// 原表现类：TRocky1。音效：WA0066.wav。
/// </remarks>
internal sealed class Skill10019(SkillContext cast) : RockyPlayback(cast);
