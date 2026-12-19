namespace Qhlc.Game;

/// <summary>窩裡反（14020）：敌方最多 2 人，施加混乱，阻止目标正常行动。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10079，在目标处播放L10125图层。
/// 原表现类：TTraitor。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill14020(SkillContext cast) : StripPlayback(cast);
