namespace Qhlc.Game;

/// <summary>閃躲（13003）：友方单体，使目标有机会闪避攻击。</summary>
/// <remarks>
/// 先在施法者脚下展开风阵，800 毫秒后在受益者处播放状态图层。
/// 对照 TAvoid。本地反馈声：WB0016.WAV。
/// </remarks>
internal sealed class Skill13003(SkillContext cast) : TimedTargetPlayback(cast, 800, sealX: 5);
