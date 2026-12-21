using Godot;

namespace Qhlc.Game;

/// <summary>小霸王重拳（21010）：敌方单体，造成伤害。</summary>
/// <remarks>
/// 按朝向选择拳影，蓄力后间隔百毫秒追加重击。
/// 对照 TBoxingOfSun。声音调用：WB0009.WAV、WA0064.WAV。
/// </remarks>
internal sealed class Skill21010(SkillContext cast) : PhasedPlayback(cast)
{
    protected override double Schedule()
    {
        Show(Cast.Caster, 0, Face(10550, 10551));
        ReleaseSound = 0;
        Each(0.5, 10000, 10040);
        ImpactSounds.Add(0.6);
        React(0.5, 0.5, Cast.Forward * 36, 17);
        return 0.5;
    }
}
