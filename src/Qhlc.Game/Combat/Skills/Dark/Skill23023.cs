namespace Qhlc.Game;

/// <summary>飄颻流風（23023）：敌方最多 6 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，目前只播放角色动作，尚未解析独立特效图层。
/// 尚未确定对应的原表现类。音效：WB0023.wav。
/// </remarks>
internal sealed class Skill23023(SkillContext cast) : StripPlayback(cast);
