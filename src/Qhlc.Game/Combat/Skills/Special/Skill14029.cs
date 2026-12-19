namespace Qhlc.Game;

/// <summary>吉普賽投彈（14029）：敌方单体，使目标迟缓。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10079，L10253沿弧线飞向落点，在目标处播放L10019图层。
/// 原表现类：TStool1。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill14029(SkillContext cast) : StripPlayback(cast);
