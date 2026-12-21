namespace Qhlc.Game;

/// <summary>解昏睡（14007）：友方单体，唤醒昏睡的目标。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10079，在目标处播放L10132、L10036图层。
/// 原表现类：TDisTrance。本地反馈声：WA0069.wav。
/// </remarks>
internal sealed class Skill14007(SkillContext cast) : TimedTargetPlayback(cast, 800, sealX: 5);
