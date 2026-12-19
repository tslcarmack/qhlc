namespace Qhlc.Game;

/// <summary>風眩神離（13027）：敌方单体，造成伤害并使目标眩晕。</summary>
/// <remarks>
/// 蓄力 600 毫秒后发射风球，到达目标时叠加两层闪光，500 毫秒后再次爆开。
/// 原表现类：TStormFlashingBall。音效：WA0059.WAV、WB0012.WAV。
/// </remarks>
internal sealed class Skill13027(SkillContext cast) : StormBallPlayback(cast);
