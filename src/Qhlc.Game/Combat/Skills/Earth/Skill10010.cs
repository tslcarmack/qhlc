namespace Qhlc.Game;

/// <summary>結界（10010）：友方单体，为目标施加护盾。</summary>
/// <remarks>
/// 在目标身上形成透明护罩，护盾生效期间保留罩体。
/// 原表现类：TBoundary。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill10010(SkillContext cast) : StripPlayback(cast);
