namespace Qhlc.Game;

/// <summary>赤龍炬（12029）：敌方最多 5 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10078，在目标处播放L10055、L10010图层。
/// 原表现类：TFireTwister。音效：WA0080.wav。
/// </remarks>
internal sealed class Skill12029(SkillContext cast) : StripPlayback(cast);
