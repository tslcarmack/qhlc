namespace Qhlc.Game;

/// <summary>金鐘罩（10031）：友方单体，为目标施加护盾。</summary>
/// <remarks>
/// 施法者前移至施法位，在自身位置播放 L10080，L10501沿直线飞向落点，在目标处播放L10501图层。
/// 原表现类：TGoldShield。音效：WA0091.wav。
/// </remarks>
internal sealed class Skill10031(SkillContext cast) : StripPlayback(cast);
