namespace Qhlc.Game;

/// <summary>熾燄無二（12023）：敌方最多 5 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10078，在目标处播放L10290、L10037、L10055等图层。
/// 原表现类：TFireInferno。音效：WA0069.wav。
/// </remarks>
internal sealed class Skill12023(SkillContext cast) : StripPlayback(cast);
