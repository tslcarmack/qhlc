namespace Qhlc.Game;

/// <summary>化獸獅噬（21013）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，L10589沿弧线飞向落点，在目标处播放L10548、L10586、L10587等图层。
/// 原表现类：TLionSnap。音效：WB0005.WAV。
/// </remarks>
internal sealed class Skill21013(SkillContext cast) : StripPlayback(cast);
