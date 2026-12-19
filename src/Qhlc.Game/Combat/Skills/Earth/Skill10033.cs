namespace Qhlc.Game;

/// <summary>砂瀑擒（10033）：敌方单体，束缚目标，限制行动。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10080，在目标处播放L10547、L10546图层。
/// 原表现类：TGravelSeize。音效：WB0020.WAV。
/// </remarks>
internal sealed class Skill10033(SkillContext cast) : StripPlayback(cast);
