namespace Qhlc.Game;

/// <summary>偵察術（14001）：敌方单体，查看目标的当前生命值、最大生命值和属性。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10079，在目标处播放L10001图层。
/// 原表现类：TDetect。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill14001(SkillContext cast) : StripPlayback(cast);
