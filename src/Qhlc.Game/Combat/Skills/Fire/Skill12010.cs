namespace Qhlc.Game;

/// <summary>烈燄殛轟（12010）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10078，L10037沿直线飞向落点，在目标处播放L10068、L10069、L10133图层。
/// 原表现类：TBlazeFlame。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill12010(SkillContext cast) : BlazeFlamePlayback(cast);
