namespace Qhlc.Game;

/// <summary>三龜必殺（20020）：敌方最多 3 人，使目标眩晕，暂时无法行动。</summary>
/// <remarks>
/// 施法者前移至施法位，目前只播放角色动作，尚未解析独立特效图层。
/// 原表现类：TTurtleCast。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill20020(SkillContext cast) : StripPlayback(cast);
