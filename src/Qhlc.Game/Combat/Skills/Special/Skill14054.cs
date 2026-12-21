namespace Qhlc.Game;

/// <summary>乾坤天雷（14054）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 起阵时雷云下落，按阵营选择闪电；落点比全体天雷多两层电光和烟尘。
/// 对照 TTaiChiLightning。
/// </remarks>
internal sealed class Skill14054(SkillContext cast) : StripPlayback(cast);
