namespace Qhlc.Game;

/// <summary>十人元氣（20024）：友方最多 10 人，恢复生命值。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10080，在目标处播放L10001图层。
/// 原表现类：TTurtleVitality。本地反馈声：WA0070.wav。
/// </remarks>
internal sealed class Skill20024(SkillContext cast) : StripPlayback(cast);
