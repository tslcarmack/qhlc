namespace Qhlc.Game;

/// <summary>隱分身術（13032）：友方单体，同时赋予隐身与分身状态。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10077图层。
/// 原表现类：TDividebody。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill13032(SkillContext cast) : StripPlayback(cast);
