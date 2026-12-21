namespace Qhlc.Game;

/// <summary>六迴天冰舞（11034）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 分两批起飞，冰刃从高处落向各目标，伴随碎冰击倒。
/// 对照 TSkyIceStrike。声音调用：WA0072.WAV、WB0002.WAV。
/// </remarks>
internal sealed class Skill11034(SkillContext cast) : ConvergingVolleyPlayback(cast, 10070, 10521, 10519, 10520, 10518, 10409, 10289);
