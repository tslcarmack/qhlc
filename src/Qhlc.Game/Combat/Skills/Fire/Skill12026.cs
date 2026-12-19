namespace Qhlc.Game;

/// <summary>五雷轟頂（12026）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10078，L10069沿直线飞向落点。
/// 原表现类：TLightningStroke。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill12026(SkillContext cast) : StripPlayback(cast);
