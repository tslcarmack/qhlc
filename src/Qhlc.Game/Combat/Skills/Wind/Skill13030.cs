using Godot;

namespace Qhlc.Game;

/// <summary>式鬼吸魂（13030）：敌方最多 3 人，造成伤害，按实际扣除的生命值为施法者回血。</summary>
/// <remarks>
/// 风阵、鬼影、逆放吸魂依次间隔八百毫秒。
/// 对照 THealthDrawer。声音调用：WA0051.WAV。
/// </remarks>
internal sealed class Skill13030(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, 10077);
        Each(0.8, 10417, 10406);
        Each(1.6, 10369);
        ImpactSounds.Add(2.4);
        PlayImpactSound = false;
        React(1.6, 0.85, -Cast.Forward * 14, 8);
        return 1.6;
    }
}
