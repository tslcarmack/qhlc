namespace Qhlc.Game;

/// <summary>光之鏡（22006）：友方最多 3 人，为目标施加护盾。</summary>
/// <remarks>
/// 施法者前移至施法位，L10826沿直线飞向落点，在目标处播放L10828、L10829图层。
/// 原表现类：TLightShield。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill22006(SkillContext cast) : StripPlayback(cast);
