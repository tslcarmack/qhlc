namespace Qhlc.Game;

/// <summary>放大術（13012）：友方单体，为目标施加强化状态。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10077、L10003图层。
/// 原表现类：TEnlarge。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill13012(SkillContext cast) : StripPlayback(cast);
