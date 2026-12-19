namespace Qhlc.Game;

/// <summary>集束光彈（22015）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，L10917沿直线飞向落点，在目标处播放L10916、L10921、L10922图层。
/// 原表现类：TCluster。音效：WA0072.wav。
/// </remarks>
internal sealed class Skill22015(SkillContext cast) : StripPlayback(cast);
