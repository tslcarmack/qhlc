namespace Qhlc.Game;

/// <summary>橫掃千軍（10024）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10080，L10308沿直线飞向落点，在目标处播放L10010、L10016图层。
/// 原表现类：THorizontalCrush。音效：WA0066.wav。
/// </remarks>
internal sealed class Skill10024(SkillContext cast) : StripPlayback(cast);
