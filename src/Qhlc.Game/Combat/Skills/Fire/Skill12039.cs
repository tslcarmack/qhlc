namespace Qhlc.Game;

/// <summary>大聖斬妖奧義（12039）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，在目标处播放L10960、L10961、L10962等图层。图层时序为估算值。
/// 原表现类：TSkill_12038。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill12039(SkillContext cast) : StripPlayback(cast);
