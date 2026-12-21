namespace Qhlc.Game;

/// <summary>治療術（11007）：友方单体，恢复生命值。</summary>
/// <remarks>
/// 水阵在施法者脚下展开，第 16 帧在受益者处播放恢复图层。
/// 对照 THeal。本地反馈声：WA0070.wav。
/// </remarks>
internal sealed class Skill11007(SkillContext cast) : WaterRemedyPlayback(cast);
