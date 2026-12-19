namespace Qhlc.Game;

/// <summary>退敵（20046）：敌方单体，束缚目标，限制行动。</summary>
/// <remarks>
/// 施法者前移至施法位，目前只播放角色动作，尚未解析独立特效图层。
/// 原表现类：TOutEnemy。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20046(SkillContext cast) : StripPlayback(cast);
