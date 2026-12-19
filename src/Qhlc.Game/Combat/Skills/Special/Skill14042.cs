namespace Qhlc.Game;

/// <summary>怒濤戰踏（14042）：敌方最多 3 人，造成伤害并使目标眩晕。</summary>
/// <remarks>
/// 施法者前移至施法位，L10473沿直线飞向落点，在目标处播放L10309、L10438、L10328图层。
/// 原表现类：TWarStep。音效：WA0066.wav。
/// </remarks>
internal sealed class Skill14042(SkillContext cast) : StripPlayback(cast);
