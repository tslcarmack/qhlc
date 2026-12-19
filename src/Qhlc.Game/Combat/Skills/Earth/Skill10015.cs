namespace Qhlc.Game;

/// <summary>鏡（10015）：友方单体，使目标能够反弹受到的攻击伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10080，在目标处播放L10142图层。
/// 原表现类：TMirror。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill10015(SkillContext cast) : MirrorPlayback(cast);
