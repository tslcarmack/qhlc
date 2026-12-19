namespace Qhlc.Game;

/// <summary>超級樹精（20049）：敌方最多 3 人，用树根缠住目标，限制行动并持续扣血。</summary>
/// <remarks>
/// 起手 800 毫秒后，树根同时缠住各目标，第 4 帧扬尘。
/// 原表现类：TClump3。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20049(SkillContext cast) : FrameHitPlayback(cast, 10023, 4, 10016, -10, 20, 800, 6);
