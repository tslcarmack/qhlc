namespace Qhlc.Game;

/// <summary>斬騎飛劍（13028）：敌方最多 5 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10421、L10422图层。
/// 原表现类：TFlyingSword。音效：WB0002.WAV。
/// </remarks>
internal sealed class Skill13028(SkillContext cast) : StripPlayback(cast);
