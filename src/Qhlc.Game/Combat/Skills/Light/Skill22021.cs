namespace Qhlc.Game;

/// <summary>超光波（22021）：敌方最多 2 人，造成伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，在目标处播放L10954、L10955、L10956等图层。
/// 原表现类：TSkill_22021。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill22021(SkillContext cast) : StripPlayback(cast);
