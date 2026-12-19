namespace Qhlc.Game;

/// <summary>縮小術（13011）：敌方单体，弱化目标并缩小其身形。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10077，在目标处播放L10003图层。
/// 原表现类：TShrink。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill13011(SkillContext cast) : ShrinkPlayback(cast);
