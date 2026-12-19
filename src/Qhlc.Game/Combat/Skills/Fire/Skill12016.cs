namespace Qhlc.Game;

/// <summary>鳳凰（12016）：敌方最多 3 人，造成伤害。</summary>
/// <remarks>
/// 凤凰在施法者处显形，蓄力后掠过战场，沿途留下成对火焰并在目标处爆开。
/// 原表现类：TPhoenix3。音效：WA0067.wav、WA0068.wav。
/// </remarks>
internal sealed class Skill12016(SkillContext cast) : PhoenixPlayback(cast);
