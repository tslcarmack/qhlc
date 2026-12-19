namespace Qhlc.Game;

/// <summary>樹精（10004）：敌方单体，用树根缠住目标，限制行动并持续扣血。</summary>
/// <remarks>
/// 目标脚下长出树根，第 4 帧扬尘，缠绕状态持续显示。
/// 原表现类：TClump。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill10004(SkillContext cast) : FrameHitPlayback(cast, 10023, 4, 10016, -10, 20);
