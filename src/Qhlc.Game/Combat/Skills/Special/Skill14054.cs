namespace Qhlc.Game;

/// <summary>乾坤天雷（14054）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10079，L10486沿直线飞向落点，在目标处播放L10502、L10016、L10069等图层。
/// 原表现类：TTaiChiLightning。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill14054(SkillContext cast) : StripPlayback(cast);
