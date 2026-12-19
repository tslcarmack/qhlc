namespace Qhlc.Game;

/// <summary>魅毒風（21008）：敌方单体，造成伤害并施加中毒。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10077，在目标处播放L10282、L10280、L10309等图层。
/// 原表现类：TBiteSpiritPoisonous。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill21008(SkillContext cast) : StripPlayback(cast);
