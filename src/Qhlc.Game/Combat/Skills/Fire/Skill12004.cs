namespace Qhlc.Game;

/// <summary>火球（12004）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 火阵蓄力 800 毫秒，五颗火球沿不同曲线依次飞出。每颗到达时播放爆炎和命中音，伤害只结算一次。
/// 原表现类：TFireBall_A。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill12004(SkillContext cast) : FireballVolleyPlayback(cast, "fireBall2.bmp", 10096);
