namespace Qhlc.Game;

/// <summary>召喚小白虎（22012）：敌方最多 5 人，造成伤害。</summary>
/// <remarks>
/// 白虎显形并蓄力，沿弧线扑向目标，冲击波在落点汇合。
/// 原表现类：TWTiger2。音效：WE0001.wav、WE0002.wav。
/// </remarks>
internal sealed class Skill22012(SkillContext cast) : WhiteTigerPlayback(cast);
