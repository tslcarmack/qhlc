namespace Qhlc.Game;

/// <summary>六人狀態解除（20019）：友方最多 6 人，清除目标的负面状态。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10094图层。
/// 原表现类：TTurtleDis6Status。本地反馈声：WA0069.wav。
/// </remarks>
internal sealed class Skill20019(SkillContext cast) : StripPlayback(cast);
