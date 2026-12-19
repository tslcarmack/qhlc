namespace Qhlc.Game;

/// <summary>斬騎凜一閃（11033）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，在目标处播放L10532、L10534、L10533等图层。
/// 原表现类：TKnightStrike。音效：WB0003.WAV。
/// </remarks>
internal sealed class Skill11033(SkillContext cast) : StripPlayback(cast);
