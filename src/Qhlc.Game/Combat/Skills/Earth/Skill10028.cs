namespace Qhlc.Game;

/// <summary>割天裂魂斧（10028）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，L10545沿直线飞向落点，在目标处播放L10283、L10000、L10438图层。
/// 原表现类：TSpiritAxe。音效：WA0068.wav。
/// </remarks>
internal sealed class Skill10028(SkillContext cast) : StripPlayback(cast);
