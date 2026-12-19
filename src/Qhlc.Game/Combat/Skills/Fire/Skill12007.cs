namespace Qhlc.Game;

/// <summary>炎之舞（12007）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 火阵蓄力 800 毫秒，五团烈焰拖着残影沿曲线飞向目标。每次抵达时播放 L10104 和命中音，伤害只结算一次。
/// 原表现类：TFireBall_B。音效：WB0011.wav。
/// </remarks>
internal sealed class Skill12007(SkillContext cast) : FireballVolleyPlayback(cast, "fireBall3.bmp", 10104);
