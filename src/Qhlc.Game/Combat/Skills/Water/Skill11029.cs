namespace Qhlc.Game;

/// <summary>超回魔術（11029）：友方单体，恢复 SP。</summary>
/// <remarks>
/// 先在目标身上播放回魔光效，第一层结束后播放第二层，两段各有一次提示音。
/// 原表现类：TSuperRefillMana。音效：WA0070.wav。
/// </remarks>
internal sealed class Skill11029(SkillContext cast) : TimedTargetPlayback(cast, 800, sealX: 6, sequential: true, repeatSound: true);
