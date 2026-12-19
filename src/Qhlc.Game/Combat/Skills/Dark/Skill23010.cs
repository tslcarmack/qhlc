namespace Qhlc.Game;

/// <summary>毒飛輪（23010）：敌方单体，造成伤害并施加中毒。</summary>
/// <remarks>
/// 施法者前移至施法位，L10910沿弧线飞向落点，在目标处播放L10909、L10912、L10913等图层。
/// 原表现类：TFlywheel。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill23010(SkillContext cast) : StripPlayback(cast);
