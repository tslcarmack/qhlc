namespace Qhlc.Game;

/// <summary>真‧巫毒（23018）：敌方最多 2 人，造成伤害并削减 SP。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10812，L10813沿直线飞向落点。
/// 原表现类：TVoodoo。音效：WA0064.wav、WB0011.wav。
/// </remarks>
internal sealed class Skill23018(SkillContext cast) : StripPlayback(cast);
