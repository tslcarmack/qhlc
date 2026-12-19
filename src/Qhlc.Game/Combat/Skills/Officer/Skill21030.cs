namespace Qhlc.Game;

/// <summary>岩葉飄劍破（21030）：敌方最多 6 人，造成伤害。</summary>
/// <remarks>
/// 施法者前移至施法位，在目标处播放L10343、L10740、L10741等图层。图层时序为估算值。
/// 原表现类：TMagicSwordEarth。音效：WB0023.wav。
/// </remarks>
internal sealed class Skill21030(SkillContext cast) : StripPlayback(cast);
