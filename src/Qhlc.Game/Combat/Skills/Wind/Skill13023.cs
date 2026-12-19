namespace Qhlc.Game;

/// <summary>龍捲颶風（13023）：敌方最多 6 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10077，L10017沿直线飞向落点，在目标处播放L10283、L10016图层。
/// 原表现类：TTWISTER。音效：WA0059.WAV。
/// </remarks>
internal sealed class Skill13023(SkillContext cast) : StripPlayback(cast);
