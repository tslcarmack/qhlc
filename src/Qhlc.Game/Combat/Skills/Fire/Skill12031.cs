namespace Qhlc.Game;

/// <summary>陽炎（12031）：敌方最多 2 人，造成伤害。</summary>
/// <remarks>
/// 主光束两侧各带一颗光球，蓄势八百毫秒后齐射，落点分四处爆开。
/// 对照 TSeaOfFire。声音调用：WB0021.WAV、WB0022.WAV。
/// </remarks>
internal sealed class Skill12031(SkillContext cast) : TwinFlarePlayback(cast);
