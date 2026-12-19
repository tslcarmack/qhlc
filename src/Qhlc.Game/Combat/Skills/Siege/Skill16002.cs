namespace Qhlc.Game;

/// <summary>城門（16002）：友方最多 10 人，为目标施加护盾。</summary>
/// <remarks>
/// 施法者前移至施法位，L10073沿弧线飞向落点。
/// 原表现类：TCityWall。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill16002(SkillContext cast) : StripPlayback(cast);
