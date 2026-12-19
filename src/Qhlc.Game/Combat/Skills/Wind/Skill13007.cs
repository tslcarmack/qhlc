namespace Qhlc.Game;

/// <summary>暈擊（13007）：敌方单体，使目标眩晕，暂时无法行动。</summary>
/// <remarks>
/// 施法者靠近目标后出击，在目标处播放L10000图层。
/// 原表现类：TDizzyAtk。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill13007(SkillContext cast) : StripPlayback(cast);
