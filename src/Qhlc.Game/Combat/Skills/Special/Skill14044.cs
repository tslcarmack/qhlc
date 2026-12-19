namespace Qhlc.Game;

/// <summary>天降神盾（14044）：友方单体，为目标施加护盾。</summary>
/// <remarks>
/// 施法者前移至施法位，L10537沿直线飞向落点，在目标处播放L10327、L10016图层。
/// 原表现类：TMagicalShield。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill14044(SkillContext cast) : StripPlayback(cast);
