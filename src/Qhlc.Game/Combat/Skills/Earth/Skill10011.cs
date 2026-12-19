namespace Qhlc.Game;

/// <summary>泰山壓頂（10011）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 地系法阵结束后巨岩从目标上方落下，落地时切换为静止岩体并扬尘。
/// 原表现类：TTaishan。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill10011(SkillContext cast) : TaishanPlayback(cast);
