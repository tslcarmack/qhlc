namespace Qhlc.Game;

/// <summary>清流（11004）：友方单体，同时恢复生命值和 SP。</summary>
/// <remarks>
/// 水阵在施法者脚下展开，第 16 帧在受益者处播放恢复图层。
/// 对照 TPureRiver。本地反馈声：WA0070.wav。
/// </remarks>
internal sealed class Skill11004(SkillContext cast) : WaterRemedyPlayback(cast);
