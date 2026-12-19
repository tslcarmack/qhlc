namespace Qhlc.Game;

/// <summary>暈斬（23015）：敌方单体，造成伤害并使目标眩晕。</summary>
/// <remarks>
/// 施法者靠近目标后出击，L10925沿直线飞向落点，在目标处播放L10923、L10926图层。
/// 原表现类：TDizzyCut。音效：WB0021.wav。
/// </remarks>
internal sealed class Skill23015(SkillContext cast) : StripPlayback(cast);
