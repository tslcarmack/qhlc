namespace Qhlc.Game;

/// <summary>狂熱戰魂（12025）：友方最多 10 人，为目标施加强化状态。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10281，在目标处播放L10290图层。
/// 原表现类：TWildFightSoul。音效：WA0036.wav。
/// </remarks>
internal sealed class Skill12025(SkillContext cast) : TimedTargetPlayback(cast, 600);
