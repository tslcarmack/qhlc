namespace Qhlc.Game;

/// <summary>回魔術（11006）：友方单体，恢复 SP。</summary>
/// <remarks>
/// 水阵在施法者脚下展开，第 16 帧在受益者处播放恢复图层。
/// 对照 TAddSp。本地反馈声：WA0070.wav。
/// </remarks>
internal sealed class Skill11006(SkillContext cast) : WaterRemedyPlayback(cast);
