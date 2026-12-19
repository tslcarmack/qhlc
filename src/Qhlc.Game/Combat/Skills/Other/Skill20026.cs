namespace Qhlc.Game;

/// <summary>三人冰封（20026）：敌方最多 3 人，冰封目标，使其无法行动。</summary>
/// <remarks>
/// 起手 1.2 秒后，各目标同时形成冰体，第 9 帧迸出冰屑。
/// 原表现类：TIceBound3。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20026(SkillContext cast) : FrameHitPlayback(cast, 10012, 9, 10019, -10, -40, 1200, 7);
