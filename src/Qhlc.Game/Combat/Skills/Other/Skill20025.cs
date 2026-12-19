namespace Qhlc.Game;

/// <summary>三人樹精（20025）：敌方最多 3 人，用树根缠住目标，限制行动并持续扣血。</summary>
/// <remarks>
/// 起手 800 毫秒后，各目标脚下长出树根，第 4 帧扬尘。
/// 原表现类：TClump3。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20025(SkillContext cast) : FrameHitPlayback(cast, 10023, 4, 10016, -10, 20, 800, 6);
