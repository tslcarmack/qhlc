namespace Qhlc.Game;

/// <summary>符咒（20008）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，目前只播放角色动作，尚未解析独立特效图层。
/// 原表现类：TSpell。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20008(SkillContext cast) : StripPlayback(cast);
