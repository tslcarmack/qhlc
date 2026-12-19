namespace Qhlc.Game;

/// <summary>投石車（20012）：敌方最多 3 人，造成伤害。</summary>
/// <remarks>
/// 向各目标抛射石块，按每块石头的落地时间播放冲击和扬尘。
/// 原表现类：TThrowCar。音效：WB0018.WAV、WB0011.wav。
/// </remarks>
internal sealed class Skill20012(SkillContext cast) : SiegeShotPlayback(cast);
