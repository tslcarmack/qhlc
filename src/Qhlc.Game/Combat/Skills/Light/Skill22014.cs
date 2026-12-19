namespace Qhlc.Game;

/// <summary>召喚大白虎（22014）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 白虎显形并蓄力，沿弧线扑向目标，冲击波在落点汇合。
/// 原表现类：TWTiger1。音效：WE0001.wav、WE0002.wav。
/// </remarks>
internal sealed class Skill22014(SkillContext cast) : WhiteTigerPlayback(cast);
