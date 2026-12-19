namespace Qhlc.Game;

/// <summary>吉普賽壓頂（14030）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10079，L10254沿直线飞向落点，在目标处播放L10016图层。
/// 原表现类：TStool2。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill14030(SkillContext cast) : StripPlayback(cast);
