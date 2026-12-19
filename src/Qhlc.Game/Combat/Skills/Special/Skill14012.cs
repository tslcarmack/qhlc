namespace Qhlc.Game;

/// <summary>同心（14012）：友方单体，为目标施加护盾。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10079，在目标处播放L10146、L10006、L10144等图层。
/// 原表现类：TSameHeart。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill14012(SkillContext cast) : StripPlayback(cast);
