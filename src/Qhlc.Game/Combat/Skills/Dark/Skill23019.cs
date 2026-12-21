namespace Qhlc.Game;

/// <summary>萬毒穿心（23019）：敌方最多 10 人，造成伤害并施加中毒。</summary>
/// <remarks>
/// 法阵一秒后展开召唤层，第三帧引爆，四路碎片从受击区域向外飞散。
/// 对照 TDarkFire。声音调用：WA0081.WAV、WA0087.WAV。
/// </remarks>
internal sealed class Skill23019(SkillContext cast) : EruptionPlayback(cast);
