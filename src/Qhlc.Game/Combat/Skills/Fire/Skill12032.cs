namespace Qhlc.Game;

/// <summary>祝融焚野（12032）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10078，L10408沿直线飞向落点，在目标处播放L10426、L10127、L10418等图层。
/// 原表现类：TFireGodWrath。音效：WA0081.wav。
/// </remarks>
internal sealed class Skill12032(SkillContext cast) : StripPlayback(cast);
