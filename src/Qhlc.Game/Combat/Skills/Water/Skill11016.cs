namespace Qhlc.Game;

/// <summary>水神（11016）：敌方最多 3 人，造成伤害。</summary>
/// <remarks>
/// 召唤水神，蓄力后展开水幕，在各目标位置播放水流冲击，主体逐渐淡出。
/// 原表现类：TWaterGod3。音效：WA0069.wav。
/// </remarks>
internal sealed class Skill11016(SkillContext cast) : TidePlayback(cast);
