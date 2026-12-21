namespace Qhlc.Game;

/// <summary>元氣（13014）：友方单体，恢复生命值。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10077，在目标处播放L10001图层。
/// 原表现类：TVitality。本地反馈声：WA0070.wav。
/// </remarks>
internal sealed class Skill13014(SkillContext cast) : StripPlayback(cast);
