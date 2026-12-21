namespace Qhlc.Game;

/// <summary>祝融焚野（12032）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 法阵一秒后展开召唤层，第三帧引爆，四路碎片从受击区域向外飞散。
/// 对照 TFireGodWrath。声音调用：WA0081.WAV、WA0087.WAV。
/// </remarks>
internal sealed class Skill12032(SkillContext cast) : EruptionPlayback(cast);
