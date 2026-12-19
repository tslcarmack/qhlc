namespace Qhlc.Game;

/// <summary>三人暴風（20028）：敌方最多 3 人，造成伤害。</summary>
/// <remarks>
/// 起手 800 毫秒后，各目标脚下升起风柱，间隔 10 毫秒播放两次音效。
/// 原表现类：TGale3。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20028(SkillContext cast) : GalePlayback(cast, 800);
