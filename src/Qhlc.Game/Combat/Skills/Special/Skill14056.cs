namespace Qhlc.Game;

/// <summary>仙氣護身（14056）：友方单体，为目标施加护盾。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10070、L10050、L10412等图层。
/// 原表现类：TMagicProtect。本地反馈声：WB0016.WAV。
/// </remarks>
internal sealed class Skill14056(SkillContext cast) : StripPlayback(cast);
