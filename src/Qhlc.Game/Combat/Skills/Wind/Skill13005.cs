namespace Qhlc.Game;

/// <summary>隱身術（13005）：友方单体，使目标隐身并躲避攻击。</summary>
/// <remarks>
/// 先在施法者脚下展开风阵，800 毫秒后在受益者处播放状态图层。
/// 对照 TLimpid。本地反馈声：WB0016.WAV。
/// </remarks>
internal sealed class Skill13005(SkillContext cast) : TimedTargetPlayback(cast, 800, sealX: 5);
