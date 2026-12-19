namespace Qhlc.Game;

/// <summary>擂木（10002）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 地系法阵结束后擂木落下，落地时在目标脚下扬尘。
/// 原表现类：TFallWood。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill10002(SkillContext cast) : FallWoodPlayback(cast);
