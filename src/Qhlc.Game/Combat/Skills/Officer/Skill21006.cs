namespace Qhlc.Game;

/// <summary>冰牙刃（21006）：敌方最多 3 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，L10307沿直线飞向落点，在目标处播放L10273、L10337、L10344等图层。
/// 原表现类：TThreeSidesIceSwords。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill21006(SkillContext cast) : StripPlayback(cast);
