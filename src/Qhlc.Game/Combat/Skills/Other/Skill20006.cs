namespace Qhlc.Game;

/// <summary>護主（20006）：友方单体，由施法者替指定队友承受攻击。</summary>
/// <remarks>
/// 施法者前移至施法位，目前只播放角色动作，尚未解析独立特效图层。
/// 原表现类：TProtect。本地反馈声：WB0016.WAV。
/// </remarks>
internal sealed class Skill20006(SkillContext cast) : StripPlayback(cast);
