namespace Qhlc.Game;

/// <summary>萬馬奔騰（10013）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 五匹战马列队冲过战场，沿冲锋路径留下蹄下尘土。
/// 原表现类：TArmyHorse。音效：WA0061.WAV、WB0011.wav。
/// </remarks>
internal sealed class Skill10013(SkillContext cast, SkillPlaybackFactory factory) : ArmyHorsePlayback(cast, factory.Charges);
