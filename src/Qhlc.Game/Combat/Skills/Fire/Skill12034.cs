namespace Qhlc.Game;

/// <summary>龍王震兮（12034）：敌方最多 10 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10078，在目标处播放L10281、L10443、L10541等图层。
/// 原表现类：TDargonKingStrike。音效：51.WAV。
/// </remarks>
internal sealed class Skill12034(SkillContext cast) : StripPlayback(cast);
