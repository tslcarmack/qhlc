namespace Qhlc.Game;

/// <summary>分身術（13008）：友方单体，生成分身，抵消一次攻击。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10077图层。
/// 原表现类：TDividebody。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill13008(SkillContext cast) : StripPlayback(cast);
