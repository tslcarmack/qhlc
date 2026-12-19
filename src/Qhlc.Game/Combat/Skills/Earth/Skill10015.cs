namespace Qhlc.Game;

/// <summary>鏡（10015）：友方单体，使目标能够反弹受到的攻击伤害。</summary>
/// <remarks>
/// TMirror 原地起阵，目标处展开 L10142。施法借用灵镜音 WB0016，实际反弹时才响 WB0014。
/// </remarks>
internal sealed class Skill10015(SkillContext cast) : MirrorPlayback(cast);
