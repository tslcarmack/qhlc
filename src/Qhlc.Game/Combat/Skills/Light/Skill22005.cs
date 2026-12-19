namespace Qhlc.Game;

/// <summary>光癒術（22005）：友方最多 3 人，清除目标的负面状态。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10824，在目标处播放L10825图层。
/// 原表现类：TLightDisStatus。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill22005(SkillContext cast) : TimedTargetPlayback(cast, 1000);
