namespace Qhlc.Game;

/// <summary>投石（10005）：敌方最多 3 人，造成伤害。</summary>
/// <remarks>
/// 投石车从施法者后方入场，挥臂抛出三块石头，落地时分别扬尘。
/// 原表现类：TThrowStone。音效：WB0018.WAV、WB0011.wav。
/// </remarks>
internal sealed class Skill10005(SkillContext cast, SkillPlaybackFactory factory) : ThrowStonePlayback(cast, factory.GetCart(cast.Player));
