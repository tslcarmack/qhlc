namespace Qhlc.Game;

/// <summary>青龍偃月斬奧義（13037）：敌方最多 4 人，造成伤害。</summary>
/// <remarks>
/// 施法者靠近目标后出击，在目标处播放L10965、L10966、L10967等图层。
/// 原表现类：TSkill_13036。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill13037(SkillContext cast) : StripPlayback(cast);
