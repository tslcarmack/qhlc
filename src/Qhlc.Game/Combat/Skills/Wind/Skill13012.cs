namespace Qhlc.Game;

/// <summary>放大術（13012）：友方单体，为目标施加强化状态。</summary>
/// <remarks>
/// 先在施法者脚下展开风阵，800 毫秒后在受益者处播放状态图层。
/// 对照 TEnlarge。本地反馈声：WB0016.WAV。
/// </remarks>
internal sealed class Skill13012(SkillContext cast) : TimedTargetPlayback(cast, 800, sealX: 5);
