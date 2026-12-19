namespace Qhlc.Game;

/// <summary>召喚小中水（11017）：敌方最多 6 人，造成伤害。</summary>
/// <remarks>
/// 召唤水神，蓄力后展开水幕，在各目标位置播放水流冲击，主体逐渐淡出。
/// 原表现类：TWaterGod2。音效：WA0069.wav。
/// </remarks>
internal sealed class Skill11017(SkillContext cast) : TidePlayback(cast);
