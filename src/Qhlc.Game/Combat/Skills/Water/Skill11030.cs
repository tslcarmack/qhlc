namespace Qhlc.Game;

/// <summary>天降甘霖（11030）：友方单体，恢复生命值。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10070，在目标处播放L10420、L10404图层。
/// 原表现类：TGodWater。音效：WA0070.wav。
/// </remarks>
internal sealed class Skill11030(SkillContext cast) : StripPlayback(cast);
