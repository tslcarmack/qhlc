namespace Qhlc.Game;

/// <summary>落石術（10001）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 地系法阵结束后落石砸向目标，第 8 帧扬起尘土。
/// 原表现类：TFallStone。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill10001(SkillContext cast) : FrameHitPlayback(cast, 10008, 8, 10016, -10, 0);
