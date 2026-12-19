namespace Qhlc.Game;

/// <summary>肉搏（10000）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，在目标处播放L10000、L10040图层。
/// 原表现类：THandFight。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill10000(SkillContext cast) : StripPlayback(cast);
