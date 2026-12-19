namespace Qhlc.Game;

/// <summary>仁者無敵（21028）：敌方最多 3 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10410、L10649、L10650等图层。
/// 原表现类：TBeneAchillean。音效：WA0071.wav。
/// </remarks>
internal sealed class Skill21028(SkillContext cast) : StripPlayback(cast);
