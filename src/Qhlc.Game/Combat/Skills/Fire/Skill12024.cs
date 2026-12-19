namespace Qhlc.Game;

/// <summary>丹陽護體（12024）：友方单体，使目标能够反弹受到的攻击伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10078，在目标处播放L10132、L10129、L10037等图层。
/// 原表现类：TFireAmulet。音效：WB0016.WAV。
/// </remarks>
internal sealed class Skill12024(SkillContext cast) : StripPlayback(cast);
