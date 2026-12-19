namespace Qhlc.Game;

/// <summary>冰封（11014）：敌方单体，冰封目标，使其无法行动。</summary>
/// <remarks>
/// 目标周围形成半透明冰体，第 9 帧出现冰屑，冰封期间仍能看到人物。
/// 原表现类：TIceBound。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill11014(SkillContext cast) : FrameHitPlayback(cast, 10012, 9, 10019, -10, -40);
