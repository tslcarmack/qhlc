namespace Qhlc.Game;

/// <summary>紅蓮業火（21003）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10078，L10368沿直线飞向落点，在目标处播放L10367、L10104图层。
/// 原表现类：TRedlotusFire。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill21003(SkillContext cast) : StripPlayback(cast);
