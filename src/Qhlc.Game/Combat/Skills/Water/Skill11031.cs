namespace Qhlc.Game;

/// <summary>超狀解術（11031）：友方最多 6 人，清除目标的负面状态。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10070，在目标处播放L10094、L10401、L10022等图层。
/// 原表现类：TSuperDissolve。音效：WA0069.wav。
/// </remarks>
internal sealed class Skill11031(SkillContext cast) : StripPlayback(cast);
