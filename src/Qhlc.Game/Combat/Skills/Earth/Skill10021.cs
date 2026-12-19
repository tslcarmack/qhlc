namespace Qhlc.Game;

/// <summary>地裂無雙劍（10021）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 跳到目标身前，按左、右、中顺序间隔 80 毫秒打出三组地裂、剑光和碎石，第一组和第三组响剑击声。
/// 原表现类：TEarthSword。音效：WB0003.WAV。
/// </remarks>
internal sealed class Skill10021(SkillContext cast) : EarthSwordPlayback(cast);
