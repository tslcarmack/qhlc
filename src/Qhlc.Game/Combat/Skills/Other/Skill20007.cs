namespace Qhlc.Game;

/// <summary>解護主（20007）：敌方单体，解除目标的护主状态。</summary>
/// <remarks>
/// 施法者前移至施法位，目前只播放角色动作，尚未解析独立特效图层。
/// 原表现类：TDisProtect。本地反馈声：WA0069.wav。
/// </remarks>
internal sealed class Skill20007(SkillContext cast) : StripPlayback(cast);
