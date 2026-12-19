namespace Qhlc.Game;

/// <summary>蛇矛魂噬擊奧義（12042）：敌方最多 3 人，造成伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，L10970沿直线飞向落点，在目标处播放L10976、L10977、L10978图层。
/// 原表现类：TSkill_12041。音效：WA0066.wav。
/// </remarks>
internal sealed class Skill12042(SkillContext cast) : StripPlayback(cast);
