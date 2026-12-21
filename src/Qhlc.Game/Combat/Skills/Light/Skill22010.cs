namespace Qhlc.Game;

/// <summary>金幣攻擊（22010）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 金币分裂后五路齐射，命中时飞散碎片。
/// 对照 TGoldAttack。声音调用：WA0072.WAV、WB0002.WAV。
/// </remarks>
internal sealed class Skill22010(SkillContext cast) : SplitDiscPlayback(cast, 10905, 10906, 10907, 10908);
