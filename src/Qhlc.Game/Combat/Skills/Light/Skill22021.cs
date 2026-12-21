namespace Qhlc.Game;

/// <summary>超光波（22021）：敌方最多 2 人，造成伤害。</summary>
/// <remarks>
/// 主光束两侧各带一颗光球，蓄势八百毫秒后齐射，落点分四处爆开。
/// 对照 TSkill_22021。声音调用：WB0011.WAV。
/// </remarks>
internal sealed class Skill22021(SkillContext cast) : TwinFlarePlayback(cast);
