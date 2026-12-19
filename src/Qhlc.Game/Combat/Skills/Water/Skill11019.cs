namespace Qhlc.Game;

/// <summary>招喚大水（11019）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 召唤水神，蓄力后展开水幕，在各目标位置播放水流冲击，主体逐渐淡出。
/// 原表现类：TWaterGod1。音效：WA0069.wav。
/// </remarks>
internal sealed class Skill11019(SkillContext cast) : TidePlayback(cast);
