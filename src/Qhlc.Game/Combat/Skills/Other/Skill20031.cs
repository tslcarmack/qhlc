namespace Qhlc.Game;

/// <summary>左白虎爪（20031）：敌方最多 6 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，目前只播放角色动作，尚未解析独立特效图层。
/// 尚未确定对应的原表现类。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20031(SkillContext cast) : StripPlayback(cast);
