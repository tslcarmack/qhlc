namespace Qhlc.Game;

/// <summary>地動破（10022）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10080，L10011沿弧线飞向落点，在目标处播放L10259、L10250、L10304图层。
/// 原表现类：TEarthShock。音效：WB0020.WAV。
/// </remarks>
internal sealed class Skill10022(SkillContext cast) : StripPlayback(cast);
